// Copyright (c) 2026 Kirill Prokopenko (websocketlite@outlook.com).
// Sample code under the MIT License: use, copy and change it freely, in any project.
// The WebSocketLite packages it uses have their own license. See LICENSE.txt.

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using WebSocketLite.Examples.TradingDesk.Orders;
using WebSocketLite.Examples.TradingDesk.Shared.Constants;
using WebSocketLite.Examples.TradingDesk.Shared.Infrastructure;
using WebSocketLite.Examples.TradingDesk.Shared.Models;
using WebSocketLite.Mesh;
using WebSocketLite.Queues;
using WebSocketLite.Shared;
using WebSocketLite;

// The orders node: hosts the durable queues "orders" and "orders.dead" (declared in tradingdesk.json, on disk in ./storage)
// and the execution journal (./storage/executions). The gateway publishes orders, the two workers compete for them, and
// what the workers fill or the queue gives up on ends up in the journal with the account's next sequence number.
// Stop it at any time: queued orders, journaled reports and their numbers are all there when it starts again.
IConfiguration configuration = new ConfigurationBuilder()
    .SetBasePath(AppContext.BaseDirectory)
    .AddJsonFile("tradingdesk.json", optional: false)
    // TRADINGDESK_Logging__LogLevel__WebSocketLite=Debug and the like override the file (the launcher's --debug sets that one).
    .AddEnvironmentVariables("TRADINGDESK_")
    .Build();

RpcOptions options = RpcConfiguration.Load(configuration, "orders");
string storage = Path.GetFullPath(options.Storage?.Path ?? "storage");
using var journal = new ExecutionJournal(Path.Combine(storage, "executions"));

FloorFeed? floor = null;
ServiceProvider provider = new ServiceCollection()
    .AddSingleton(configuration)
    .AddLogging(logging => logging.AddConfiguration(configuration.GetSection("Logging")).AddSimpleConsole(o => o.SingleLine = true))
    .AddRpcMeshAgent("orders", (sp, server) =>
    {
        floor = new FloorFeed(server);
        return [new ExecutionService(server, journal, floor), floor];
    })
    .BuildServiceProvider();

RpcContracts.Register(provider.GetRpcConfiguration());
await using RpcMeshAgent agent = await provider.StartRpcMeshAgentAsync("orders");
RpcQueues queues = agent.Server.Queues;
agent.Mesh.AgentJoined += a => Console.WriteLine($"joined: {a.CallSign}");
agent.Mesh.AgentLeft += callSign => Console.WriteLine($"left: {callSign}");
Console.WriteLine($"orders on port {options.Listen?.Port}: queues {string.Join(", ", queues.Names)}, journal {journal.Path} ({journal.Total} reports).");

using CancellationTokenSource stop = new();
Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    stop.Cancel();
};
Launched.StopWith(args, stop.Cancel);

// Dead letters become Rejected reports: an order the workers refused MaxAttempts times, or one that expired in the queue.
// The queue is read in this process (no link); the report is journaled like a fill, and every tab of the trader gets a
// notice through the mesh user group.
RpcQueue<Order> dead = queues.Get<Order>("orders.dead");
Task deadLetters = dead.ConsumeAsync((delivery, ct) =>
{
    Order order = delivery.Message;
    string why = delivery.DeadLetterReason == RpcQueueDeadLetterReason.Expired
        ? "expired in the queue before a worker took it"
        : $"refused by the execution workers on every attempt (risk limit {Limits.MaxOrderQuantity:N0})";
    var report = new ExecutionReport
    {
        Account = order.Account,
        ClOrdId = order.ClOrdId,
        Leg = 0,
        Type = ExecType.Rejected,
        Symbol = order.Symbol,
        Side = order.Side,
        Quantity = order.Quantity,
        ExecutedBy = agent.Mesh.CallSign,
        Text = why,
        TransactTimeUtc = DateTime.UtcNow
    };
    (long seq, bool added) = journal.Append(report);
    if (added)
    {
        Console.WriteLine($"journal: {order.Account} #{seq} Rejected {order.ClOrdId}: {why}");
        floor!.Tell(order.Account, $"Order {order.ClOrdId} ({order.Side} {order.Quantity:N0} {order.Symbol}) rejected: {why}.");
    }
    // Acknowledged when the handler returns.
    return ValueTask.CompletedTask;
}, prefetch: 16, cancellationToken: stop.Token);

// The queue counters, printed when they change.
string last = string.Empty;
while (!stop.IsCancellationRequested)
{
    RpcQueueInfo info = queues.GetInfo("orders");
    string line = $"orders: ready {info.Ready}, unacked {info.Unacked}, delayed {info.Delayed}, consumers {info.Consumers}, "
        + $"published {info.Published}, acked {info.Acked}, dead-lettered {info.DeadLettered} | journal {journal.Total}";
    if (line != last)
    {
        Console.WriteLine(line);
        last = line;
    }
    try
    {
        await Task.Delay(1000, stop.Token);
    }
    catch (OperationCanceledException)
    {
    }
}

try
{
    await deadLetters;
}
catch (OperationCanceledException)
{
}
await agent.StopAsync();
