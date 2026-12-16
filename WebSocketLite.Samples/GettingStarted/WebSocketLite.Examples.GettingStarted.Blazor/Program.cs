// Copyright (c) 2026 Kirill Prokopenko (websocketlite@outlook.com).
// Sample code under the MIT License: use, copy and change it freely, in any project.
// The WebSocketLite packages it uses have their own license. See LICENSE.txt.

using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using WebSocketLite.Blazor;
using WebSocketLite.Examples.GettingStarted.Blazor;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<Main>("#app");
// The browser pieces of WebSocketLite: managed XChaCha20 (for the encrypted Authenticate) and the browser HTTP helpers.
builder.Services.AddWebSocketLiteBlazor();
await builder.Build().RunAsync();
