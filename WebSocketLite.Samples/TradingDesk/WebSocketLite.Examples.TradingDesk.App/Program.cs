// Copyright (c) 2026 Kirill Prokopenko (websocketlite@outlook.com).
// Sample code under the MIT License: use, copy and change it freely, in any project.
// The WebSocketLite packages it uses have their own license. See LICENSE.txt.

using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using WebSocketLite.Blazor;
using WebSocketLite.Examples.TradingDesk.App;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

// The browser pieces of WebSocketLite (managed XChaCha20 for the encrypted methods, the browser HTTP side channel). The
// client itself is made at sign-in (TraderSession), because its endpoint Name is the trader's account.
builder.Services.AddWebSocketLiteBlazor();

// The signed-in trader of this tab and its link to the gateway: the login page signs in, the trading page uses it.
builder.Services.AddSingleton<TraderSession>();

await builder.Build().RunAsync();
