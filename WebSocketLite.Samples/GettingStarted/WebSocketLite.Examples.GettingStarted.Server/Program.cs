// Copyright (c) 2026 Kirill Prokopenko (websocketlite@outlook.com).
// Sample code under the MIT License: use, copy and change it freely, in any project.
// The WebSocketLite packages it uses have their own license. See LICENSE.txt.

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using WebSocketLite;
using WebSocketLite.Shared;
using WebSocketLite.Examples.GettingStarted.Server;

// The settings: appsettings.json ("Rpc" for WebSocketLite, "Logging" for the console log).
IConfiguration configuration = new ConfigurationBuilder()
    .SetBasePath(AppContext.BaseDirectory)
    .AddJsonFile("appsettings.json", optional: false)
    .Build();

ServiceProvider provider = new ServiceCollection()
    .AddSingleton(configuration)
    .AddLogging(logging => logging.AddConfiguration(configuration.GetSection("Logging")).AddSimpleConsole(o =>
    {
        o.SingleLine = true;
        o.TimestampFormat = "HH:mm:ss.fff ";
    }))
    // The endpoint "server" of appsettings.json, hosting one service.
    .AddRpcServerHost("server", (services, server) => [new DemoService(server)])
    .BuildServiceProvider();

// Gives the contract assemblies listed in "Rpc:Contracts" their message ids.
RpcContracts.Register(provider.GetRpcConfiguration());

var host = provider.GetRpcServerHost("server");
await host.StartAsync();
Console.WriteLine("Listening on ws://localhost:8080. Press Enter to stop.");
Console.ReadLine();
await host.StopAsync();
