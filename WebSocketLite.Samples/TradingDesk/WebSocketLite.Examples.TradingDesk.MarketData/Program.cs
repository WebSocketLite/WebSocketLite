// Copyright (c) 2026 Kirill Prokopenko (websocketlite@outlook.com).
// Sample code under the MIT License: use, copy and change it freely, in any project.
// The WebSocketLite packages it uses have their own license. See LICENSE.txt.

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using WebSocketLite.Examples.TradingDesk.MarketData;
using WebSocketLite.Examples.TradingDesk.Shared.Infrastructure;
using WebSocketLite.Mesh;
using WebSocketLite.Shared;
using WebSocketLite;

// The market data node: a simulated market that ticks a few times a second. It hosts IMarketData: browsers reach it at
// "@marketdata" (relayed by the gateway and the hub), the dealing desks ask it for firm quotes over direct links.
IConfiguration configuration = new ConfigurationBuilder()
    .SetBasePath(AppContext.BaseDirectory)
    .AddJsonFile("tradingdesk.json", optional: false)
    // TRADINGDESK_Logging__LogLevel__WebSocketLite=Debug and the like override the file (the launcher's --debug sets that one).
    .AddEnvironmentVariables("TRADINGDESK_")
    .Build();

var book = new MarketBook();
ServiceProvider provider = new ServiceCollection()
    .AddSingleton(configuration)
    .AddLogging(logging => logging.AddConfiguration(configuration.GetSection("Logging")).AddSimpleConsole(o => o.SingleLine = true))
    .AddRpcMeshAgent("marketdata", (sp, server) => [new MarketDataService(server, book, server.Options.Mesh!.CallSign!)])
    .BuildServiceProvider();

RpcContracts.Register(provider.GetRpcConfiguration());
await using RpcMeshAgent agent = await provider.StartRpcMeshAgentAsync("marketdata");
agent.Mesh.AgentJoined += a => Console.WriteLine($"joined: {a.CallSign}");
agent.Mesh.AgentLeft += callSign => Console.WriteLine($"left: {callSign}");
Console.WriteLine($"market data on port {agent.Server.Options.Listen?.Port}. Ctrl+C to stop.");

using CancellationTokenSource stop = new();
Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    stop.Cancel();
};
Launched.StopWith(args, stop.Cancel);

try
{
    await book.RunAsync(stop.Token);
}
catch (OperationCanceledException)
{
}
await agent.StopAsync();
