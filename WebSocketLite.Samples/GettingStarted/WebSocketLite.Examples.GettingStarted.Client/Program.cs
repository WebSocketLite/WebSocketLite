// Copyright (c) 2026 Kirill Prokopenko (websocketlite@outlook.com).
// Sample code under the MIT License: use, copy and change it freely, in any project.
// The WebSocketLite packages it uses have their own license. See LICENSE.txt.

using Microsoft.Extensions.Configuration;
using WebSocketLite;
using WebSocketLite.Client;
using WebSocketLite.Examples.GettingStarted.Shared;

// Connects to the server (start WebSocketLite.Examples.GettingStarted.Server first), signs in and reads commands.
IConfiguration configuration = new ConfigurationBuilder()
    .SetBasePath(AppContext.BaseDirectory)
    .AddJsonFile("appsettings.json", optional: false)
    .Build();

Console.Write("Your name: ");
string name = Console.ReadLine() is { Length: > 0 } typed ? typed : "guest";

RpcOptions options = RpcConfiguration.Load(configuration, "server");
options.Name = name;
await using var client = new RpcClient(options);
Console.WriteLine("Connecting to localhost:8080 (start the server first)...");
await client.ConnectAsync(ConnectionMode.Wait);

// A channel to the server's DemoService. Messages the server sends on it raise MessageReceived.
using DemoServiceProxy demo = await client.GetProxyAsync<DemoServiceProxy>();
demo.MessageReceived += e => Console.WriteLine($"[{e.Request.User}] {e.Request.Text}");

string? welcome = await demo.AuthenticateAsync(name, "demo");
Console.WriteLine(welcome ?? "Sign-in refused.");
Console.WriteLine("Type a message, or /sum 1 2 3, /price MSFT, /case Hello, /upload <file>, /quit");

while (Console.ReadLine() is { } line && line != "/quit")
{
    string[] words = line.Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
    if (words.Length == 0)
    {
        continue;
    }
    string argument = words.Length > 1 ? words[1] : string.Empty;
    try
    {
        switch (words[0])
        {
            case "/sum":
            {
                int[] n = argument.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(int.Parse).Concat([0, 0, 0]).ToArray();
                Console.WriteLine($"= {await demo.SumAsync(n[0], n[1], n[2])}");
                break;
            }
            case "/price":
            {
                (string symbol, double price, DateTime time) = await demo.GetPriceAsync(argument.Length > 0 ? argument : "MSFT");
                Console.WriteLine($"{symbol} {price:N4} at {time:HH:mm:ss}");
                break;
            }
            case "/case":
            {
                (string? upper, string? lower) = await demo.GetUpperLowerCaseAsync(argument);
                Console.WriteLine($"{upper} / {lower}");
                break;
            }
            case "/upload":
            {
                byte[] data = await File.ReadAllBytesAsync(argument);
                long received = await demo.UploadAsync(Path.GetFileName(argument), data);
                Console.WriteLine($"Uploaded {received:N0} bytes");
                break;
            }
            default:
            {
                // One-way: nothing comes back but the server's Message to every client (this one too).
                demo.SendMessageOneWay(line);
                break;
            }
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Error: {ex.Message}");
    }
}
