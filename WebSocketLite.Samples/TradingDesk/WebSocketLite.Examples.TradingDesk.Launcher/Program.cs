// Copyright (c) 2026 Kirill Prokopenko (websocketlite@outlook.com).
// Sample code under the MIT License: use, copy and change it freely, in any project.
// The WebSocketLite packages it uses have their own license. See LICENSE.txt.

using System.Diagnostics;
using System.Net.Sockets;
using Microsoft.Extensions.Configuration;

// Starts the whole desk in this console, in order: the hub, the db node, the orders node, the market data node, the three
// dealing desks (one Desk process that starts desk1, desk2 and desk3) and the gateway, each once the one before listens.
// Every line is prefixed with the node it came from. Then it opens the gateway in the browser ("--no-browser" skips that).
// "--debug" turns on the WebSocketLite debug log in every node: each request and response a link sends, with its parameters.
// Ctrl+C stops everything; so does closing this window, since every node watches the launcher ("--parent").
// The nodes run from their own build output (built before the launcher, same configuration) in their own project folders,
// so their files (Orders/storage, Db/data) are the same as with "dotnet run" in each folder.
IConfiguration configuration = new ConfigurationBuilder()
    .SetBasePath(AppContext.BaseDirectory)
    .AddJsonFile("tradingdesk.json", optional: false)
    .Build();

const string Prefix = "WebSocketLite.Examples.TradingDesk.";
string launcherProject = FindProjectFolder();
string examples = Path.GetDirectoryName(launcherProject)!;
// The same output path below each project as the launcher's own, e.g. bin\Debug\net10.0.
string output = Path.GetRelativePath(launcherProject, AppContext.BaseDirectory);
string gatewayUrl = configuration["TradingDesk:GatewayUrl"] ?? "https://localhost:7443";

// Name, project, the port to wait for (0: none), console color.
(string Name, string Project, int Port, ConsoleColor Color)[] nodes =
[
    ("hub", "Hub", PortOf("hub"), ConsoleColor.DarkGray),
    ("db", "Db", PortOf("db"), ConsoleColor.DarkYellow),
    ("orders", "Orders", PortOf("orders"), ConsoleColor.Yellow),
    ("market", "MarketData", PortOf("marketdata"), ConsoleColor.Cyan),
    ("desks", "Desk", 0, ConsoleColor.Green),
    ("gateway", "Gateway", new Uri(gatewayUrl).Port, ConsoleColor.Magenta)
];

var console = new object();
var running = new List<Process>(nodes.Length);
using var stop = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) =>
{
    // Every node of this console gets the Ctrl+C too and stops itself; the launcher waits for them.
    e.Cancel = true;
    stop.Cancel();
};

try
{
    foreach ((string name, string project, int port, ConsoleColor color) in nodes)
    {
        Process process = Start(name, project, color);
        running.Add(process);
        if (port != 0)
        {
            await WaitListeningAsync(name, process, port, stop.Token);
        }
    }

    Say($"all up: open {gatewayUrl} (alice / alice-demo, bob / bob-demo, carol / carol-demo). Ctrl+C stops everything.");
    if (!args.Contains("--no-browser"))
    {
        Process.Start(new ProcessStartInfo(gatewayUrl) { UseShellExecute = true })?.Dispose();
    }
    await Task.Delay(Timeout.Infinite, stop.Token);
}
catch (OperationCanceledException)
{
}
catch (Exception ex)
{
    Say($"{ex.Message} Stopping.");
}

// Ctrl+C reached the nodes already; a node that is still up after 10 s (or any node, when the launcher stops for an
// error) is ended here.
using var grace = new CancellationTokenSource(stop.IsCancellationRequested ? TimeSpan.FromSeconds(10) : TimeSpan.Zero);
foreach (Process process in running)
{
    try
    {
        await process.WaitForExitAsync(grace.Token);
    }
    catch (OperationCanceledException)
    {
        process.Kill(entireProcessTree: true);
    }
    process.Dispose();
}
Say("stopped.");
return 0;

// Starts one node with its output prefixed.
Process Start(string name, string project, ConsoleColor color)
{
    string folder = Path.Combine(examples, Prefix + project);
    string exe = Path.Combine(folder, output, Prefix + project + (OperatingSystem.IsWindows() ? ".exe" : string.Empty));
    var info = File.Exists(exe)
        ? new ProcessStartInfo(exe)
        : new ProcessStartInfo("dotnet") { ArgumentList = { Path.Combine(folder, output, Prefix + project + ".dll") } };
    info.ArgumentList.Add("--parent");
    info.ArgumentList.Add(Environment.ProcessId.ToString(System.Globalization.CultureInfo.InvariantCulture));
    info.WorkingDirectory = folder;
    info.UseShellExecute = false;
    info.RedirectStandardOutput = true;
    info.RedirectStandardError = true;
    // The gateway serves the app from the source tree and uses the development certificate.
    info.Environment["ASPNETCORE_ENVIRONMENT"] = "Development";
    if (args.Contains("--debug"))
    {
        // Every request and response the links send, with its parameters (the WebSocketLite category at Debug).
        info.Environment["TRADINGDESK_Logging__LogLevel__WebSocketLite"] = "Debug";
    }

    var process = new Process { StartInfo = info, EnableRaisingEvents = true };
    string tag = $"[{name}]".PadRight(11);
    DataReceivedEventHandler print = (_, e) =>
    {
        if (e.Data is not null)
        {
            Write(tag, color, e.Data);
        }
    };
    process.OutputDataReceived += print;
    process.ErrorDataReceived += print;
    process.Exited += (_, _) =>
    {
        if (!stop.IsCancellationRequested)
        {
            Write(tag, color, $"exited (code {process.ExitCode}).");
        }
    };
    process.Start();
    process.BeginOutputReadLine();
    process.BeginErrorReadLine();
    return process;
}

// Waits until the node accepts TCP connections on its port (30 s at most).
async Task WaitListeningAsync(string name, Process process, int port, CancellationToken cancellationToken)
{
    DateTime deadline = DateTime.UtcNow.AddSeconds(30);
    while (true)
    {
        if (process.HasExited)
        {
            throw new InvalidOperationException($"{name} exited before it listened on port {port}.");
        }
        try
        {
            using var probe = new TcpClient();
            await probe.ConnectAsync("localhost", port, cancellationToken);
            return;
        }
        catch (SocketException) when (DateTime.UtcNow < deadline)
        {
            await Task.Delay(200, cancellationToken);
        }
        catch (SocketException)
        {
            throw new TimeoutException($"{name} does not listen on port {port} after 30 s (is another copy of the desk running?).");
        }
    }
}

// The listen port of endpoint name in tradingdesk.json.
int PortOf(string name)
{
    return int.Parse(configuration[$"Rpc:Endpoints:{name}:Listen:Port"]!, System.Globalization.CultureInfo.InvariantCulture);
}

// One line, prefixed with the local time it arrived (yyyy-MM-dd HH:mm:ss.fff) and the colored node tag, not interleaved with others.
void Write(string tag, ConsoleColor color, string line)
{
    lock (console)
    {
        Console.ForegroundColor = ConsoleColor.DarkGray;
        Console.Write(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff ", System.Globalization.CultureInfo.InvariantCulture));
        Console.ForegroundColor = color;
        Console.Write(tag);
        Console.ResetColor();
        Console.WriteLine(line);
    }
}

// A line of the launcher's own.
void Say(string line)
{
    Write("[launcher]".PadRight(11), ConsoleColor.White, line);
}

// The launcher's project folder: the closest folder above the output that holds its project file.
static string FindProjectFolder()
{
    for (DirectoryInfo? dir = new(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
    {
        if (File.Exists(Path.Combine(dir.FullName, "WebSocketLite.Examples.TradingDesk.Launcher.csproj")))
        {
            return dir.FullName;
        }
    }
    throw new InvalidOperationException("Run the launcher from its build output in the source tree (dotnet run in its folder).");
}
