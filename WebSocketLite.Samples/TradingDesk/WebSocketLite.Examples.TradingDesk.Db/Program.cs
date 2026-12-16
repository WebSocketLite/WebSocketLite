// Copyright (c) 2026 Kirill Prokopenko (websocketlite@outlook.com).
// Sample code under the MIT License: use, copy and change it freely, in any project.
// The WebSocketLite packages it uses have their own license. See LICENSE.txt.

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using WebSocketLite.Examples.TradingDesk.Db;
using WebSocketLite.Examples.TradingDesk.Shared.Infrastructure;
using WebSocketLite.Mesh;
using WebSocketLite.Shared;
using WebSocketLite;

// The db node: the desk's one database server, a SQLite file (./data/tradingdesk.db) behind the accounts service. The
// gateway checks every sign-in here. On first start it adds the sample traders of tradingdesk.json (TradingDesk:Traders);
// later starts keep what is in the file, passwords included.
IConfiguration configuration = new ConfigurationBuilder()
    .SetBasePath(AppContext.BaseDirectory)
    .AddJsonFile("tradingdesk.json", optional: false)
    // TRADINGDESK_Logging__LogLevel__WebSocketLite=Debug and the like override the file (the launcher's --debug sets that one).
    .AddEnvironmentVariables("TRADINGDESK_")
    .Build();

string database = configuration["TradingDesk:Database"] ?? "data/tradingdesk.db";
var store = new AccountStore(database);
var trades = new TradeStore(database);
int added = 0;
foreach (IConfigurationSection trader in configuration.GetSection("TradingDesk:Traders").GetChildren())
{
    string? account = trader["Account"];
    string? password = trader["Password"];
    if (!string.IsNullOrEmpty(account) && !string.IsNullOrEmpty(password) && store.Seed(account, trader["Name"] ?? account, password))
    {
        added++;
    }
}

ServiceProvider provider = new ServiceCollection()
    .AddSingleton(configuration)
    .AddLogging(logging => logging.AddConfiguration(configuration.GetSection("Logging")).AddSimpleConsole(o => o.SingleLine = true))
    .AddRpcMeshAgent("db", (sp, server) => [new AccountsService(server, store), new TradeStoreService(server, trades)])
    .BuildServiceProvider();

RpcContracts.Register(provider.GetRpcConfiguration());
await using RpcMeshAgent agent = await provider.StartRpcMeshAgentAsync("db");
agent.Mesh.AgentJoined += a => Console.WriteLine($"joined: {a.CallSign}");
agent.Mesh.AgentLeft += callSign => Console.WriteLine($"left: {callSign}");

TaskCompletionSource stop = new();
Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    stop.TrySetResult();
};
Launched.StopWith(args, () => stop.TrySetResult());
Console.WriteLine($"db on port {agent.Server.Options.Listen?.Port}: {store.Path}, {store.Count} traders ({added} added now), {trades.Count} executions. Ctrl+C to stop.");
await stop.Task;
