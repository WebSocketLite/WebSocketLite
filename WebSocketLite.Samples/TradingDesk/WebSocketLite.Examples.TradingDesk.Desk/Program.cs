// Copyright (c) 2026 Kirill Prokopenko (websocketlite@outlook.com).
// Sample code under the MIT License: use, copy and change it freely, in any project.
// The WebSocketLite packages it uses have their own license. See LICENSE.txt.

using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using WebSocketLite.Examples.TradingDesk.Desk;
using WebSocketLite.Examples.TradingDesk.Shared.Contracts;
using WebSocketLite.Examples.TradingDesk.Shared.Infrastructure;
using WebSocketLite.Examples.TradingDesk.Shared.Models;
using WebSocketLite.Mesh;
using WebSocketLite.Shared;
using WebSocketLite;

// The dealing desks: execution workers that compete for orders on the durable queue. Started without arguments, this process
// starts three desks, each a process of its own (desk1, desk2, desk3: "--desk <n>"), in this console, and waits for them;
// Ctrl+C stops all of them. Desk n fills an order in n legs, each at a firm quote it asks the market data node for over a
// direct link (dialed by call sign, peer to peer, not through the hub). Stop one desk and the others take its orders.
const int Desks = 3;
int desk = 0;
for (int i = 0; i + 1 < args.Length; i++)
{
    if (args[i] == "--desk")
    {
        desk = int.Parse(args[i + 1], CultureInfo.InvariantCulture);
    }
}

if (desk == 0)
{
    // Started by the launcher: when it goes, this one goes, and its desks follow.
    Launched.StopWith(args, () => Environment.Exit(0));
    return await RunDesksAsync();
}

string callSign = $"desk{desk}";
IConfiguration configuration = new ConfigurationBuilder()
    .SetBasePath(AppContext.BaseDirectory)
    .AddJsonFile("tradingdesk.json", optional: false)
    // TRADINGDESK_Logging__LogLevel__WebSocketLite=Debug and the like override the file (the launcher's --debug sets that one).
    .AddEnvironmentVariables("TRADINGDESK_")
    // One endpoint section, "desk", for all of them; each desk gets its own name and call sign.
    .AddInMemoryCollection(new Dictionary<string, string?>
    {
        ["Rpc:Endpoints:desk:Name"] = callSign,
        ["Rpc:Endpoints:desk:Mesh:CallSign"] = callSign
    })
    .Build();

ServiceProvider provider = new ServiceCollection()
    .AddSingleton(configuration)
    .AddLogging(logging => logging.AddConfiguration(configuration.GetSection("Logging")).AddSimpleConsole(o => o.SingleLine = true))
    .AddRpcMeshAgent("desk")
    .BuildServiceProvider();

RpcContracts.Register(provider.GetRpcConfiguration());
await using RpcMeshAgent agent = await provider.StartRpcMeshAgentAsync("desk");
RpcMesh mesh = agent.Mesh;
Console.WriteLine($"{callSign} started: fills in {desk} leg(s).");

using CancellationTokenSource stop = new();
Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    stop.Cancel();
};
// A desk stops with the process that started it, also when that one is killed.
Launched.StopWith(args, stop.Cancel);

// One channel to the market data node, opened on first use and kept: it survives reconnects. A failed call drops it so the
// next order opens a new one (the node may have been restarted, or be gone: then the order is retried by the queue).
MarketDataProxy? market = null;
var worker = new OrderWorker(mesh, legs: desk, work: TimeSpan.FromMilliseconds(200 + 200 * desk), async (order, ct) =>
{
    try
    {
        market ??= await mesh.GetProxyAsync<MarketDataProxy>("marketdata", cancellationToken: ct);
        PriceQuote quote = await market.QuoteAsync(order.Symbol, order.Side, order.Quantity);
        return order.Side == Side.Buy ? quote.Ask : quote.Bid;
    }
    catch (Exception) when (!ct.IsCancellationRequested)
    {
        market?.Dispose();
        market = null;
        throw;
    }
});

await worker.RunAsync(stop.Token);
await agent.StopAsync();
return 0;

// Starts desk1..desk3 as processes of this program and waits until all have exited.
static async Task<int> RunDesksAsync()
{
    // Run as an app host (dotnet run, the exe) or through dotnet with the dll.
    string host = Environment.ProcessPath!;
    string prefix = Path.GetFileNameWithoutExtension(host).Equals("dotnet", StringComparison.OrdinalIgnoreCase)
        ? $"\"{Assembly.GetEntryAssembly()!.Location}\" "
        : string.Empty;
    // Ctrl+C reaches every process of the console: the desks stop themselves, this one waits for them.
    Console.CancelKeyPress += (_, e) => e.Cancel = true;

    var desks = new Process[Desks];
    for (int i = 0; i < Desks; i++)
    {
        desks[i] = Process.Start(new ProcessStartInfo(host, $"{prefix}--desk {i + 1} --parent {Environment.ProcessId}")
        {
            UseShellExecute = false,
            WorkingDirectory = AppContext.BaseDirectory
        })!;
    }
    Console.WriteLine($"started {Desks} dealing desks (processes {string.Join(", ", desks.Select(p => p.Id))}). Ctrl+C stops them.");

    for (int i = 0; i < Desks; i++)
    {
        await desks[i].WaitForExitAsync();
        desks[i].Dispose();
    }
    return 0;
}

