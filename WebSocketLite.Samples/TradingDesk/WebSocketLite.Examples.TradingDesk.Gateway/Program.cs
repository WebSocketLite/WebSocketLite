// Copyright (c) 2026 Kirill Prokopenko (websocketlite@outlook.com).
// Sample code under the MIT License: use, copy and change it freely, in any project.
// The WebSocketLite packages it uses have their own license. See LICENSE.txt.

using Microsoft.AspNetCore.WebSockets;
using WebSocketLite.Examples.TradingDesk.Gateway;
using WebSocketLite.Examples.TradingDesk.Shared.Contracts;
using WebSocketLite.Examples.TradingDesk.Shared.Infrastructure;
using WebSocketLite.Mesh;
using WebSocketLite.Server;
using WebSocketLite.Shared;
using WebSocketLite;

// The gateway: one ASP.NET app on https://localhost:7443 (the development certificate) that serves the Blazor app and takes
// its WebSocket on the same origin. It is a mesh agent without a listener of its own: the sockets ASP.NET accepts are passed
// to its server, flagged as TLS. Behind it, it dials the hub and the orders node over plain links.
var builder = WebApplication.CreateBuilder(args);
builder.Configuration.AddJsonFile(Path.Combine(AppContext.BaseDirectory, "tradingdesk.json"), optional: false);
// TRADINGDESK_Logging__LogLevel__WebSocketLite=Debug and the like override the file (the launcher's --debug sets that one).
builder.Configuration.AddEnvironmentVariables("TRADINGDESK_");
string url = builder.Configuration["TradingDesk:GatewayUrl"] ?? "https://localhost:7443";
builder.WebHost.UseUrls(url);
// The app project's files when run from the source tree (a published gateway has them in wwwroot).
builder.WebHost.UseStaticWebAssets();
// Log levels come from the "Logging" section of tradingdesk.json.

byte[] tokenKey = Convert.FromBase64String(builder.Configuration["TradingDesk:TokenKey"]!);
builder.Services.AddWebSockets(_ => { });
builder.Services.AddRpcMeshAgent("gateway", (sp, server) =>
{
    var floor = new FloorService(server, tokenKey);
    return [new DeskService(server, tokenKey, new Backend(server), floor), floor];
});

WebApplication app = builder.Build();
RpcContracts.Register(app.Services.GetRpcConfiguration());
RpcMeshAgent agent = await app.Services.StartRpcMeshAgentAsync("gateway");
RpcServer rpc = agent.Server;
agent.Mesh.AgentJoined += a => Console.WriteLine($"joined: {a.CallSign} ({a.Path})");
agent.Mesh.AgentLeft += callSign => Console.WriteLine($"left: {callSign}");
rpc.ClientConnected += peer => Console.WriteLine($"app connected: {peer.Name}");
rpc.ClientDisconnected += (peer, reason) => Console.WriteLine($"app disconnected: {peer.Name} ({reason})");

app.UseWebSockets();
app.Use(async (context, next) =>
{
    if (context.WebSockets.IsWebSocketRequest)
    {
        var socket = await context.WebSockets.AcceptWebSocketAsync();
        // TLS (HTTPS) protects the link, so WebSocketLite skips its own link encryption on it; RequireEncryption methods
        // are encrypted anyway.
        await rpc.RegisterClientAsync(socket, context.RequestAborted, transportEncrypted: context.Request.IsHttps);
    }
    else
    {
        await next();
    }
});

app.UseBlazorFrameworkFiles();
app.UseStaticFiles();
// The architecture diagram (TradingDesk/architecture.svg, copied next to the gateway) for the app's Architecture pop-up.
string architecture = Path.Combine(AppContext.BaseDirectory, "architecture.svg");
app.MapGet("/architecture.svg", () => Results.File(architecture, "image/svg+xml"));
app.MapFallbackToFile("index.html");

Launched.StopWith(args, app.Lifetime.StopApplication);
app.Lifetime.ApplicationStopping.Register(() => agent.StopAsync().GetAwaiter().GetResult());
Console.WriteLine($"gateway on {url}: open it in up to three browser windows and sign in with different names (password demo).");
await app.RunAsync();
