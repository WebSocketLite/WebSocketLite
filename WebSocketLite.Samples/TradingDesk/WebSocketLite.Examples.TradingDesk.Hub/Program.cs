// Copyright (c) 2026 Kirill Prokopenko (websocketlite@outlook.com).
// Sample code under the MIT License: use, copy and change it freely, in any project.
// The WebSocketLite packages it uses have their own license. See LICENSE.txt.

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using WebSocketLite.Examples.TradingDesk.Shared.Infrastructure;
using WebSocketLite.Mesh;
using WebSocketLite.Shared;
using WebSocketLite;

// The hub: a mesh agent that hosts nothing. Every agent links to it, and it relays what has no direct link (the browsers'
// channels to the market data node, for one) without deserializing it. Start it first.
IConfiguration configuration = new ConfigurationBuilder()
    .SetBasePath(AppContext.BaseDirectory)
    .AddJsonFile("tradingdesk.json", optional: false)
    // TRADINGDESK_Logging__LogLevel__WebSocketLite=Debug and the like override the file (the launcher's --debug sets that one).
    .AddEnvironmentVariables("TRADINGDESK_")
    .Build();

ServiceProvider provider = new ServiceCollection()
    .AddSingleton(configuration)
    .AddLogging(logging => logging.AddConfiguration(configuration.GetSection("Logging")).AddSimpleConsole(o => o.SingleLine = true))
    .AddRpcMeshAgent("hub")
    .BuildServiceProvider();

RpcContracts.Register(provider.GetRpcConfiguration());
await using RpcMeshAgent agent = await provider.StartRpcMeshAgentAsync("hub");
RpcMesh mesh = agent.Mesh;
mesh.AgentJoined += a => Console.WriteLine($"joined: {a.CallSign} [{string.Join(",", a.Networks)}] {a.Path}");
mesh.AgentLeft += callSign => Console.WriteLine($"left: {callSign}");

TaskCompletionSource stop = new();
Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    stop.TrySetResult();
};
Launched.StopWith(args, () => stop.TrySetResult());
Console.WriteLine($"hub on port {agent.Server.Options.Listen?.Port}. Ctrl+C to stop.");
await stop.Task;
