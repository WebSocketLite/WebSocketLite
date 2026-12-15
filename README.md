**Interactive version:** [the full guide with diagrams and animations](https://websocketlite.github.io/WebSocketLite/) | **SDK reference:** [every public type and member](https://websocketlite.github.io/WebSocketLite/SDK.html) | **NuGet:** [all packages](https://www.nuget.org/profiles/WebSocketLite)

# WebSocketLite

A high-performance C# RPC framework over WebSockets. You describe a service as a C# interface, and a Roslyn source generator produces a typed client proxy, a server base class and request/response types for a pluggable serializer (MemoryPack or MessagePack). One connection carries many independent channels in both directions, with optional compression, encryption and forwarding, and a mesh layer finds agents by network and role and reaches them by call sign. Large binary payloads have their own fast path (Blobs), which can also leave the link over plain HTTP.

**Author:** Kirill Prokopenko (websocketlite@outlook.com) | **GitHub:** [WebSocketLite/WebSocketLite](https://github.com/WebSocketLite/WebSocketLite) | **Version:** 20.2.1 | **Target:** .NET 10 and .NET 11 | **License:** Proprietary, evaluation only

This file is meant to be complete: it covers every feature, how to turn it on in code and in configuration, and how to use it. You should not need to read the source to set WebSocketLite up. For every public type and member, and what each is for, see the SDK reference: [SDK.md](https://github.com/WebSocketLite/WebSocketLite/blob/main/SDK.md) (also as a page with a searchable menu, [SDK.html](https://websocketlite.github.io/WebSocketLite/SDK.html)).

---

## Use cases

| Industry | What WebSocketLite brings |
|---|---|
| **Finance and trading**: order routing, market data and execution, where every microsecond and every message counts | Very fast messaging with low CPU and memory use, even with many connections; data streams that pick up where they stopped after a dropped connection or a restart, with nothing lost or doubled; encrypted connections with one setting; tick updates to thousands of clients at once |
| **Online games and live events**: multiplayer backends and live audiences that need instant updates for everyone | Real-time updates to every player in a room; players rejoin their rooms automatically after a reconnect; thousands of players per server on modest hardware; works in the browser (Blazor) as well as desktop clients |
| **IoT, industry and energy**: devices, sensors and sites reporting around the clock to a central system | Steady telemetry from many devices without overloading the server; readings buffered and resent automatically when a connection drops; gateways that connect sites to a central system securely; small footprint suited to edge machines |
| **Collaboration, chat and dashboards**: web apps where many people see the same data change live | Live updates in the browser without polling; rooms, presence and messages to a single user; fast file uploads and downloads; the server can call the browser directly |
| **Distributed systems and operations centres**: many services and sites working together as one network | Services find each other by name and role, with no central registry; messages take the best path through a network of nodes; only members with a valid certificate can join, and traffic is secured on every hop; keeps working when a node goes down: clients move and their rooms follow |
| **Internal company platforms**: the communication layer between a company's own services and apps | Multiplatform (Linux, Windows desktop and web); several times the throughput of SignalR, with a smaller RAM and CPU footprint; reliable: automatic reconnects, resumable streams and failover; designed for 24/7 loads |

---

## What it is

WebSocketLite is an RPC framework for services that talk to each other a lot: trading systems, game backends, worker fleets, browser dashboards. It keeps one long-lived link between two endpoints and carries every conversation over it, multiplexed. Its hot paths (the send, receive and dispatch loops, framing, relaying) allocate nothing per message.

- **Contracts are interfaces.** Mark an interface `[RpcService]`. The generator emits a typed proxy, a service base and messages for your serializer (MemoryPack or MessagePack). Contract ids need no id file.
- **Symmetric peers.** Client and server are roles, not capabilities. Either side calls the other, servers can dial clients, and node ids keep one link per pair.
- **Channels.** Many independent channels share a link. One-way calls and events keep their order per channel; two-way calls run concurrently.
- **The fastest transport.** In the same process, messages pass in memory by reference. On the same machine they go over a Unix domain socket. Otherwise a WebSocket carries them, with or without TLS.
- **Security and compression.** TLS, or Curve25519 + XChaCha20/AES-GCM link encryption with an optional pre-shared key. Zstd, Brotli or LZ4. Per-method flags.
- **Large payloads.** Blob methods stream raw bytes with one copy per side, interleaved with small calls, and can leave the link over a plain HTTP side channel.
- **Forwarding.** A proxy node relays channels to workers behind it by rewriting two header bytes, without deserializing anything.
- **Mesh.** Agents find each other by network and role, with Ed25519 membership certificates, and call each other by call sign over the best path.
- **Blazor WebAssembly.** Browsers are ordinary clients, with a fast path for large uploads and downloads and file uploads straight from an input.

---

## How it works

Every link carries many channels at once, in both directions. The first four points below follow frames over one link; the last three leave the single link. [README.html](https://websocketlite.github.io/WebSocketLite/) shows each one as an animation.

- **Three loops on every link.** A proxy puts its call in the send queue, and the send loop writes it to the socket as a frame. On the other side the receive loop reads the frame and the dispatch loop runs the handler of its channel. The answer comes back the same way, and the caller's dispatch loop completes the waiting call. These three loops serve every channel of the link: there are no threads per call or per channel.
- **Large messages do not hold up small calls.** A frame over the interleaving threshold (64 KB by default) is sent as chunks, and the send loop puts frames of other channels between them. A call on one channel does not wait for a large message on another channel to finish; the receiver joins the chunks back into one message. Frames of one channel always keep their order (section 19).
- **Small frames travel together.** When several frames wait in the send queue, the send loop packs them into one WebSocket message: one write and one read instead of one per frame. Requests and answers of any channel share a batch. A frame over 8 KB goes in a message of its own.
- **Streams have a link of their own.** With `StreamLink` on (the default), each client link gets a second WebSocket for streams, joined with a one-time token and no second login. Stream items then never queue in front of calls: calls on the main link keep their latency while a stream runs at full speed. Unix socket and in-memory links carry streams on their one link.
- **Proxy nodes relay channels.** A client opens a channel to a worker through a proxy node. The node gives the channel a new id on its link to the worker and passes each frame on without deserializing it; answers come back the same way. Each hop keeps its own TLS, encryption and compression (section 17).
- **The mesh finds agents and paths.** When an agent joins, its record spreads hop by hop as announces, so other agents learn about it without a link to it. A call by call sign takes a direct link when there is one, dials one when the agent advertises an address, and otherwise goes as a route through a hub, which relays the frames as they are. When an agent leaves, a withdrawal spreads the same way (section 18).
- **Browsers reach any agent through a gateway.** A Blazor app is an ordinary client of a gateway agent. It opens a channel to a route such as `@agent1/algo-7`, and every agent on the way, down to the child process at the end, relays the frames without deserializing them. The call goes out once, and the worker's progress events come straight back to the browser, in order (sections 18.8 and 18.9).

---

## Compared with SignalR

ASP.NET Core SignalR is the default choice for real-time .NET, and the closest thing to WebSocketLite. Both keep a long-lived connection and let either side call the other. They make different trade-offs: SignalR aims at reach (any browser, any network, several client languages, managed scale-out); WebSocketLite aims at .NET-to-.NET systems that need typed contracts, many concurrent conversations per link and low overhead. Measured results are in section 24.

| Aspect | WebSocketLite | SignalR |
|---|---|---|
| Contract | A C# interface; generated typed proxy and service base on both sides, checked at compile time | Hub classes; clients call hub methods by string name; typed `Hub<T>` for server-to-client calls |
| Serialization | Pluggable, binary: MemoryPack, MessagePack or your own (derive from `RpcSerializer`) | JSON or MessagePack |
| Direction | Either peer hosts services and calls the other; servers can dial clients | Clients call hubs; servers invoke client handlers, with return values since .NET 7 |
| Concurrency per connection | Many channels; two-way calls run concurrently, up to 256 in flight | One hub invocation at a time per client by default (`MaximumParallelInvocationsPerClient`) |
| Head-of-line blocking | Large messages are chunked and interleaved, so small calls keep flowing | Messages go whole, in order; a large one delays everything behind it |
| Streaming | `IAsyncEnumerable` and `ChannelReader` results and parameters in both directions, with credit-based flow control, cancellation from either side, and streams interleaved with other calls; Blobs for bulk bytes | `IAsyncEnumerable` and `ChannelReader` streams in both directions; the hub protocol has no per-stream flow-control message |
| Transports | WebSocket; Unix socket on the same machine and in-memory in the same process, both automatic | WebSockets, with Server-Sent Events and long polling as fallbacks |
| Hosting | Own listener (Kestrel or HttpListener) or inside an ASP.NET Core app | ASP.NET Core |
| Reconnect | Automatic; channels, event subscriptions and group memberships restored, calls held while reconnecting | Automatic reconnect is opt-in; groups and per-connection state are rebuilt by app code |
| Encryption | TLS, or its own Curve25519 + AES-GCM / XChaCha20 link encryption with an optional pre-shared key; `RequireEncryption` methods stay encrypted across relays | TLS |
| Compression | Zstd, Brotli or LZ4 per message, with per-method levels | WebSocket permessage-deflate, if enabled on the socket |
| Large payloads | Blob streaming with one copy per side, an HTTP side channel and one-time tickets | 32 KB message limit by default; streams or a separate HTTP upload |
| Authentication | Per-channel tokens with cached decisions, a handshake validator, a pre-shared key | ASP.NET Core authentication and `[Authorize]` |
| Server-to-server routing | Forwarding proxies; a mesh with networks, roles and call signs | None built in |
| Fan-out and scale-out | Groups (rooms, users, filters, except / union / intersect), serialized once per send and kept across reconnects; reach agents through the mesh; no backplane | Groups and users, Redis backplane, Azure SignalR Service |
| Clients | .NET, including Blazor WebAssembly | .NET, JavaScript / TypeScript, Java and more |
| Support | One author | Microsoft, part of ASP.NET Core, large ecosystem |

**When SignalR fits better:** plain JavaScript or mobile clients, browsers behind proxies that block WebSockets, groups that span many servers without a mesh, or a managed service to scale out. **When WebSocketLite fits better:** .NET services and Blazor apps that call each other heavily, need many independent conversations on one link, move large binary payloads, run several processes on one machine, or route between servers.

---

## Contents

1. [Packages](#1-packages)
2. [Quick start](#2-quick-start)
3. [Contract projects and code generation](#3-contract-projects-and-code-generation)
4. [Defining services](#4-defining-services)
5. [Hosting a server](#5-hosting-a-server)
6. [Clients](#6-clients)
7. [Calling in both directions, events, auth tokens](#7-calling-in-both-directions-events-auth-tokens), [groups](#71-groups-one-call-to-many-channels), [mesh groups](#72-mesh-groups-group-calls-failover-and-queries)
8. [Configuration reference](#8-configuration-reference)
9. [Contract registration (servers)](#9-contract-registration-servers)
10. [Security: TLS, encryption, pre-shared key](#10-security-tls-encryption-pre-shared-key)
11. [Compression](#11-compression)
12. [Method and service flags](#12-method-and-service-flags)
13. [Large payloads: Blobs](#13-large-payloads-blobs)
14. [Blazor WebAssembly](#14-blazor-webassembly)
15. [Loopback (same process)](#15-loopback-same-process)
16. [Unix domain sockets (same machine)](#16-unix-domain-sockets-same-machine)
17. [Forwarding (proxy nodes)](#17-forwarding-proxy-nodes)
18. [Mesh: networks, roles and call signs](#18-mesh-networks-roles-and-call-signs)
19. [Large messages, interleaving and batching](#19-large-messages-interleaving-and-batching)
20. [Events reference](#20-events-reference)
21. [Errors and exceptions](#21-errors-and-exceptions)
22. [Wire format and limits](#22-wire-format-and-limits)
23. [Setup checklist for a new project](#23-setup-checklist-for-a-new-project)
24. [Performance](#24-performance)
25. [Dependencies and building](#25-dependencies-and-building)

---

## 1. Packages

| Package | Target | Reference it in | What it adds |
|---|---|---|---|
| [`WebSocketLite`](https://www.nuget.org/packages/WebSocketLite) | net10.0, net11.0 | Every project that uses RPC | Core: clients, servers, transport, configuration, encryption, compression, Blobs, HTTP blob transfers, loopback, Unix sockets, forwarding, mesh (networks, roles, call signs). `RpcServerHost` can listen with the built-in `HttpListener` |
| [`WebSocketLite.CodeGen`](https://www.nuget.org/packages/WebSocketLite.CodeGen) | netstandard2.0 (analyzer) | The **contract project** (where the `[RpcService]` interfaces live) | Source generator: proxies, service bases, request/response types, contract ids |
| [`WebSocketLite.MemoryPack`](https://www.nuget.org/packages/WebSocketLite.MemoryPack) | net10.0, net11.0 | The **contract project** (one serializer package is required, see [section 3.1](#31-serializers)) | MemoryPack serializer for services' requests, responses and stream items (the fastest for .NET to .NET). Brings MemoryPack and its source generator |
| [`WebSocketLite.MessagePack`](https://www.nuget.org/packages/WebSocketLite.MessagePack) | net10.0, net11.0 | The **contract project**, instead of or next to MemoryPack | MessagePack for C# serializer (compact, version tolerant, readable from other languages). Brings MessagePack |
| [`WebSocketLite.Zstd`](https://www.nuget.org/packages/WebSocketLite.Zstd) | net10.0, net11.0 | Server and clients that compress (the contract project is simplest) | Zstandard compression (`zstd`), then the default provider; without it the default is the built-in Brotli ([section 11](#11-compression)) |
| [`WebSocketLite.XChaCha20`](https://www.nuget.org/packages/WebSocketLite.XChaCha20) | net10.0, net11.0 | Nothing, usually: `WebSocketLite.Blazor` brings it | Managed XChaCha20-Poly1305 for platforms whose OS has no ChaCha20-Poly1305 (browsers). Elsewhere the OS cipher is used |
| [`WebSocketLite.Kestrel`](https://www.nuget.org/packages/WebSocketLite.Kestrel) | net10.0, net11.0 | Server apps | Kestrel listener for `RpcServerHost` (picked up automatically when referenced), and `app.UseRpcBlobs(server)` for ASP.NET apps |
| [`WebSocketLite.Blazor`](https://www.nuget.org/packages/WebSocketLite.Blazor) | net10.0, net11.0 (Razor library) | Blazor WebAssembly apps | Fast browser path for Blob payloads over HTTP, and file uploads straight from `<InputFile>` (`BrowserFiles`) |

All packages are on NuGet.org: [nuget.org/profiles/WebSocketLite](https://www.nuget.org/profiles/WebSocketLite).

Namespaces: `WebSocketLite` (options, configuration, `RpcContracts`), `WebSocketLite.Shared` (attributes, flags, `RpcPeer`, `RpcChannel`, `IRpcBlob`), `WebSocketLite.Client` (`RpcClient`, `RpcClientFactory`), `WebSocketLite.Server` (`RpcServer`, `RpcServerHost`), `WebSocketLite.Blobs` (`RpcBlobs`, `RpcBlobTicket`, `RpcBlobException`), `WebSocketLite.Mesh` (`RpcMesh`, `RpcMeshOptions`, `RpcAgent`, `RpcNetworkKeys`), `WebSocketLite.Kestrel`, `WebSocketLite.Blazor`.

The DI extension methods (`AddRpcServerHost`, `AddRpcServer`, `AddRpcClient`, `AddRpcConfiguration`, `GetRpcServerHost`, ...) live in `WebSocketLite.Client.RpcComposition` and extend `IServiceCollection` / `IServiceProvider`.

---

## 2. Quick start

Three projects: a contract project shared by both sides, a server and a client.

**Contract project** (`My.Contracts.csproj`, references `WebSocketLite` and `WebSocketLite.CodeGen`, see [section 3](#3-contract-projects-and-code-generation)):

```csharp
using WebSocketLite.Shared;

namespace My.Contracts
{
    [RpcService]
    public interface IGreeter
    {
        string SayHello(string name);
        Task<int> AddAsync(int a, int b);
    }
}
```

Build once (it fails once with WSL001 "Build again" while the generator writes `IGreeter.g.cs`; build again). You now have `GreeterProxy`, `GreeterBase`, `SayHelloRequest`/`SayHelloResponse` and `AddRequest`/`AddResponse`.

**Server** (references `My.Contracts`, `WebSocketLite`, `WebSocketLite.Kestrel`):

```csharp
public sealed class Greeter : GreeterBase
{
    public Greeter(RpcServer server) : base(server) { }

    protected override string SayHello(GreeterProxy sender, SayHelloRequest request, CancellationToken ct)
        => $"Hello, {request.Name}!";

    protected override Task<int>? AddAsync(GreeterProxy sender, AddRequest request, CancellationToken ct)
        => Task.FromResult(request.A + request.B);
}

// Program.cs
var configuration = new ConfigurationBuilder().AddJsonFile("appsettings.json").Build();
var services = new ServiceCollection()
    .AddSingleton<IConfiguration>(configuration)
    .AddRpcServerHost("Main", (sp, server) => [new Greeter(server)]);
var provider = services.BuildServiceProvider();

RpcContracts.Register(provider.GetRpcConfiguration());   // servers register their contract assemblies
RpcServerHost host = provider.GetRpcServerHost("Main");
await host.StartAsync();                                  // returns once listening
```

```json
// appsettings.json (server)
{
  "Rpc": {
    "Contracts": [ "My.Contracts" ],
    "Endpoints": {
      "Main": { "Listen": { "Port": 8080 } }
    }
  }
}
```

**Client** (references `My.Contracts`, `WebSocketLite`):

```csharp
var services = new ServiceCollection()
    .AddSingleton<IConfiguration>(configuration)
    .AddRpcClient("Server");
var provider = services.BuildServiceProvider();

RpcClient client = provider.GetRpcClient("Server");
await client.ConnectAsync(ConnectionMode.Wait);           // returns once the link is up

GreeterProxy greeter = await client.GetProxyAsync<GreeterProxy>();
string text = await greeter.SayHelloAsync("World");       // "Hello, World!"
int sum = await greeter.AddAsync(2, 3);                   // 5
greeter.SayHelloOneWay("fire and forget");
```

```json
// appsettings.json (client): a name and where to dial; the server sends every other link setting
{
  "Rpc": {
    "Endpoints": {
      "Server": { "Name": "My Client", "Dial": [ { "Host": "localhost", "Port": 8080 } ] }
    }
  }
}
```

**Runnable examples** are in the repository's `Examples` folder (how to run each: `Examples/README.md`):

| Folder | Shows |
|---|---|
| `GettingStarted` | Services both ways, events, auth tokens, console and ASP.NET servers, console and Blazor clients |
| `BlazorChat` | A browser group chat: rooms as groups by id, presence, private messages to a user group, typing notices, image upload as a Blob |
| `Mesh` | Agents with call signs and roles: discovery, pings, calls by call sign, mesh groups, a plain client reaching agents through a hub |
| `Streaming` | `IAsyncEnumerable<T>` / `ChannelReader<T>` both ways, cancellation, backpressure, a duplex call |
| `FileTransfer` | `Blob` methods over the HTTP side channel, one-time tickets streaming files with progress |
| `Gateway` | Forwarding to workers, per-hop keys, `RequireEncryption` end to end, tokens checked once per channel, `TargetLost` / `TargetRestored` |

---

## 3. Contract projects and code generation

Put the `[RpcService]` interfaces and the DTOs they use in a class library that both server and client reference, together with a serializer package ([section 3.1](#31-serializers)).

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="WebSocketLite" Version="20.2.1" />
    <PackageReference Include="WebSocketLite.CodeGen" Version="20.2.1" PrivateAssets="all" />
    <PackageReference Include="WebSocketLite.MemoryPack" Version="20.2.1" />
  </ItemGroup>
</Project>
```

(Inside this repository the generator is referenced as `<ProjectReference Include="..\WebSocketLite.CodeGen\WebSocketLite.CodeGen.csproj" OutputItemType="Analyzer" ReferenceOutputAssembly="false" />`.)

What the generator does:
- It writes `<Interface>.g.cs` **next to the source file** (MemoryPack's generator needs real files). Check these files in.
- When a `.g.cs` file changes, that build fails once with **WSL001** ("... was out of date and has been regenerated. Build again."). Build again.
- It checks `[RpcInclude]` / `[RpcExclude]` and generated names at build time (WSL002 to WSL007, see [section 4.1](#41-inherited-members-inherited-rpcinclude-rpcexclude)).
- It numbers the methods: services in full-name order, then their methods in name order, from 0. Each proxy lists its codes in a nested enum, `XxxProxy.Methods` (for example `OrdersProxy.Methods.Count`), for reference and logs. A method's request gets type id 2 * code and its response 2 * code + 1, inside the assembly's range (see [section 9](#9-contract-registration-servers)). There is no id file to keep: the same sources give the same ids on every machine. Adding, removing or renaming a method can renumber others, which is fine because both sides must be built from the same contracts anyway (the handshake compares them and refuses a mismatch).
- It gives the generated request, response and event types the attributes of the serializers the project references, and an id table with a `Visit` method that hands each contract type to the serializer without reflection.
- DTOs used as parameters or results must be serializable by the chosen serializer: `[MemoryPackable] partial` for MemoryPack, `[MessagePackObject]` with `[Key(n)]` for MessagePack (both on one type is fine), or types the serializer handles natively (primitives, strings, arrays, lists, dictionaries, `DateTime`, `Guid`, `decimal`, tuples...).

### 3.1 Serializers

WebSocketLite has no serializer of its own for your types: its own messages (handshake, pings, channel and mesh control) use a small built-in format, and services' requests, responses and stream items go through a serializer package. Reference one in the contract project:

| Package | Name | Wire id | Good for |
|---|---|---|---|
| `WebSocketLite.MemoryPack` | `MemoryPack` | 1 | .NET to .NET, the fastest; the default when several are referenced |
| `WebSocketLite.MessagePack` | `MessagePack` | 2 | Smaller messages for lists of DTOs, version tolerance, other languages |

How a link picks one:
- The **host** decides, like the other link settings: `RpcConnectionOptions.Serializer` (`"Serializer": "MessagePack"` in a server endpoint or under `Defaults`). Empty (the default) means the only serializer the process has, or `MemoryPack` when it has several. `RpcConnectionOptions.DefaultSerializer` sets the default for the whole process.
- The name goes to the client in the handshake. A client that lacks it refuses the link with `RpcConnectionRejectedException` ("reference WebSocketLite.MessagePack").
- A host with no serializer at all fails at startup and says which package to reference.
- Packages are found by assembly name, like the Kestrel listener: referencing one is enough. Every message carries its serializer's id, so a receiver (or a relay between links with different serializers) always knows how to read it.

Writing your own: derive from `RpcSerializer` (`Name`, an `Id` from 3 to 15, `CreateCodec<T>()` returning an `RpcCodec<T>` with `Write(IBufferWriter<byte>, in T)` and `Read(ReadOnlySpan<byte>)`), then call `RpcSerializers.Register(new MySerializer())` at startup or put `[assembly: RpcSerializerProvider(typeof(MySerializer))]` on its assembly and call `RpcSerializers.RegisterFrom(assembly)`. Codecs are created once per type and link layout; contract ids do not change with the serializer.

`RpcBlobTicket` carries no serializer attributes: both packages register a formatter for it, and the generator marks generated members of that type `[MemoryPackAllowSerialize]`. In a DTO of your own, mark an `RpcBlobTicket` member `[MemoryPackAllowSerialize]` for MemoryPack.

---

## 4. Defining services

```csharp
[RpcService]                                   // optional flags and generation mode, see below
public interface IOrders
{
    int Count();                                // sync
    Task<Order> GetAsync(Guid id);              // async result
    Task CancelAsync(Guid id);                  // async, no result
    void Log(string text);                      // no result
    (int Filled, decimal Price) Fill(Guid id);  // tuple result: one response member per element
    OrderSummary Summary(DateTime day);         // a positional record works too

    [RpcMethod(RpcMethodFlags.RequireEncryption)]
    byte[] Sign(byte[] data);                   // per-method flags, see section 12

    [RpcMethod(ignore: true)]
    void LocalOnly();                           // not part of the contract
}
```

`[RpcService(RpcGenerationMode.MarkedMethods)]` generates only the methods that carry `[RpcMethod(...)]`. The default, `AllMethods`, generates every method except those with `[RpcMethod(ignore: true)]`.

**Generated for `IOrders`:**

| Type | Use |
|---|---|
| `IOrdersRemote` | The narrow view of the service: `MAsync` and `MOneWay` for exactly the methods the service includes (see [4.1](#41-inherited-members-inherited-rpcinclude-rpcexclude)). `OrdersProxy` implements it. Write code that only calls the service against it, and mock it in tests: `IOrdersRemote orders = await client.GetProxyAsync<OrdersProxy>();` |
| `OrdersProxy` | The client side of a channel. For each method `M`: `Task<T> MAsync(...)` (or `Task MAsync(...)`), `void MOneWay(...)` (fire and forget, no answer, ordered with other one-way calls on the channel) and `event MDelegate MReceived` (raised when the **other side** calls `M` on this channel, see [section 7](#7-calling-in-both-directions-events-auth-tokens)). Disposable: `Dispose()` releases the channel |
| `OrdersBase` | The service. Derive from it and override either `M(OrdersProxy sender, MRequest request, CancellationToken ct)` (sync) or `MAsync(...)` returning `Task`/`Task<T>` (return `null` from the async one to fall back to the sync one). Constructor: `base(IRpcEndpoint endpoint)`, which is an `RpcServer` or an `RpcClient`. Also `Channels` (the proxies peers opened to this service), `OnPeerConnected`, `OnPeerDisconnected`, `OnChannelAdded`, `OnChannelRemoved`, `Endpoint` |
| `MRequest`, `MResponse` | Serializable types: parameters as public fields named after the parameters (capitalized: `request.Id`), the result as `response.Result` (tuple and record results by element name) |
| `MEventArgs`, `MDelegate` | The arguments of `MReceived`: `Sender`, `Request`, `Response` (set it to answer), `CancellationToken` |
| With `[RpcService(Groups = true)]` | `OrdersBase.Groups`, group overloads `MOneWay(RpcGroupTarget group, ...)` on `OrdersBase`, `IOrdersBroadcast` and `OrdersGroupTarget`: see [7.1](#71-groups-one-call-to-many-channels) |

Inside a handler, `sender` is the channel the call came in on: `sender.Peer` is the calling connection (call it back, see section 7), and `sender.AuthToken` is the token it sent.

A handler that throws makes the caller's call fail with `RpcResponseException` (the message is in `ex.Response.ErrorMessage`).

**Descriptive parameters in logs:** attributes such as `[StringFormatterText(mask: true)]` or `[StringFormatterN2]` on parameters and `[return: ...]` decide how the generated `ToString()` of requests and responses prints each value in the RPC debug log, see [4.3](#43-descriptive-parameters-in-rpc-logs).

**Names:** the generated types are named after the method (`Async` suffix dropped) in the interface's namespace, so two methods that end up with the same name in one namespace clash: overloads, `Get` and `GetAsync`, or two services in one namespace that both have (or both inherit) `GetQuotes`. The generator reports **WSL006** and skips the second one. Rename one, move one service to its own namespace, or leave one out with `[RpcExclude]`.

### 4.1 Inherited members: `Inherited`, `[RpcInclude]`, `[RpcExclude]`

By default a service is made of its interface's **own** methods only: methods it inherits from base interfaces are not part of the contract. You choose what to take from the bases.

```csharp
public interface IFeed                                  // plain interfaces: no [RpcService] needed
{
    string GetFeedName();
    [RpcInclude] int GetHeartbeat(int sequence);        // included in every service that inherits it
}

public interface IHistoricalData
{
    Quote[] GetQuotes(string symbol);
    Trade[] GetTrades(string symbol);
    byte[] GetFlatFiles(DateTime day);
    [RpcExclude] string GetConnectionString();          // never part of any service
}

public interface ILiveData : IFeed
{
    Depth GetDepth(string symbol);
    Tick GetLast(string symbol);
}

[RpcService]                                                                   // Inherited = None (the default)
[RpcInclude(typeof(IHistoricalData), nameof(IHistoricalData.GetQuotes), nameof(IHistoricalData.GetTrades))]
[RpcInclude(typeof(ILiveData))]                                                // all of ILiveData and of its base IFeed
[RpcExclude(typeof(ILiveData), nameof(ILiveData.GetDepth))]
public interface IMassiveRpc : IHistoricalData, ILiveData
{
    int Ping(int value);
}
// Generated: Ping, GetQuotes, GetTrades, GetLast, GetFeedName, GetHeartbeat.
// Left out:  GetFlatFiles (not named), GetConnectionString ([RpcExclude]), GetDepth (excluded).
```

The pieces:

| Where | What | Effect |
|---|---|---|
| `[RpcService(Inherited = RpcInherit.None)]` | default | Only the interface's own methods, plus what `[RpcInclude]` adds |
| `[RpcService(Inherited = RpcInherit.All)]` | on the service | Every method of every base interface, except bases in the `System` and `Microsoft` namespaces (`IDisposable`, `IAsyncDisposable`, ...), which come in only through an explicit `[RpcInclude]` |
| `[RpcInclude(typeof(IBase))]` | on the service | Every method of `IBase` and of `IBase`'s own bases (the rule covers the whole chain below it) |
| `[RpcInclude(typeof(IBase), nameof(IBase.A), ...)]` | on the service | Only the named methods of `IBase` (or of its bases). A base that some `[RpcInclude]` names is used **only** as its includes say, even with `Inherited = All` |
| `[RpcExclude(typeof(IBase), nameof(IBase.A), ...)]` | on the service | Leaves out the named methods of `IBase` (or of its bases); with no names, all of `IBase` and its bases |
| `[RpcInclude]` (no arguments) | on a method | Included in every service that inherits the method, whatever its `Inherited` setting. On a service's own method it counts as marked for `MarkedMethods` |
| `[RpcExclude]` (no arguments) | on a method | Left out of every service that has the method, its own interface included (like `[RpcMethod(ignore: true)]`) |

Both attributes can be repeated, one per base.

**How they combine.** For an inherited method `M` declared in base `D`:
1. **Exclude wins.** `M` is left out if it has `[RpcExclude]` or `[RpcMethod(ignore: true)]`, or if a service-level `[RpcExclude]` that covers `D` names `M` or names nothing. Nothing can bring it back.
2. Otherwise `M` is included if it has `[RpcInclude]`.
3. Otherwise, if some service-level `[RpcInclude]` covers `D`, `M` is included when one of them names `M` or names nothing.
4. Otherwise `M` is included when `Inherited = All` (and `D` is not a `System`/`Microsoft` interface).

A rule "covers" `D` when its type is `D` or an interface that derives from `D`, so you can target a grandparent directly, or reach it through its child. A method reached through two paths (a diamond) is included once. Own methods follow the usual rules (all of them, or only marked ones with `MarkedMethods`, less `[RpcExclude]` / `ignore`). Service-level rules never apply to own methods.

**Per-method settings on the derived interface.** To set an attribute on an inherited method from the derived interface, redeclare it there with `new`: the redeclaration replaces the base method, and its own attributes apply.

```csharp
[RpcService(Inherited = RpcInherit.All)]
public interface IHistoryRpc : IHistoricalData
{
    [RpcExclude] new byte[] GetFlatFiles(DateTime day);                   // drop it here only
    [RpcMethod(RpcMethodFlags.CompressionHigh)] new Trade[] GetTrades(string symbol);   // different flags here
}
```

`[RpcMethod]` flags on a base method (`Blob`, compression, encryption) carry over to every service that includes it, and the service's own `[RpcService(flags)]` applies to inherited methods as to its own.

**What a left-out member means.** It gets no request or response type, no proxy method, no handler method in `XxxBase`, and no entry in the generated `IXxxRemote`: code that tries to call it does not compile, and no peer can reach it, even though the class that implements the interface still has the method. A base interface does not need `[RpcService]`; if it has one, it is a service of its own, and the derived service gets its own types for the members it includes (in its own namespace, see **Names** above).

**Ids.** Included members get method codes like own ones (`XxxProxy.Methods`, see [section 3](#3-contract-projects-and-code-generation)). Including or excluding a member can renumber others; both sides must be built from the same contracts, and the handshake refuses a mismatch.

**Build-time checks:**

| Id | Severity | When |
|---|---|---|
| WSL002 | Error | `[RpcInclude]`/`[RpcExclude]` names a type that is not a base interface of the service |
| WSL003 | Error | A name that the base (and its bases) does not have; use `nameof(...)` to catch typos early |
| WSL004 | Warning | A member is named in a service-level `[RpcInclude]` and also excluded, or carries both `[RpcInclude]` and `[RpcExclude]`: the exclude wins |
| WSL005 | Warning | An `[RpcInclude]` ends up including nothing, because everything it selects is excluded |
| WSL006 | Error | Two methods would generate the same type names in one namespace (see **Names** above) |
| WSL007 | Error | The wrong form for the place: arguments on a method-level attribute, or none on a service-level one |

### 4.2 Streams: `IAsyncEnumerable<T>` and `ChannelReader<T>`

A method can return a stream, take streams as parameters, or both. Items flow one by one while the call runs, in both directions (a server can stream to a client and a client to a server: the peers are symmetric).

```csharp
[RpcService]
public interface IMarket
{
    IAsyncEnumerable<Tick> Ticks(string symbol);            // stream result
    ChannelReader<Trade> Trades(string symbol);             // a ChannelReader result works the same way
    Task<long> Upload(IAsyncEnumerable<Order> orders);      // stream parameter, ordinary result
    IAsyncEnumerable<Fill> Execute(ChannelReader<Order> orders);   // streams both ways
}
```

**Calling.** The proxy method keeps the `Async` name, returns the stream itself (not a `Task`), and takes a `CancellationToken` as its last parameter:

```csharp
MarketProxy market = await client.GetProxyAsync<MarketProxy>();

await foreach (Tick tick in market.TicksAsync("EURUSD", cancellationToken))
{
    if (tick.Price > limit)
    {
        break;                              // stops the producer on the other side
    }
}

long count = await market.UploadAsync(ReadOrders(), cancellationToken);   // cancelling stops ReadOrders and fails the call

ChannelReader<Trade> trades = market.TradesAsync("EURUSD");
while (await trades.WaitToReadAsync())
{
    while (trades.TryRead(out Trade trade))
    {
        Handle(trade);
    }
}
```

**Serving.** The handler returns the stream, like any other result. Its `CancellationToken` is cancelled when the consumer stops (breaks out of its loop, cancels, disposes the enumerator) or the link ends, so pass it on with `[EnumeratorCancellation]`. A stream parameter arrives as a ready-to-read `IAsyncEnumerable<T>` / `ChannelReader<T>` in the request (`request.Orders`):

```csharp
public sealed class MarketService : MarketBase
{
    public MarketService(IRpcEndpoint endpoint) : base(endpoint) { }

    protected override async IAsyncEnumerable<Tick> Ticks(MarketProxy sender, TicksRequest request,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            yield return await _feed.NextAsync(request.Symbol, cancellationToken);
        }
    }

    protected override async Task<long>? UploadAsync(MarketProxy sender, UploadRequest request, CancellationToken cancellationToken)
    {
        long count = 0;
        await foreach (Order order in request.Orders)
        {
            count++;
        }
        return count;
    }
}
```

A method that returns a stream has a single handler method (no sync/async pair), returning `IAsyncEnumerable<T>?` or `ChannelReader<T>?`; returning `null` fails the call. Methods with streams get no `MOneWay` variant and no `MReceived` event.

**What happens:**

| Topic | Behaviour |
|---|---|
| Flow control | Credit based: a producer sends at most `StreamWindow` items (default 256, section 8.4) ahead of what the consumer has read; the consumer gives credit back every half window. Large items are also paced by bytes: with items over 2 KB the producer keeps about 512 KB unacknowledged (fewer items in flight, sized to the running average), tells the consumer, and the consumer credits every half of that, so a link with a large socket buffer never holds megabytes of one stream. A slow consumer holds the producer (its `MoveNextAsync` / `ReadAsync` waits), nothing piles up in memory, and the producer does not pull items from its source while it has no credit |
| Ordering | Items arrive in order. Several streams and calls on one channel and on other channels interleave without blocking each other; an item larger than `InterleavingThreshold` is chunked like any message (section 19) |
| End and errors | The consumer's loop ends when the producer completes. A producer that throws ends the consumer with `RpcResponseException` carrying the message. A stream result can be enumerated once |
| Cancellation | Breaking out of `await foreach`, cancelling the call's token or the `WithCancellation` token, or disposing the reader stops the producer: its token is cancelled and it is disposed. Cancelling the token of a call with stream parameters stops the producers and fails the call with `OperationCanceledException` |
| Link loss | A stream a client reads from a server waits for the link to come back and continues (below, `StreamResume`, 2 minutes by default). Every other stream on the link ends: the consumer gets `RpcResponseException` with `ErrorCode = LinkLost`, the producer's token is cancelled |
| Stream link | Streams get a WebSocket of their own next to the link (`StreamLink`, on by default, section 8.3): the client opens it right after the handshake when either side hosts a streaming service, to the same host and port (or the server's `StreamPort`), and joins it to the link with a one-time token and a proof of the link key, so there is no second login, key exchange or client in `server.Clients`. Stream items, credit and the calls that carry stream parameters go there; everything else stays on the link, so a busy stream never sits in front of small calls (not in WebSocketLite's queues, not in the socket buffers, not behind a TCP retransmit); on the same machine 4 small callers next to a 16 KB stream went from 12.5k to 56k calls/s (p99 9.5 ms -> 0.27 ms), and on a 20 ms link with 1% loss calls stay at their own 31 ms instead of 450 ms. A call with a stream result stays on the link in order with the channel's other calls; a call with stream parameters goes on the stream link ahead of its items, so it may overtake calls sent before it on the same channel. If the stream link drops, the link is closed too and its streams resume on the next one like after any link loss; if it can't be opened, streams stay on the link. Not used on loopback, Unix socket or forwarded channels (a relay passes their items on its own links) |
| Timeouts | A streaming call is not subject to `RequestTimeout`: it lasts as long as its streams |
| Security and compression | Items follow the method's flags like any message (section 12): `RequireEncryption` items are always encrypted and refused if they arrive in plaintext |
| Loopback | On an in-memory link (section 15) the consumer pulls straight from the producer's enumerator or reader, by reference: no serialization and no credit frames. With `LoopbackDetection.Disabled` items are serialized and credited as on a socket |
| Forwarding, Unix socket, mesh | Streams work through forwarding nodes and mesh relays (each hop relays the items with its own settings; credit flows end to end) and over a Unix socket link |
| Cost | No allocation per item beyond the item itself (a `byte[]` item is a new array on the receiver; an `int` stream measures about 1 byte per item, both ends together, from the occasional credit frame): a fixed ring of `StreamWindow` slots per stream, pooled send buffers, no extra threads or timers |
| Blob | The `Blob` flag does not apply to a method with streams |

**Surviving a dropped link.** When the link drops, a stream does not fail, whichever way it flows: a stream the client reads from the server, a stream parameter the client sends, or both at once. The consumer waits (a client's reader raises `Interrupted`, and a `MoveNextAsync` or `ReadAsync` in progress simply waits; a server's handler reading a stream parameter keeps reading what arrived and then waits); the producer keeps running up to its credit and keeps the items not acknowledged yet. The streaming call waits too: a handler that returns while the link is down has its answer kept and sent on the next link. When the client reconnects to the same server, the channel restore names each stream with its counts and each call it still waits for, the producers send again what was lost in flight, and the reader raises `Resumed`: every item arrives once and in order, both ways, as if the link had never dropped. The proxy method returns an `RpcStreamReader<T>` (typed as `IAsyncEnumerable<T>` or `ChannelReader<T>`), which carries the events:

```csharp
var ticks = (RpcStreamReader<Tick>)market.TicksAsync("EURUSD", cancellationToken);
ticks.Interrupted += (_, _) => ShowBanner("Feed paused, reconnecting...");
ticks.Resumed += (_, _) => HideBanner();

await foreach (Tick tick in ticks)
{
    Handle(tick);                                   // no gap and no repeat across the drop
}

// Or wait for it explicitly: true once the stream is live again, false if it ended instead.
if (ticks.State == RpcStreamState.Interrupted && !await ticks.WaitResumedAsync())
{
    // ended (the link did not come back in time): the loop above throws LinkLost
}
```

| Topic | Behaviour |
|---|---|
| Setting | `StreamResume` (link setting, the server's applies; default 2 minutes, `TimeSpan.Zero` turns it off) |
| Which streams | Result streams (once the call was answered), stream parameters and duplex methods of calls a client made to a server, and the call's answer. Not on routed channels (`@callsign`, forwarding): those end with `LinkLost` as before |
| The handler | A streaming call that can wait gets `CancellationToken.None` instead of the link's token: its handler is not cancelled by a drop. A call the client still waits for that the server no longer has fails with `LinkLost` |
| `State` | `Live`, `Interrupted` (waiting for the link) or `Ended` (completed, failed or cancelled; items already received can still be read) |
| Events | `Interrupted` and `Resumed`, raised on the thread pool. Every drop raises `Interrupted`; every resume raises `Resumed` |
| Gives up | The link not back within `StreamResume` (the client fails the reader, the server's sweeper ends the producer), the client back on another server or a restarted one, the client disconnecting or disposed on purpose: the reader fails with `ErrorCode = LinkLost` and `WaitResumedAsync` returns false |
| Consumer stops meanwhile | Breaking out, cancelling or disposing while interrupted ends the reader at once; the server ends the producer when the client comes back without it (or when the time runs out) |
| Cost | The server keeps each stream's unacknowledged frames (at most one `StreamWindow` of items, released as credit comes back) instead of reusing them at once; a parked stream holds that memory until it resumes or expires. No timer: the server's pending-call sweeper and the client's heartbeat check the deadlines |
| Wire | `ReserveChannelRequest.Streams` names each waiting stream with its counts (a reader: items received and credit given; a writer: items sent and credit got) and `Calls` the callback ids of the calls the client waits for; `ReserveChannelResponse.Resumed` lists the streams the server continues with its counts for those it reads; each producer sends the missed items before the answer |

**Named sessions: surviving a restart, in both directions.** A dropped link is not the only way to lose a stream: the client process can crash or be redeployed (a browser tab can reload), and the server can restart. Open the stream as a named session and opening the same name again continues after the last item the consumer finished, whichever side restarted and whichever way the stream flows. Each side keeps a journal of the items it produced that the other side has not committed, where they survive a restart, and sends them again first. Every streaming method gets a proxy overload that takes an `RpcStreamSession` (a string converts to one); the name is yours and unique within the client, such as a feed and a trading day:

```csharp
// Client: the same line after a crash or a restart continues where the last run stopped.
var executions = (RpcStreamReader<Execution>)broker.ExecutionsAsync(account, "Alpaca-Executions-20261201", cancellationToken);
await foreach (Execution execution in executions)
{
    Book(execution);                    // committed when the loop asks for the next one
}

// Commit yourself, for example after a database transaction:
var session = new RpcStreamSession("Alpaca-Executions-20261201") { AutoCommit = false };
var stream = (RpcStreamReader<Execution>)broker.ExecutionsAsync(account, session, cancellationToken);
await foreach (Execution execution in stream)
{
    batch.Add(execution);
    if (batch.Count == 100)
    {
        await SaveAsync(batch);
        stream.Commit();                // everything read so far; or Commit(stream.Sequence)
    }
}
```

```csharp
// Client sending a stream parameter: start the source where this process left off (0 for a new session). After a
// restart, the items the server did not commit go out again from the journal first, then the source continues.
var session = new RpcStreamSession("Orders-20261201");
long position = await session.PositionAsync();          // stream parameter 0; PositionAsync(1) for the second
long booked = await ledger.BookAsync(account, orders.ReadFrom(position), session, cancellationToken);

// Server: a stream parameter continues at request.Session.InputFrom(0). The server's reader of the session may still
// be waiting with its handler running (the client restarted): then that handler goes on and answers this call.
protected override async Task<long>? BookAsync(LedgerProxy sender, BookRequest request, CancellationToken cancellationToken)
{
    long index = request.Session?.InputFrom(0) ?? 0;    // index of the first order this handler reads
    await foreach (Order order in request.Orders)
    {
        await _db.BookAsync(order, index++);             // committed when the loop asks for the next one
    }
    return index;
}
```

```csharp
// Server: start at request.Session.From when the producer is gone (a restarted server).
// The items in the server's journal from the client's count go out first; From is where the journal ends.
protected override async IAsyncEnumerable<Execution> Executions(BrokerProxy sender, ExecutionsRequest request,
    [EnumeratorCancellation] CancellationToken cancellationToken)
{
    long from = request.Session?.From ?? 0;
    await foreach (Execution execution in _journal.ReadAsync(request.Account, from, cancellationToken))
    {
        yield return execution;
    }
}
```

| Topic | Behaviour |
|---|---|
| The store | Per stream of a session: its id (a Guid made on first use), the number of items committed and, for a stream this side produces, a journal of the items sent and not committed yet (`IRpcStreamJournal`). In `RpcStreamSession.Store` or `RpcStreamSession.DefaultStore`; the server's own in `RpcServer.StreamSessions` (default `RpcStreamSession.DefaultStore`). Default: `RpcFileStreamSessionStore`, one file for all session records (streams/sessions.wsl in the storage folder, `Rpc:Storage:Path`, section 8.2; default LocalApplicationData/WebSocketLite/&lt;entry assembly&gt;) of fixed 128-byte slots (`SessionSlots`, 4096 by default, about 512 KB; a deleted or expired name's slot is reused), mapped into memory: a commit is one 8-byte write at the session's own position in the page cache (it survives a crash of the process at once; the client's heartbeat flushes it to disk). Journals: one file per producing stream (journals/&lt;id&gt;.wslj), plain positional writes to the page cache (no fsync: a crash of the process loses nothing, a power cut may), trimmed as the consumer commits. Slots are cache-line aligned; one process opens the file at a time, so give a second instance of the same app its own directory. In Blazor WebAssembly `AddWebSocketLiteBlazor` installs the browser store: ids and counts in localStorage (a commit is an 8-byte write into a pinned array that JavaScript flushes once per turn of the event loop), journals in IndexedDB, loaded before the client connects, so a reloaded tab continues its sessions like a restarted desktop process. `RpcMemoryStreamSessionStore` keeps them in memory. Cleanup: a session not opened or closed for `SessionTimeout` (default 3 days) is deleted with its journal, and so is a journal no session refers to; open sessions and journals are never touched (section 8.2). Your own store: `IRpcStreamSessionStore` (`Open`, `Delete`, `OpenJournal`, `ReadyAsync`, `Cleanup`) |
| Commit | `AutoCommit` (default): an item is committed when the consumer asks for the next one, so after a crash only the item in hand comes again. `AutoCommit = false`: `Commit()` (all read so far) or `Commit(sequence)`. `reader.Sequence` is the session-wide index of `Current`, `reader.Committed` the count committed, `reader.SessionId` the id |
| Server commit | The client gives credit back only for committed items, so the server keeps exactly the items not committed yet (at most one `StreamWindow`). With manual commits the stream waits once a window of items is read and not committed |
| Client restarts, server kept the producer | Since the old link dropped the server's producer waits (`StreamResume`, 2 minutes by default), registered under the session id. The new call takes it over: the server sends the items from the client's committed count again and goes on; the handler is not called again |
| Server restarted (or the producer expired) | The items in the server's journal from the client's committed count go out again, then the handler is called with `request.Session` (`RpcStreamResume`: `SessionId`, `From`) where the journal ends (the client's count without a journal). Return the items from `From` on: the reader numbers the first item it gets by its session index |
| Stream parameters: client restarts | Start the source at `await session.PositionAsync(index)`. The client's journal sends first what the server did not commit; a server reader of the session that waits with its handler running takes the new call over (it drops what it already had, the handler goes on and answers the new call) |
| Stream parameters: server lost the handler | The new handler starts at `request.Session.InputFrom(index)`, the count the server committed (kept in its store); what the client sends again before it is dropped. An ordinary call's journals go once the call succeeds |
| Busy | The producer of the session still runs on a link the server has not seen end yet: the call fails with `ErrorCode = SessionBusy` (`ex.IsRetryable`); open it again shortly |
| One at a time | A name is open once at a time (another open throws `InvalidOperationException` until the reader is disposed) |
| Forgetting | `store.Delete(name)` starts the name over (a new session id from item 0). A completed stream keeps its count: reopening it asks the handler for the items after it |
| Cost | Without a session: nothing. With one: a pointer write per item on the consumer (auto-commit), a journal write per Items frame on the producer (to the page cache, or IndexedDB in a browser) and 24 bytes per stream in the call's request (`Sessions`: id and from) |

### 4.3 Descriptive parameters in RPC logs

Every generated request and response type has a `ToString()` that names the call and lists its parameters (or its result) by name: `Type: PlaceOrderRequest; Symbol: MSFT; Quantity: 1,500`. WebSocketLite logs each message it sends with that text, so with debug logging on you get a readable trace of every call without writing any logging code. Attributes on the parameters and on the return value (`[return: ...]`) choose how each value is printed, for example to mask a password or to show the size of an array instead of its contents.

```csharp
[RpcService]
public interface IOrders
{
    [return: StringFormatterN2]
    decimal PlaceOrder(
        [StringFormatterText(maxLengthToDisplay: 12)] string symbol,
        [StringFormatterN0] int quantity,
        [StringFormatterPriceN2] double limit,          // NaN prints as (Market)
        [StringFormatterText(mask: true)] string pin,   // never printed
        [StringFormatterBytesCount] byte[] document,
        [StringFormatterDateTimeF3] DateTime sentAt);
}
```

With `WebSocketLite.Transport.RpcTransport` at `Debug`, the caller logs the request and the handler's side logs the response:

```
TwoWay request sent to desk-1/3 (#17): Type: PlaceOrderRequest; Symbol: MSFT; Quantity: 1,500; Limit: (Market); Pin: (***); Document: 48,213 byte(s); SentAt: 2026-12-05 14:03:27.415
TwoWay response sent to desk-1/3 (#17): Type: PlaceOrderResponse; Result: 1,234.50
```

```json
"Logging": { "LogLevel": { "WebSocketLite.Transport.RpcTransport": "Debug" } }
```

| Attribute | Prints |
|---|---|
| (none) | The value's own `ToString()` (`null` prints as nothing) |
| `[StringFormatter("format")]` | The value with a .NET format string, such as `"n3"` or `"yyyy-MM"` |
| `[StringFormatterN0]`, `N2`, `N4` | Numbers with 0, 2 or 4 decimals and group separators |
| `[StringFormatterPriceN2]`, `PriceN4` | Like N2 / N4, with NaN printed as `(Market)` |
| `[StringFormatterDate]`, `DateTimeF0`, `DateTimeF2`, `DateTimeF3`, `TimeF0`, `TimeF2`, `TimeF3` | `yyyy-MM-dd`, `yyyy-MM-dd HH:mm:ss` with 0, 2 or 3 fraction digits, or the time alone |
| `[StringFormatterText(maxLengthToDisplay: 30, mask: false)]` | A string cut after 30 characters with its length (`Lorem ipsum... 1,204 char(s)`), or `(***)` with `mask: true` for passwords, keys and tokens |
| `[StringFormatterBytesCount]` | The length of a `byte[]`: `48,213 byte(s)` |
| `[StringFormatterItemsCount]` | The number of items of a list or array: `12 item(s)` |
| `[StringFormatterItemsList(separator, emptyValue, nullValue, maxItemsCount)]` | The items themselves: `3 items (A; B; C)`, cut after `maxItemsCount` with `and N more` |

Every attribute takes `nullValue` (default `(Null)`). Your own: derive from `StringFormatterAttribute` and override `Format(object? value)`; the generator creates each formatter once, as a static field of the request or response type, from the constant arguments you give it.

Notes:

- Requests and responses are logged at `Debug`, pings at `Trace`, by the side that sends them (with debug on at both ends, each call shows up once on each side). `ToString()` runs only when that level is enabled, so the formatting costs nothing in production.
- A result made of several values (a tuple or a type with properties) takes one `[return: ...]` per value, in order; they are applied only when their number matches the number of values.
- Put a masking or counting formatter on anything secret or large: without one, a parameter is printed in full, and an array prints as its type name (`System.Byte[]`).
- `ToString()` is ordinary generated code: use it in your own logs too (`logger.LogInformation("{Request}", request)` in a handler).

---

## 5. Hosting a server

A server is an `RpcServer` (services, connections, settings). It can be hosted three ways.

### 5.1 `RpcServerHost`: the library listens itself (recommended)

```csharp
services.AddRpcServerHost("Main", (sp, server) => [new Greeter(server), new Orders(server)]);
// or with options in code:
services.AddRpcServerHost(new RpcOptions { Name = "Main", Listen = new RpcAddress(8080) }, (sp, server) => [...]);

RpcServerHost host = provider.GetRpcServerHost("Main");   // GetRpcServerHost() for the unnamed one
await host.StartAsync();   // returns once listening; throws if the port can't be opened
host.Server;               // the RpcServer
host.ListenerName;         // "Kestrel" or "HttpListener"
host.UsesTls;              // whether it listens with TLS
await host.StopAsync();    // closes every connection
```

**Which web server listens** (`"Listener"` in configuration, `RpcOptions.Listener` in code):
- `Auto` (default): **Kestrel** when the app references `WebSocketLite.Kestrel`, else `HttpListener`.
- `Kestrel`: the same, but if the package is missing it logs a loud warning and falls back to `HttpListener`.
- `HttpListener`: always the built-in `HttpListener` (http.sys on Windows).

Prefer Kestrel: HttpListener is much slower for messages of 16 KB and up, and on Windows listening on all interfaces needs a URL reservation (`netsh http add urlacl url=http://+:8080/ws/ user=Everyone`) and its TLS needs a certificate bound with `netsh http add sslcert`.

**TLS on Kestrel:** set `"UseTls": true` (uses Kestrel's default certificate: the ASP.NET Core development certificate or `Kestrel:Certificates:Default`) or set `"CertificatePath"` to a `.pfx` (that alone turns TLS on), with `"CertificatePassword"` kept out of appsettings.json (user secrets, environment). Clients then dial with `"UseTls": true`.

**Plain HTTP requests** on the HttpListener host: pass an `IHttpRequestProcessor` (`Task<bool> ProcessRequestAsync(HttpListenerContext)`, return `true` when handled) as the last argument of `AddRpcServerHost`. Kestrel ignores it (with a warning) and answers other requests with 400. Blob transfer requests (`/ws/blob/...`) are always served, on both listeners.

`RpcServerHost` also does by itself what an ASP.NET app must do by hand: it enables loopback links for its port (section 15), opens its Unix socket (section 16), serves Blob transfers (section 13) and starts dialing the `Dial` addresses.

### 5.2 Your own ASP.NET Core app (Kestrel)

```csharp
builder.Services.AddRpcServer("Main", (sp, server) => [new Greeter(server)]);   // or AddRpcServer(new RpcOptions {...}, ...)
var app = builder.Build();
RpcContracts.Register(app.Services.GetRpcConfiguration());
RpcServer rpc = app.Services.GetRpcServer("Main");

app.UseWebSockets();
app.UseRpcBlobs(rpc);           // WebSocketLite.Kestrel: serves /ws/blob/... (before auth and body-reading middleware)
app.Use(async (context, next) =>
{
    if (context.WebSockets.IsWebSocketRequest)   // optionally also check context.Request.Path == "/ws/"
    {
        var socket = await context.WebSockets.AcceptWebSocketAsync();
        await rpc.RegisterClientAsync(socket, context.RequestAborted, transportEncrypted: context.Request.IsHttps);
    }
    else
    {
        await next();
    }
});

rpc.EnableLoopback(port);       // optional: in-process clients dialing this port link in memory (section 15)
rpc.EnableUnixSocket(port);     // optional: same-machine clients move to a Unix socket (section 16)
rpc.StartDialing();             // optional: dial the configured Dial addresses
```

Pass `transportEncrypted: true` when the socket came in over TLS: the link then skips WebSocketLite's own encryption instead of encrypting twice. You configure Kestrel's ports and certificates yourself. Clients dial `ws(s)://host:port/ws/`, the fixed path.

### 5.3 Several endpoints in one process

Each named endpoint under `Rpc:Endpoints` is its own server, client or host: `AddRpcServerHost("External", ...)`, `AddRpcServerHost("Internal", ...)`, `AddRpcClient("Upstream")`. See [section 17](#17-forwarding-proxy-nodes) for relaying between them.

### 5.4 Server API

| Member | Purpose |
|---|---|
| `Clients`, `Peers` | Connected peers (copy-on-write snapshots, safe to iterate) |
| `ClientConnected`, `ClientDisconnected`, `ClientStateChanged`, `PeerConnected`, `PeerDisconnected` | Connection events (section 20) |
| `HandshakeValidator` | `Func<RpcConnection, string?>`: return a reason to refuse a connection in the handshake, or null to accept (the connection's `Name`, `RemoteNodeId` are known) |
| `ForwardTarget`, `ForwardTo`, `RoutesProvider`, `GetRoutes(...)` | Forwarding (section 17) |
| `Blobs` | Blob transfer tickets (section 13) |
| `Options` | The server's `RpcOptions` |

---

## 6. Clients

### 6.1 Creating and connecting

```csharp
services.AddRpcClient("Server");                                          // endpoint "Server" from configuration
services.AddRpcClient("Server", (sp, client) => [new MyCallbacks(client)]); // with services the server can call
RpcClient client = provider.GetRpcClient("Server");

// Without DI:
var client = new RpcClient(new RpcOptions
{
    Name = "My Client",
    Dial = [new RpcAddress("localhost", 8080)],
}, channelFactory: null, loggerFactory: null, handlersFactory: c => [new MyCallbacks(c)]);
```

`ConnectAsync(mode, cancellationToken)`:

| `ConnectionMode` | Behaviour |
|---|---|
| `Connect` (default) | One attempt; throws on failure, returns `true` on success |
| `Monitor` | One attempt now (returns `true`/`false`, never throws), then keeps retrying in the background every `ReconnectInterval`; `Connected` fires when a link comes up |
| `Wait` | Doesn't return until a link is up (dialed by this client, or dialed in by its server when the client also `Listen`s); retries every `ReconnectInterval` |

After the first link, the client **reconnects by itself** after any drop. Channels it opened are restored on the new link, event subscriptions included, and the same proxy objects stay valid. Calls in flight when the link drops fail (`InvalidOperationException` "transport disconnected", or a timeout). `DisconnectAsync()` closes the link and stops reconnecting; `DisposeAsync()` too.

**Connecting, then Connected.** A link is `ConnectionState.Connecting` from the moment its socket opens until its handshake was accepted and the client's channels were restored; only then is it `Connected` (`StateChanged(Connected)`, before `Connected` / `Reconnected`). So `Connected` always means usable. Calls, one-way requests and `GetProxyAsync` made while a link is `Connecting` are held, in the order they were made, and go out once it is usable, behind the handshake and the restored channels. That includes a link the server moves to its Unix socket (section 16): what was held goes out on the socket link. If the link fails before it is usable, the held calls fail with `InvalidOperationException` and can be retried. A server accepts nothing but the handshake on a link it has not accepted yet: any other request gets `RpcResponseException` with `ErrorCode = NotReady` (`ex.IsRetryable`) and is not acted on. On the server, an accepted link is `Connected` once its handshake is accepted.

With several `Dial` addresses, a client tries them in turn (failover).

`RpcClient.PingAsync(address, timeout)` (static) checks that a server answers, without connecting. `client.LastPingLatency` / `LastPingOnUtc` show the heartbeat.

**`RpcClientFactory`** (`services.AddRpcClientFactory()`, `provider.GetRpcClientFactory()`) caches one connected client per address: `await factory.GetClientAsync(new RpcAddress("host", 8080), "My Client", ConnectionMode.Connect)`.

### 6.2 Proxies (channels)

```csharp
GreeterProxy a = await client.GetProxyAsync<GreeterProxy>();                  // a new channel each call
GreeterProxy b = await client.GetProxyAsync<GreeterProxy>(authToken: token);  // carries an auth token (section 7)
GreeterProxy s = await client.GetSharedProxyAsync<GreeterProxy>();            // one shared channel per peer and type
WorkerProxy  w = await client.GetProxyAsync<WorkerProxy>("Worker-1");          // a routed channel (section 17)
a.Dispose();                                                                   // releases the channel on both sides
```

A channel is cheap: a 16-bit id on the link. Calls on one channel are ordered as sent for one-way calls and events; two-way calls run concurrently on the receiving side (each handler runs as soon as its request arrives; answers come back in any order and are matched by id). Use separate channels for independent streams of work. A link supports up to 256 two-way calls in flight at once.

`client.State` (`ConnectionState`), `client.IsLoopback`, `client.IsUnixSocket`, `client.HasHttpChannel` (Blob side channel in use) describe the current link.

---

## 7. Calling in both directions, events, auth tokens

**Either side can host services and call the other.** A client passes services in `AddRpcClient(..., (sp, client) => [new MyCallbacks(client)])`; a server's service calls back through the caller's peer:

```csharp
protected override async Task<string>? CallBackAsync(OrdersProxy sender, CallBackRequest request, CancellationToken ct)
{
    var callbacks = await sender.Peer.GetProxyAsync<ClientCallbackProxy>();   // a channel to the calling client
    return await callbacks.AnswerAsync(request.Text);
}
```

**Server to all clients (broadcast):** a service's `Channels` property lists the proxies peers opened to it; call the one-way methods on them:

```csharp
foreach (OrdersProxy channel in Channels)
{
    channel.OrderFilledOneWay(order.Id);   // arrives as OrderFilledReceived on the client's proxy
}
```

**Events (`MReceived`):** when one side calls `M` on a channel, the other side's proxy for that channel raises `MReceived` (if it doesn't host a service for it). Subscribing sends a subscription to the other side once, and again after reconnects. The sender can check `channel.IsSubscribedTo("OrderFilled")` to push only to subscribers. For two-way calls, set `e.Response` in the handler to answer.

```csharp
OrdersProxy orders = await client.GetProxyAsync<OrdersProxy>();
orders.OrderFilledReceived += e => Console.WriteLine($"filled {e.Request.Id}");
```

**Servers dialing clients:** a client can `Listen` too, and a server can `Dial` it. Node ids keep exactly one link per pair of nodes even if both dial.

**Auth tokens:** `GetProxyAsync<T>(authToken: bytes)` attaches a token to every call on that channel. The handler reads it as `sender.AuthToken` and decides. The library doesn't interpret tokens: they are your access control. A pre-shared key (section 10) is not access control.

**Checking a token once per channel:** verifying a token (a certificate signature, a database lookup) on every call is wasted work, so a channel can remember the decision. Check on the channel's first call (the token arrives with calls), store the result with `SetTrust`, and read it on later calls with `TryGetTrust`: one reference compare and one `Environment.TickCount64` read, no allocation. The decision holds while the channel's `AuthToken` is the same token (a call that carries the same bytes keeps the channel's array, so the reference changes only when the token does) and until the expiry tick, so expiry is enforced without timers. A new token or a passed expiry makes `TryGetTrust` return false and the handler checks again; `ClearTrust()` forgets the decision, for example when the trusted keys change.

```csharp
private bool IsTrusted(RpcChannel channel)
{
    if (channel.TryGetTrust(out int level))
    {
        return level != 0;
    }
    byte[]? token = channel.AuthToken;                            // read once: the decision is for this token
    bool ok = Verify(token, out TimeSpan validFor);               // your check, e.g. a certificate and its expiry
    long expires = Environment.TickCount64 + (long)(ok ? Math.Min(validFor.TotalMilliseconds, 3_600_000) : 10_000);
    channel.SetTrust(token, ok ? 1 : 0, expires);                 // refusals are cached briefly too
    return ok;
}
```

The expiry is a `TickCount64` value (milliseconds, monotonic). Capping it (an hour above) bounds the drift between a certificate's wall-clock expiry and the tick. The level is yours to define (for example 1 member, 2 manager).

### 7.1 Groups: one call to many channels

A group is a live set of channels of one service that one call reaches: a chat room, every tab of a user, every channel except the sender. You build a group once and pass it to a generated overload of a one-way method; the library keeps its members current as channels open, close, change user, drop with their link and come back with a reconnect. On an endpoint with a mesh the same groups are mesh-wide (section 7.2), and a group call collects every member's answer.

**Turning it on.** Add `Groups = true` to the service. The generator then emits, for that service only:

| Generated | What it is |
|-----------|------------|
| `XxxBase.Groups` | The service's `RpcGroups`: explicit groups by name, `All`, one group per user, filters, derived groups |
| `void MOneWay(RpcGroupTarget group, ...)` on `XxxBase` | For every method with no result, no stream and no Blob payload. Builds the request once and sends it to every member |
| `Task<RpcGroupReply<T>[]> MAsync(RpcGroupTarget group, ..., CancellationToken)` on `XxxBase` | For every method without a stream or Blob payload: calls every member and returns one reply per member (section 7.2) |
| `IXxxBroadcast` | The one-way calls of the service, implemented by `XxxProxy` (one channel) and `XxxGroupTarget` (a group) |
| `XxxGroupTarget` / `XxxBase.ForGroup(group)` | A group as an `IXxxBroadcast`, for code written against the interface (and test doubles) |

A method opts out with `[RpcMethod(Group = false)]`. `Groups = true` on a service with no method that can be sent to or called on a group is warning WSL008.

```csharp
[RpcService(Groups = true)]
public interface IChat
{
    int Join(string room);                       // has a result: a group call, no group send
    void Login(string user);
    void Post(string room, string text);
    void Message(string room, string from, string text);   // pushed to rooms
}

public sealed class ChatService : ChatBase
{
    private readonly RpcGroup _admins;

    public ChatService(IRpcEndpoint endpoint) : base(endpoint)
    {
        // Rule and derived groups: build once, keep in a field.
        _admins = Groups.Where(ch => ch.User is { } user && user.StartsWith("admin:"));
    }

    protected override int Join(ChatProxy sender, JoinRequest request, CancellationToken ct)
    {
        RpcGroup room = Groups[request.Room];                    // explicit group: same name, same object
        room.Add(sender);
        MessageOneWay(room.Except(sender), request.Room, "server", $"{sender.User} joined");
        return room.LocalCount;
    }

    protected override void Login(ChatProxy sender, LoginRequest request, CancellationToken ct)
    {
        // After checking the caller (see SetTrust above): the channel joins Groups.User(request.User).
        sender.SetUser(request.User);
    }

    protected override void Post(ChatProxy sender, PostRequest request, CancellationToken ct)
    {
        if (!Groups[request.Room].Contains(sender))
        {
            return;                                             // authorization stays in the handler
        }
        MessageOneWay(Groups[request.Room], request.Room, sender.User ?? "?", request.Text);
    }

    public void Announce(string text)
    {
        MessageOneWay(Groups.All, "*", "server", text);         // every channel of the service
        MessageOneWay(_admins, "*", "server", "sent: " + text);
    }
}
```

The client sees nothing new: pushes arrive as `MessageReceived` on its `ChatProxy`, exactly like a push to one channel.

**Kinds of groups** (all from `Groups`, all `RpcGroup`):

| Group | How members join and leave |
|-------|----------------------------|
| `Groups["room"]` | Explicit: `Add(channel)`, `Remove(channel)`, `Clear()`. `Groups.LeaveAll(channel)` leaves every explicit group. `Groups.TryGet(name, out group)` does not create one |
| `Groups[42L]` | Explicit by number (a room's database id), found without building a string: the group named `"#42"` (that one string is made when the group is created). `Groups.TryGet(id, out group)`, `group.Id`. Hold the `RpcGroup` you send to: a lookup takes the groups' lock |
| `Groups.All` | Every channel of the service |
| `Groups.User("alice")` | The channels whose `User` is `"alice"`: every tab and device of a user. `channel.SetUser(id)` (null clears it) moves the channel between user groups. Separate from `SetTrust`: trust is about a token, the user is about who the channel belongs to |
| `Groups.Where(ch => ...)` | The channels a filter accepts, tested when a channel opens or comes back, changes user or explicit memberships, and on `Groups.Refresh(channel)` / `RefreshAll()`. The filter runs under the groups' lock: keep it quick and do not change groups from it |
| `a.Except(b)`, `a.Union(b)`, `a.Intersect(b)` | Derived groups, updated whenever their sources change |
| `group.Except(channel)` / `Except(ch1, ch2)` | Not a group: an `RpcGroupTarget` for one send that skips those channels. A struct, so `MessageOneWay(room.Except(sender), ...)` allocates nothing |

An explicit group and a user group are the same object for the same name while anything holds them or they have members; an empty room nobody holds is collected, so rooms created on demand do not pile up. Keep rule and derived groups in fields: each `Where`, `Except(group)`, `Union` or `Intersect` call makes a new group that is maintained while it is referenced or has members. A group of one service cannot be passed to another service's overloads (`ArgumentException`). `group.Changed += (group, channel, joined) => ...` reports joins and leaves after they happen (not for `All`); `LocalCount`, `GetMembers()` and `Contains(channel)` read the current members.

**Membership lifecycle.** Members are the channels peers opened to the service (its `Channels`).

| Event | What happens |
|-------|--------------|
| Channel opened | Joins `All`, its user's group, and the filters and derived groups that accept it |
| `Add` / `Remove`, `SetUser` | The group, and every filter and derived group the change affects, swaps in a new member array |
| Channel released (either side disposed it) | Leaves every group at once |
| Link lost | Leaves every group at once (sends skip it); its explicit memberships and user are parked under its key: the peer's node id and the channel's 64-bit `Identifier`, which a restore keeps even when the channel id changes |
| Client reconnects and restores the channel | The parked memberships and user come back. No app code, no rejoin message |
| Never comes back | Parked entries older than `Groups.Grace` (default 2 minutes; at least four times the link's reconnect interval) are dropped the next time a channel of the service parks or comes back. There is no timer. `Groups.ParkedCount` shows how many are waiting |
| Server restart | Groups are not durable: user and rule groups rebuild as clients reconnect and call `SetUser` again; explicit rooms need the client or the app to join again, for example in `OnChannelAdded` |

**How a send works.** `MessageOneWay(group, ...)` builds the request once and calls `Groups.Send(target, request, flags)`. It reads the member array once, serializes the request once per serializer in use among the members (usually one) into a pooled, reference-counted buffer, and queues that buffer on each member's link. Each link's send loop writes its own envelope head (the type id from its contract layout and the channel's token) in front of the shared bytes, then compresses and encrypts with that link's settings, as for any call. Members on an in-memory link (section 15) get the request object by reference, so do not change a request once sent. Nothing is allocated per member, and nothing per send in steady state (measured by `GroupTests.GroupSend_AllocatesNothingPerMember`).

- Ordering per member is that of one-way calls: a group send and direct calls on the same channel arrive in the order they were made.
- A slow member holds nobody: its copy waits in its own link's queue.
- `RequireEncryption` methods are encrypted on every link and refused by a receiver that gets them in plaintext, as for a direct call.
- Pushes go to a member whether or not its proxy subscribed to the event; check `channel.IsSubscribedTo(...)` in a filter group if you need that.

**Configuration.** Groups have no configuration keys: set `Groups.Grace` in code, for example in the service's constructor.

**Compared with a loop over `Channels`.** `foreach (var ch in Channels) ch.MessageOneWay(...)` serializes the request once per channel and allocates a message per channel; a group send serializes once and allocates nothing per member, and its members follow reconnects.


### 7.2 Mesh groups, group calls, failover and queries

On an endpoint with a mesh (section 18), groups are mesh-wide: `Groups["room"]`, `Groups.All` and `Groups.User(id)` reach their members on every agent of the service's mesh network. That covers a room whose members are connected to different servers, or every tab of a user wherever it is connected. The service code is the same as in 7.1. No agent owns a mesh group: each agent keeps its own members in the group of the same name and service, and only announces to the mesh that it has members. A send reaches each member once, along the mesh routes. Without a mesh the same calls give local groups. `Groups.Local` keeps a group on one agent even when there is a mesh.

```csharp
public sealed class ChatService : ChatBase
{
    public ChatService(IRpcEndpoint endpoint) : base(endpoint)
    {
        Groups.Mesh.SenderRoles = ["gateway"];                 // optional: only gateways' sends are delivered here
    }

    protected override int Join(ChatProxy sender, JoinRequest request, CancellationToken ct)
    {
        RpcGroup room = Groups[request.Room];                  // on a mesh: the same room on every agent
        room.Add(sender);
        MessageOneWay(room.Except(sender), request.Room, "server", $"{sender.User} joined");
        return room.LocalCount;                                // members here; await room.CountAsync() for all
    }

    public async Task AnnounceAsync(string text)
    {
        MessageOneWay(Groups.All, "*", "server", text);                             // every channel, every agent
        MessageOneWay(Groups.User("alice"), "*", "server", text);                   // alice on any agent
        MessageOneWay(Groups.Mesh.Agents(roles: ["eu"]), "*", "server", text);      // the agents with role "eu"
        MessageOneWay(Groups.Mesh.Agent("pricer-2"), "*", "server", text);          // one agent: peer to peer
        MessageOneWay(Groups.Local["desk"], "*", "server", text);                   // this agent only

        // A group call: every member answers (clients that host the service handle it).
        RpcGroupReply<int>[] replies = await CountAsync(Groups["lobby"], "lobby");
        foreach (RpcGroupReply<int> reply in replies)
        {
            Console.WriteLine(reply.IsSuccess ? $"{reply.Agent}/{reply.Peer}: {reply.Value}" : $"{reply.Peer} failed: {reply.Error!.Message}");
        }
    }
}
```

| Group | Members |
|-------|---------|
| `Groups["room"]` | Explicit: each agent adds and removes its own channels; same name, same group on every agent |
| `Groups.All` | Every channel of the service on every agent of the network |
| `Groups.User(id)` | The channels with that user (`SetUser`) on every agent. User ids are not announced: a send goes to every agent that hosts the service, which delivers to its channels of that user |
| `Groups.Mesh.Agents(roles, callSigns)` / `Agent(callSign)` | Every channel of the service on the agents with one of the roles (as their certificates allow) and, when given, one of the call signs. This agent counts when it matches. Build once, keep in a field |
| `Groups.Local["room"]`, `Groups.Local.All`, `Groups.Local.User(id)` | This agent only, also on a mesh |

`room.Except(channel)` works as in 7.1 (it skips local channels). Derived and rule groups stay local. `group.Scope` says whether a group is `Local` or `Mesh`.

**Settings** (in code, on `Groups.Mesh`, before the service's first channel opens):

| Property | Default | Meaning |
|----------|---------|---------|
| `Network` | the endpoint's first network | The network the groups live in: tags are announced, sends travel and senders must be members only there. The same room name in two networks is two groups |
| `SenderRoles` | null (any member) | Sends and calls from other agents are delivered here only when the sending agent has one of these roles |
| `PreferDirect` | false | A send that reached an agent through a relay asks, in the background, for a direct link to it (`Mesh.DirectLinks`; one dial at a time per agent, a failure retried after 30 s), so later sends skip the relays. A send never waits for a dial |

**How it travels.** An agent with members of a mesh group announces a tag for it in its mesh record: 8 bytes of SHA-256 over the network, its key, the service, the kind and the name, so relays and other networks learn nothing readable. Messages, calls and queries name an explicit group by that tag only, never by its name: each agent finds its own group of the tag in one lookup, and room names never leave the agents that have members (user ids do travel with a send to a user). Tag changes (first member joins, last leaves) are batched and do not raise `AgentUpdated`. A send serializes the request once, delivers it to the local members, then sends one `GroupMessage` per next-hop link: over a direct link to an agent with members when there is one, else towards it along its best route, with one copy per link however many agents lie behind it. Relays forward without deserializing (split horizon: never back where it came from), deliver to their own members through the shared-frame path, and drop copies they have already seen (a ring of the last 4096 message ids), so cycles deliver once. A receiver checks that the link carries the network, that the sending agent is a member with a valid certificate (and `SenderRoles`), and refuses `RequireEncryption` methods that arrived in plaintext. Delivery is eventual and unacknowledged: a member who joins on another agent can miss sends made in the few milliseconds before its agent's announcement arrived, and order is kept per sending agent and member.

**Group calls.** For every method without a stream or Blob payload (`[RpcMethod(Group = false)]` opts out), the generator adds `Task<RpcGroupReply<T>[]> MAsync(RpcGroupTarget group, ..., CancellationToken)` to `XxxBase`. `T` is the method's result, or `RpcNone` for a method that returns nothing, in which case you only see success or failure. The call goes two-way to every member and returns one reply per member: `Value` or `Error`, plus `Agent`, `Peer`, `User`, and `Channel` for members on this endpoint. The member side handles it like any call from the server, so the client hosts the service (an `XxxBase`, as for any server-to-client call).

- **Serialization.** As for a group send, the request is serialized once and shared by every local link, each with its own callback id. Nothing is allocated per member but its slot in the answer array: each pending answer is a pooled completion (about 1.2 KB per call to 32 members on the calling thread, fixed part included). On a mesh group, each agent with members calls its own members and passes the call on. The answers come back hop by hop, serialized once per member, and each agent answers once per call however many paths reach it.
- **Timeout.** `Groups.CallTimeout` (default: the endpoint's `RequestTimeout` less half a second) bounds the whole call. Each hop passes on what is left less 200 ms, so the answers have time to come back. A member that has not answered in time gets an `RpcResponseException` with code `Timeout`; a handler that failed gets the error code and message.
- **Not in the replies.** Agents that are unreachable or do not answer in time are missing from the replies, not reported per member.
- **Encryption.** `RequireEncryption` calls and their answers are encrypted on every hop.

**Queries.** `await group.CountAsync()` and `await group.ListAsync()` work on every group. For a mesh group they ask, hop by hop, the agents that announced members; each answers once from its own arrays, and agents that do not answer within `RequestTimeout` are left out. `ListAsync` returns `RpcGroupMember(Agent, Peer, User)`: the agent's call sign, the peer's name and the channel's user.

**Groups follow the client.** With `Groups.FollowClients` (default true), the server tells the client which rooms (explicit groups, local and mesh) each of its channels is in. When the client restores the channel, it names those rooms again. A client that reconnects after the grace period, or fails over to another server of the service (another address in its `Dial` list, another agent), is put back in its rooms with no app code. Parked memberships (section 7.1) take precedence while they are valid.

Because the client names its own rooms, set `Groups.RestoreFilter = (channel, group) => ...` when being in a room is a privilege. It is asked for each named room (outside the lock), and returning false leaves the channel out of that room. `FollowClients = false` keeps room names on the server. Routed channels (through forwarding or mesh routes) do not carry room names.

**Wire.** Groups use these core contracts:

- 23 `GroupMessage`: one-way, on the system channel.
- 24 and 25 `GroupQuery`, request and response: two-way, hop by hop. They carry counts, lists and group calls; a call adds the sender, the request body and the remaining time budget, and its response carries one result per member.
- 26 `ChannelGroups`: from the server to the client.

Mesh records carry their group tags, and the channel reserve carries the room names. A local group call is an ordinary two-way request on each member's channel. Peers of 18.x and 19 refuse each other in the handshake.

---

## 8. Configuration reference

### 8.1 Layout

All settings live in one section (`Rpc` by default):

```json
{
  "Rpc": {
    "Contracts": [ "My.Contracts, 100", "Other.Contracts" ],
    "Storage": { "Path": "D:/OrderData/rpc", "SessionTimeout": "3d", "CleanupInterval": "1h" },
    "Defaults": {
      "UseCompression": true,
      "PingInterval": "00:00:05"
    },
    "Endpoints": {
      "Main": {
        "Name": "Order Server",
        "Listen": { "Host": "0.0.0.0", "Port": 8443 },
        "UseTls": true,
        "UseEncryption": true,
        "MaxMessageSize": 268435456,
        "BlobPort": 8443
      },
      "Upstream": {
        "Dial": [ { "Host": "10.0.0.5", "Port": 9000 } ]
      }
    }
  }
}
```

- `Contracts` (servers only): the contract assemblies (section 9).
- `Storage`: where WebSocketLite keeps what it writes to disk, how long, and when it cleans up (section 8.2).
- `Defaults` is applied first, then each endpoint's own keys on top, so an endpoint lists only what differs.
- Keys are flat: the `RpcOptions` keys and the `RpcConnectionOptions` keys sit side by side in an endpoint. The one nested object is `Mesh` (section 18.3).
- `Name` defaults to the endpoint's key.

### 8.2 Storage (`RpcStorageOptions`)

Named stream session records and journals (`streams/`, section 4.2) and, once a path is set, default Unix socket files (`sockets/`, when the path fits a socket: 100 bytes; else the runtime or temp folder) live in one folder. `Rpc:Storage` sets it for the process (`RpcStorage.Options` in code; set it before the first named session opens); `Storage` in `Defaults` or an endpoint is read over the process's values into `RpcOptions.Storage`, so it lists only what differs: a server then keeps its sessions and journals in its own folder (`RpcServer.StreamSessions`) and cleans them with its own timeout. Not used in a browser (Blazor keeps sessions in localStorage and journals in IndexedDB, cleaned the same way).

| Key | Default | Meaning |
|---|---|---|
| `Path` | LocalApplicationData/WebSocketLite/&lt;entry assembly&gt; (an endpoint: the process's) | The folder, created on first use. Give a second instance of the same app its own: one process opens a session file at a time |
| `SessionTimeout` | `3d` | A session not opened or closed for this long is deleted with its journal (opening the name again starts from the first item); so is a journal no session refers to that was not written for as long. Open sessions and journals stay. `0` keeps them for ever |
| `CleanupInterval` | `1h` | How often the cleanup runs, process-wide. Checked on the client heartbeat and the server sweeper (no thread or timer of its own), run on the thread pool, so it runs while the process has links. `0`: only when called |
| `CleanupOnStart` | `true` | A session store cleans up what expired while the process was away when it is first used |
| `SessionSlots` | `4096` | Sessions one session file holds (128 bytes each); a file made with more keeps them |
| `JournalCompactBytes` | `1MB` | A journal file moves its kept items to the front once more than this (and more than it keeps) lies before them |

Durations take `500ms`, `45s`, `30m`, `12h`, `3d` (fractions allowed) or a TimeSpan (`1.00:00:00`); sizes take bytes or `64KB`, `1MB`, `1GB`.

What the cleanup removes: expired sessions and their journals in every store of the process (the default store, servers' own stores, the browser store; a store not used yet in this process is opened for the cleanup and released again, and skipped when another process has it), journals no session refers to, the server's records of streams it read (`"\0" + session id`), and Unix socket files of processes that are gone. Run it yourself at any time:

```csharp
RpcStorageCleanup removed = RpcStorage.Cleanup();        // or await RpcStorage.CleanupAsync()
Console.WriteLine( sessions, {removed.Journals} journals, {removed.Files} files");
RpcStorageCleanup last = RpcStorage.LastCleanup;        // what the last run removed
store.Cleanup(TimeSpan.FromHours(12));                  // one store, with its own timeout
```

### 8.3 Endpoint keys (`RpcOptions`)

| Key | Default | Side | Meaning |
|---|---|---|---|
| `Name` | endpoint key (machine name in code) | both | Name the other side sees (logs, routes) |
| `Listen` | none | server, or a client that accepts | `{ "Host": "...", "Port": N }`; leave `Host` out (or `*`, `0.0.0.0`) for all interfaces |
| `Dial` | none | client, or a server that dials | Array of addresses. A client tries them in turn; a server dials all of them |
| `UseTls` | `false` | both | wss/https for Listen and Dial. A dialer must know it, so it isn't sent by the server |
| `SocketSendBufferSize` | `4194304` (4 MB) | both, Windows only | TCP send buffer of the sockets WebSocketLite dials and of its Kestrel listener. Windows defaults to 64 KB, which stalls a link with more than about 1 MB in flight (16 KB calls at 128 in flight: p99 21 ms instead of 2-4 ms). `0` keeps the system default. Ignored elsewhere: Linux and macOS size the buffer themselves. Under your own ASP.NET host set it on Kestrel: `builder.WebHost.UseSockets(o => o.CreateBoundListenSocket = ep => { var s = SocketTransportOptions.CreateDefaultBoundListenSocket(ep); s.SendBufferSize = 4 << 20; return s; })` |
| `Listener` | `Auto` | `RpcServerHost` | `Auto`, `Kestrel` or `HttpListener` (section 5.1) |
| `CertificatePath`, `CertificatePassword` | none | Kestrel host | `.pfx` for TLS; setting the path turns TLS on |
| `PreSharedKey` | none | both (same value) | Base64, at least 32 bytes once decoded (section 10) |
| `Loopback` | `true` | both | In-memory links within one process (section 15) |
| `UnixSocket` | `true` | both | Unix domain socket links on one machine (section 16) |
| `UnixSocketPath` | `wsl-<port>-<pid>.sock` in `sockets/` of the storage folder when one is configured and the path fits, else in `XDG_RUNTIME_DIR` or the temp folder | listener | Where the socket file goes (at most 103 bytes) |
| `Storage` | the process's (`Rpc:Storage`, `RpcStorage.Options`) | both | This endpoint's storage, read over the process's (section 8.2): a server's named stream sessions and journals (`streams/`) and their timeout, and the default Unix socket file (`sockets/`, when the path fits) |
| `MachineId` | OS machine id + machine name | both | Overrides how "same machine" is decided (containers sharing a socket folder) |
| `Forward` | none | server | Name of another endpoint whose peers routed channels are relayed to (section 17) |
| `NodeId` | random per process; for a mesh agent, derived from its call sign | both | Node identity for one-link-per-pair |
| `BlobPort` | `0` (off) | server | Port that serves Blob HTTP transfers, and turns on the transparent HTTP side channel for Blob calls (section 13). Use the listen port itself or another one |
| `BlobOrigins` | any | server | Browser origins allowed to send Blob transfers (CORS), e.g. `[ "https://app.example.com" ]` |
| `HttpBlobs` | `true` | both | Set `false` to keep every Blob payload on the link even when the server has a `BlobPort` |
| `StreamLink` | `true` | both | Gives streams a WebSocket of their own next to the link (section 4.2): opened by the client after the handshake, joined with a one-time token, no extra configuration. `false` on either side keeps streams on the link |
| `StreamPort` | `0` (the listen port) | server | Port that also accepts stream links, same host and TLS; `RpcServerHost` listens on it too (under your own ASP.NET host, map it yourself). Sent in the handshake: clients need nothing |
| `Mesh` | none | both | Mesh identity: `CallSign`, `Roles`, `Networks` (certificates), `Keys`, `Transit`, `Metadata`, `Description`, `Advertise`, `MaxHops`, `DirectLinks` (section 18.3) |

### 8.4 Link keys (`RpcConnectionOptions`)

These belong to the **server**. It sends them to every client in the handshake, whichever side dialed, and the client uses them from then on. Setting them on a client endpoint logs a warning.

| Key | Default | Meaning |
|---|---|---|
| `UseCompression` | `false` | Compress messages unless a service or method says otherwise (section 11) |
| `CompressionProvider` | `zstd` with WebSocketLite.Zstd, else `brotli` | `zstd` (WebSocketLite.Zstd), `brotli`, a name registered with `RpcProviders.RegisterCompression`, or a type name `"Namespace.Type, Assembly"` implementing `IRpcCompression` |
| `CompressionLevel` | `Low` | `Low`, `Medium`, `High` |
| `UseEncryption` | `false` | Encrypt messages unless a service or method says otherwise (section 10). Over TLS the link skips it |
| `EncryptionProvider` | `auto` | `auto` (AES-GCM when both sides have AES hardware, else XChaCha20), `chacha20`, `aesgcm`, or a type name implementing `IRpcEncryption` |
| `BufferSize` | `4096` | Initial receive buffer of a link; it grows to fit the messages received, up to 64 KB |
| `MaxMessageSize` | `16777216` (16 MB) | Largest message accepted; a peer that sends more is disconnected. Includes Blob payloads: **raise it for large uploads** (e.g. `268435456`). 0 or negative disables the limit |
| `InterleavingThreshold` | `65536` (min `16384`) | Messages larger than this are sent in chunks interleaved with other traffic (section 19) |
| `ConnectTimeout` | `00:00:05` | One connection attempt, handshake included |
| `ReconnectInterval` | `00:00:05` | Delay between attempts while disconnected |
| `PingInterval` | `00:00:05` | Client heartbeat; `00:00:00` disables it |
| `RequestTimeout` | `00:00:30` | An unanswered two-way call fails after this (`TimeoutException`). **Raise it if single calls carry very large payloads over slow links**. Streaming calls are exempt (section 4.2) |
| `StreamWindow` | `256` (max `32768`) | Credit window of a stream: items a producer may send before the consumer has read them (section 4.2) |
| `StreamResume` | `00:02:00` | How long a stream a client reads from a server waits for a dropped link to come back before it fails with `LinkLost`; zero turns it off (section 4.2) |
| `Serializer` | empty | Serializer of services' messages and stream items: `MemoryPack`, `MessagePack` or your own; empty picks the only one the process has, MemoryPack when there are several (section 3.1). Clients must have it |

A provider name that doesn't exist fails when the server is built, not on each connection.

### 8.5 Loading the configuration

```csharp
services.AddSingleton<IConfiguration>(configuration);   // section "Rpc" of the app's configuration (default)
services.AddRpcConfiguration("WebSocketLite");          // another key of the same configuration
services.AddRpcConfiguration(configuration.GetSection("Services:Rpc"));   // a section you already have
services.AddRpcConfigurationJson("""{ "Endpoints": { "Main": { "Listen": { "Port": 8080 } } } }""");   // root = section content
services.AddRpcConfiguration(jsonElement);              // System.Text.Json JsonElement
services.AddRpcConfiguration(jsonNode);                 // System.Text.Json.Nodes JsonNode
```

The last `AddRpcConfiguration*` call wins. Invalid JSON throws `FormatException`; a missing endpoint throws and lists the endpoints that exist. `provider.GetRpcConfiguration()` returns the source (pass it to `RpcContracts.Register`).

Without DI: `RpcOptions options = RpcConfiguration.Load(configuration, "Main")` (also `Load(json, "Main")`, `JsonElement`, `JsonNode`, `RpcConfigurationSource`), and `RpcContracts.Register(RpcConfigurationSource.FromJson(json))`.

### 8.6 In code

**Everything configuration does can be done in code**, with no configuration at all: each JSON key is the property of the same name on `RpcOptions`, `RpcOptions.Connection` (`RpcConnectionOptions`) or `RpcOptions.Mesh` (`RpcMeshOptions`, section 18.3). The only keys that live outside an endpoint map to calls: `Contracts` is `RpcContracts.Register(new RpcContractAssembly("Trading.Shared", 100), ...)` and `Forward` is `externalServer.ForwardTarget = internalServer`. Pass the options to `new RpcServer(options, serviceProvider, null, handlers)` + `new RpcServerHost(server)`, `new RpcClient(options, null, loggerFactory, handlers)`, `RpcMeshAgent.StartAsync(options, ...)`, or the DI overloads that take an `RpcOptions` (`AddRpcServerHost(options, ...)`, `AddRpcServer(options, ...)`).

```csharp
RpcContracts.Register(new RpcContractAssembly("Trading.Shared"));      // "Contracts"
var full = new RpcOptions
{
    Name = "Gateway", Listen = new RpcAddress(443), UseTls = true, CertificatePath = "gateway.pfx", CertificatePassword = secret,
    Dial = [new RpcAddress("10.0.0.5", 9000)], Loopback = true, UnixSocket = true, BlobPort = 443, BlobOrigins = ["https://app.example.com"],
    PreSharedKey = psk, NodeId = 0, Listener = RpcListener.Kestrel,
    Connection = new RpcConnectionOptions
    {
        UseCompression = true, UseEncryption = true, CompressionProvider = "zstd", EncryptionProvider = "auto",
        CompressionLevel = RpcCompressionLevel.Low, MaxMessageSize = 64 * 1024 * 1024, InterleavingThreshold = 64 * 1024,
        ConnectTimeout = TimeSpan.FromSeconds(5), ReconnectInterval = TimeSpan.FromSeconds(5),
        PingInterval = TimeSpan.FromSeconds(5), RequestTimeout = TimeSpan.FromSeconds(30),
    },
    Mesh = new RpcMeshOptions
    {
        CallSign = "gateway", Roles = ["gateway"],
        Networks = new() { ["trading"] = gatewayCertificate },
        Keys = new() { ["trading"] = tradingPublicKey },
        Seeds = [new RpcAddress("hub.local", 9000)], ClientNetworks = ["trading"],
        Metadata = new() { ["region"] = "eu" }, Description = "web gateway",
        Advertise = [new RpcAddress("gateway.example.com", 443)], MaxHops = 16, DirectLinks = true,
    },
};
```

```csharp
var options = new RpcOptions
{
    Name = "Main",
    Listen = new RpcAddress(8080),                        // all interfaces; new RpcAddress("localhost", 8080) for one host
    Dial = [new RpcAddress("10.0.0.5", 9000)],
    UseTls = false,
    BlobPort = 8080,
    Connection = new RpcConnectionOptions
    {
        UseCompression = true,
        UseEncryption = true,
        MaxMessageSize = 256 * 1024 * 1024,
        RequestTimeout = TimeSpan.FromSeconds(60),
    },
};
```

---

## 9. Contract registration (servers)

Servers (hosts) list their contract assemblies and register them once at startup, before any connection opens. **Clients register nothing**: the server sends its layout in the handshake.

```json
"Rpc": {
  "Contracts": [
    "My.Contracts, 100",
    "Billing.Contracts",
    "Reporting.Contracts, 200"
  ]
}
```

```csharp
RpcContracts.Register(provider.GetRpcConfiguration(), loggerFactory);        // from the configuration source
RpcContracts.Register(configuration, loggerFactory: loggerFactory);           // from an IConfiguration ("Rpc:Contracts")
RpcContracts.Register(new RpcContractAssembly("My.Contracts", 100), new RpcContractAssembly("Billing.Contracts"));
```

- Each entry is `"AssemblyName, Size"` or `"AssemblyName"` (size 100). It reserves that many type ids. Leave room to grow: raising a size moves every assembly after it.
- WebSocketLite itself always takes ids 0-49 and is never listed (listing it throws). Listed assemblies follow from 50 in list order.
- An assembly this process doesn't have still reserves its range, so one shared list can serve every app.
- Ids inside an assembly come from the generated method codes (`XxxProxy.Methods`: request 2 * code, response 2 * code + 1). A hand-written `IRpcRequest` / `IRpcResponse` class gets the next ids after the generated ones, in full-name order.
- Two sides compare a hash per shared assembly and refuse a link built against different versions ("Contract mismatch for X"). Two servers linked to each other must use the same list.

---

## 10. Security: TLS, encryption, pre-shared key

**TLS** (recommended for anything public): Kestrel with `UseTls` or `CertificatePath` (section 5.1), or your ASP.NET app's HTTPS with `transportEncrypted: true`. Clients set `"UseTls": true`. Over TLS, WebSocketLite's own link encryption is skipped automatically; methods marked `RequireEncryption` are still encrypted end to end.

**WebSocketLite encryption** (`"UseEncryption": true` on the server):
- One Curve25519 key exchange per connection, in the handshake.
- Link key = HKDF-SHA256(shared secret, salt: PreSharedKey or empty, info: "WebSocketLite/18" + both public keys).
- The acceptor sends a key confirmation (HMAC, 16 bytes) that the dialer checks.
- Ciphers: XChaCha20-Poly1305 or AES-256-GCM. `auto` (the default) negotiates AES-GCM per link when both sides have AES hardware, else XChaCha20. Browsers (Blazor) always use XChaCha20, in managed code from `WebSocketLite.XChaCha20` (which `WebSocketLite.Blazor` brings), and that is slow for large data there: use TLS for Blazor. Everywhere else XChaCha20 is built on the OS's ChaCha20-Poly1305 and needs no package.
- Keys are exchanged on every link even with `UseEncryption` off, so `RequireEncryption` methods always work.

**Pre-shared key:** without one, encryption without TLS stops eavesdropping but not an active man in the middle, and the server logs a warning. Set the same `PreSharedKey` on server and clients (per endpoint or in `Defaults`):

```json
"PreSharedKey": "<base64 of 32+ random bytes: Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))>"
```

A malformed or short key throws at startup. A mismatched key fails the key confirmation ("PreSharedKey differs between peers, or the link was tampered with"). The key never goes on the wire. It authenticates both ends; it is not access control (use auth tokens).

**Per-method control:** `RequireEncryption` (never sent in plaintext; a request that arrives unencrypted is refused, and forwarding keeps such frames encrypted on every hop) and `SkipEncryption` (section 12).

---

## 11. Compression

`"UseCompression": true` on the server compresses every message of 1 KB and more (smaller ones and incompressible ones go as they are), unless flags say otherwise.

| Provider | Name | Notes |
|---|---|---|
| Zstandard | `zstd` (default when `WebSocketLite.Zstd` is referenced) | Package `WebSocketLite.Zstd`. Managed (runs in Blazor). Levels: Low = 1, Medium = 3, High = 9 |
| Brotli | `brotli` (default without `WebSocketLite.Zstd`) | Built in, native; **not available in Blazor WebAssembly**. Low = 1, Medium = 4, High = 5 |
| LZ4 | type name of `Lz4RpcCompression` | Needs the `K4os.Compression.LZ4` package |
| Custom | `"Namespace.Type, Assembly"` | Implements `IRpcCompression`; a constructor taking `RpcCompressionLevel` gets the level |

The host resolves the name before sending it, so every client gets the same concrete provider (a server without WebSocketLite.Zstd sends `brotli`). A client that lacks it refuses the link and says what to reference. Blazor clients with compression: reference `WebSocketLite.Zstd` on both sides (browsers have no Brotli). Your own provider: `RpcProviders.RegisterCompression("name", level => new MyCompression(level))` on both sides, or a type name.

Blob payloads are never compressed (section 13).

---

## 12. Method and service flags

Flags resolve per dimension: **method > service > server settings**. Compression (on/off and level) and encryption are decided separately, so `[RpcMethod(RpcMethodFlags.CompressionHigh)]` keeps a service-level `RequireEncryption`. An answer uses the same settings as its request.

```csharp
[RpcService(RpcMethodFlags.CompressionLow | RpcMethodFlags.RequireEncryption)]   // every method: light compression, encrypted
public interface IVault
{
    [RpcMethod(RpcMethodFlags.SkipCompression)]          // still encrypted
    byte[] GetSealed(Guid id);

    [RpcMethod(RpcMethodFlags.CompressionHigh)]           // heavy compression, still encrypted
    string GetReport(DateTime day);

    [RpcMethod(RpcMethodFlags.Blob | RpcMethodFlags.SkipEncryption)]   // large raw payload, see section 13
    int Store(string name, byte[] data);
}
```

| Flag | Effect |
|---|---|
| `RequireCompression` | Compress even if the server's default is off |
| `SkipCompression` | Never compress |
| `CompressionLow` / `CompressionMedium` / `CompressionHigh` | Compress at that level (implies compression on). One per method or service |
| `RequireEncryption` | Always encrypted (WebSocketLite encryption, even over TLS); refused if it arrives unencrypted |
| `SkipEncryption` | Never encrypted by WebSocketLite (TLS still applies) |
| `Blob` | Send the method's binary payload as a Blob (section 13). **Opt-in only, never automatic** |

**Authorization per method** is not a flag: the library carries a token per channel and leaves the decision to you, so each handler checks what it needs. Combine the flags above (how a method travels) with a check at the top of the handler (who may call it), cached per channel as in section 7:

```csharp
[RpcService(RpcMethodFlags.CompressionLow)]
public interface IAccounts
{
    decimal GetBalance(string account);                   // any signed-in user

    [RpcMethod(RpcMethodFlags.RequireEncryption | RpcMethodFlags.SkipCompression)]
    void Transfer(string from, string to, decimal amount);    // managers only, always encrypted, never compressed

    [RpcMethod(RpcMethodFlags.CompressionHigh)]
    string ExportLedger(DateTime day);                    // admins only, large text, heavy compression
}

public sealed class AccountsService : AccountsBase
{
    private const int Member = 1, Manager = 2, Admin = 3;     // levels: a higher one includes the lower ones

    public AccountsService(IRpcEndpoint endpoint) : base(endpoint) { }

    protected override decimal GetBalance(AccountsProxy sender, GetBalanceRequest request, CancellationToken ct)
    {
        Demand(sender, Member);
        return _ledger.Balance(request.Account);
    }

    protected override void Transfer(AccountsProxy sender, TransferRequest request, CancellationToken ct)
    {
        Demand(sender, Manager);
        _ledger.Transfer(request.From, request.To, request.Amount);
    }

    protected override string ExportLedger(AccountsProxy sender, ExportLedgerRequest request, CancellationToken ct)
    {
        Demand(sender, Admin);
        return _ledger.Export(request.Day);
    }

    // The token is verified once per channel; later calls cost a reference compare and a tick read
    private static void Demand(RpcChannel channel, int required)
    {
        if (!channel.TryGetTrust(out int level))
        {
            byte[]? token = channel.AuthToken;
            level = VerifyAndGetLevel(token, out TimeSpan validFor);     // your check: 0 = refused
            channel.SetTrust(token, level, Environment.TickCount64 + (long)Math.Min(validFor.TotalMilliseconds, 3_600_000));
        }
        if (level < required)
        {
            throw new UnauthorizedAccessException("Not allowed.");      // the caller gets RpcResponseException
        }
    }
}

// Client: the token goes with every call on this channel
AccountsProxy accounts = await client.GetProxyAsync<AccountsProxy>(authToken: token);
```

Use a separate channel (another `GetProxyAsync` with its own token) when one client acts with two identities. Who may connect at all is decided earlier, by `HandshakeValidator` (section 5.4).

---

## 13. Large payloads: Blobs

A normal `byte[]` parameter is serialized inside the message: it is copied several times, compressed and encrypted as one block, and reassembled on the other side. That works, but a 100 MB call costs seconds. WebSocketLite has three faster ways. Pick by situation:

| Situation | Use |
|---|---|
| A method that takes or returns a large `byte[]` / `ReadOnlyMemory<byte>` | **`[RpcMethod(RpcMethodFlags.Blob)]`** (13.1). Add **`BlobPort`** on the server so large payloads take HTTP transparently (13.2) |
| A file to stream to or from disk without holding it in memory, or a browser upload from `<InputFile>` | **Blob tickets** (13.3): the method returns an `RpcBlobTicket`, the bytes go over HTTP as a stream |
| Blazor WebAssembly client | All of the above plus the **WebSocketLite.Blazor** package (section 14) |

### 13.1 The `Blob` flag

```csharp
[RpcService]
public interface IFiles
{
    [RpcMethod(RpcMethodFlags.Blob)]
    long Upload(string name, byte[] data);                      // upload

    [RpcMethod(RpcMethodFlags.Blob)]
    Task<ReadOnlyMemory<byte>> DownloadAsync(string name);      // download

    [RpcMethod(RpcMethodFlags.Blob)]
    byte[] Transform(byte[] data);                              // both ways

    [RpcMethod(RpcMethodFlags.Blob)]
    void Push(int seq, ReadOnlyMemory<byte> data);              // one-way works too
}
```

Calls look exactly like any other (`await files.UploadAsync("a.bin", bytes)`); handlers read `request.Data` and return the array.

What changes:
- The payload is the **first `byte[]` or `ReadOnlyMemory<byte>` parameter**, and/or a **`byte[]` or `ReadOnlyMemory<byte>` result** (`Task<...>` unwrapped). Other parameters are serialized as usual. Put the flag on a method, or on the `[RpcService]` to apply it to every method that has such a payload.
- The payload skips the serializer and compression. It streams from your array (or slice) in chunks of 64 to 512 KB, interleaved with other traffic, and is received straight into one array allocated at its exact size. That's one copy per side. Small calls on other channels keep flowing during a large transfer, and the order of the channel's own calls is kept.
- **Encryption** still follows the method's flags and the link's settings, applied chunk by chunk while streaming. Add `SkipEncryption` for raw speed on a link without TLS (over TLS it is skipped anyway).
- `MaxMessageSize` still applies to the whole message: **raise it** for large payloads.
- A `null` array arrives as an empty one. The sender must not modify the array until the call completes (one-way: until sent). On a loopback link the array is passed by reference (no copy at all).
- Both sides must have the contract with the flag (it changes the generated types), which they do because they share the contract project.

### 13.2 Transparent HTTP side channel (`BlobPort`)

Turn it on with one server setting:

```json
"Main": { "Listen": { "Port": 8443 }, "UseTls": true, "BlobPort": 8443 }
```

`BlobPort` can be the listen port itself (one port, one certificate) or another port, which `RpcServerHost` also listens on with the same TLS setting. Under ASP.NET, add `app.UseRpcBlobs(server)` and listen on that port yourself.

From then on, **Blob payloads of 1 MB and more leave the WebSocket and travel over plain HTTP(S)**, with no code change:
- **Upload** (client to server): the client POSTs the payload, then sends the small message on the link once the server has it.
- **Download** (server to client, answers and pushes): the server stages the payload, sends a reference on the link, and the client GETs it. Only that channel waits for it; other channels keep going.
- **Fallbacks are automatic:** the client checks once per link that it reaches the endpoint, and any failure (unreachable endpoint, failed POST or GET, too many waiting) sends the payload on the link instead.
- **When it applies:** links over TLS, or without WebSocketLite encryption. A link that encrypts at the WebSocketLite level without TLS keeps payloads on the link, so they stay encrypted. So do `RequireEncryption` methods. Loopback links stay in memory, and Unix socket links stay on the socket.
- **Forwarding** works: each hop picks its own best way.
- **Turn it off** with `"HttpBlobs": false` on either side.
- **Security:** each link gets a random token in the handshake (only on TLS or unencrypted links). Payload ids are random and single-use, and the server accepts uploads only for links that are up, at most `MaxMessageSize` each.
- **Browsers:** allow the app's origin with `BlobOrigins` (default: any origin; requests carry no credentials). For Blazor, add WebSocketLite.Blazor (section 14), or a browser client keeps payloads on the link (HttpClient in a browser is slower than the WebSocket).

`client.HasHttpChannel` tells whether a link uses it.

### 13.3 Blob tickets: streaming files over HTTP

For files you don't want in memory, and for browser uploads straight from a file input, a service hands out a one-time **ticket** and the bytes go over HTTP as a stream.

**Contract:**

```csharp
[RpcService]
public interface IStorage
{
    RpcBlobTicket BeginUpload(string fileName, long length);   // both serializer packages handle WebSocketLite.Blobs.RpcBlobTicket
    RpcBlobTicket BeginDownload(string fileName);
}
```

**Server:**

```csharp
public sealed class Storage : StorageBase
{
    private readonly RpcServer _server;

    public Storage(RpcServer server) : base(server) { _server = server; }

    protected override RpcBlobTicket BeginUpload(StorageProxy sender, BeginUploadRequest request, CancellationToken ct)
    {
        string path = SafePath(request.FileName);
        return _server.Blobs.CreateUpload(sender.Peer, async (content, length, token) =>
        {
            await using FileStream file = File.Create(path);
            await content.CopyToAsync(file, token);           // streamed: nothing buffered
        }, maxLength: request.Length);                        // optional lifetime: TimeSpan (default 5 minutes)
    }

    protected override RpcBlobTicket BeginDownload(StorageProxy sender, BeginDownloadRequest request, CancellationToken ct)
    {
        string path = SafePath(request.FileName);
        long length = new FileInfo(path).Length;
        return _server.Blobs.CreateDownload(sender.Peer, async (output, token) =>
        {
            await using FileStream file = File.OpenRead(path);
            await file.CopyToAsync(output, token);
        }, length, contentType: "application/octet-stream");  // length -1 when unknown
    }
}
```

**.NET client:**

```csharp
RpcBlobTicket up = await storage.BeginUploadAsync("video.mp4", stream.Length);
await client.UploadAsync(up, stream);                    // Stream (from its position) or ReadOnlyMemory<byte>
RpcBlobTicket down = await storage.BeginDownloadAsync("video.mp4");
await client.DownloadAsync(down, destinationStream);
Uri url = client.GetBlobUri(up);                         // the full URL, e.g. for another HTTP client
```

**Browser:** `BrowserFiles.UploadFileAsync(client, ticket, inputFile.Element)` from WebSocketLite.Blazor sends the file straight from `<InputFile>` (section 14).

Behaviour:
- Served at `/ws/blob/<ticket id>` (POST or PUT for uploads, GET for downloads) on the server's port, or on `BlobPort` when set (the ticket carries the port). `RpcServerHost` serves it on Kestrel and HttpListener; ASP.NET apps add `app.UseRpcBlobs(server)`. It answers CORS preflights (`BlobOrigins`).
- A ticket is random (128 bits), **used once**, expires (5 minutes by default), and is refused once its connection is down. The HTTP request needs no cookie or auth header; the ticket is the credential, like a pre-signed URL. Decide in the RPC method who may get a ticket.
- Upload responses: 204 when the handler finished, 413 when the body is over `maxLength`, 404 for an unknown, used or expired ticket, 500 when the handler threw. `UploadAsync`/`DownloadAsync` throw `RpcBlobException` (with `StatusCode`) on a refusal.
- `server.Blobs.Revoke(ticket)` withdraws an unused ticket; `server.Blobs.Pending` counts them.

### 13.4 Measured (100 MB, localhost)

| Client | Path | Time |
|---|---|---|
| .NET, plain WebSocket | serialized `byte[]` | ~215 ms median |
| .NET, XChaCha20 link | serialized / Blob | 577 ms / 260 ms |
| .NET, Unix socket | serialized / Blob | 124-186 ms / 35 ms |
| Browser (Blazor) over wss | serialized `byte[]` | 2.9 s |
| Browser over wss | Blob on the WebSocket (no `BlobPort`) | 2.2 s |
| Browser over wss | Blob with `BlobPort` + WebSocketLite.Blazor | **0.41-0.45 s up, 0.40-0.55 s down** |
| Browser | file from `<InputFile>` with a ticket | 0.37-0.45 s (https), 0.18 s (http) |
| Browser, ws without TLS, WebSocketLite encryption on | any RPC path | over 100 s (managed XChaCha20 in WebAssembly): **use TLS for Blazor** |

The .NET rows from the 18.0.0 run, per transport, are in [24.7](#247-large-payloads).

---

## 14. Blazor WebAssembly

A Blazor WebAssembly app is an ordinary WebSocketLite client.

```csharp
// Program.cs
builder.Services.AddRpcClient("Server");       // reads wwwroot/appsettings.json "Rpc:Endpoints:Server"
builder.Services.AddWebSocketLiteBlazor();     // WebSocketLite.Blazor: fast Blob path + BrowserFiles; call before connecting
```

```json
// wwwroot/appsettings.json
{
  "Rpc": {
    "Endpoints": {
      "Server": { "Name": "Blazor Client", "Dial": [ { "Host": "api.example.com", "Port": 443 } ], "UseTls": true }
    }
  }
}
```

```csharp
// A component: AddRpcClient registers the client as a keyed singleton under the endpoint name.
[Inject(Key = "Server")] public RpcClient Client { get; set; } = null!;
...
await Client.ConnectAsync(ConnectionMode.Monitor);   // Monitor: never throws, keeps retrying, raises Connected
var proxy = await Client.GetProxyAsync<FilesProxy>();
```

In other code, resolve it with `serviceProvider.GetRpcClient("Server")` (or `GetRequiredKeyedService<RpcClient>("Server")`).

Recommendations for browsers:
- **Use TLS** (`wss://`, `UseTls`) and leave WebSocketLite encryption to TLS. The browser has no AES-GCM, so WebSocketLite encryption runs XChaCha20 in managed WebAssembly code, which is very slow for large data. An https page can't open `ws://` anyway (mixed content), except to `localhost`.
- Brotli is not available in the browser; use the default Zstd if you compress.
- **Large data:** mark methods with `Blob` and set `BlobPort` on the server. With `AddWebSocketLiteBlazor()`, payloads in .NET memory are handed to JavaScript as a memory view and sent as a Blob with XHR (~230-320 MB/s). Plain `HttpClient` or a fetch with a byte-array body manages only ~30 MB/s in browsers. Without the package, a browser client keeps Blob payloads on the WebSocket (~45 MB/s).
- **Files from the user:** don't read them into .NET at all. Get a ticket and send the browser's own `File`:

```razor
<InputFile @ref="_input" />
<button @onclick="UploadAsync">Upload</button>

@code {
    [Inject] public BrowserFiles Files { get; set; } = null!;
    private InputFile? _input;

    private async Task UploadAsync()
    {
        BrowserFileInfo? file = await Files.GetFileAsync(_input!.Element!.Value);
        if (file is null) { return; }
        RpcBlobTicket ticket = await _storage.BeginUploadAsync(file.Name, file.Size);
        await Files.UploadFileAsync(Client, ticket, _input.Element!.Value,
            progress: new Progress<(long Sent, long Total)>(p => _status = $"{p.Sent} / {p.Total}"));
    }
}
```

- **CORS:** the app is usually on another origin than the API. Blob transfers answer preflights; restrict them with `BlobOrigins` on the server. The WebSocket itself needs no CORS.

---

## 15. Loopback (same process)

When an endpoint dials a local host name (`localhost`, `127.0.0.1`, the machine name) and a port that an `RpcServerHost` (or a listening `RpcClient`) **in the same process** serves, the link is made in memory: requests and responses are handed over by reference, with no serialization, socket, compression or encryption. Ordering and handler concurrency are exactly those of a socket link. Proxies, events, forwarding and reconnects all work the same.

- On by default (`"Loopback": true`); both ends must allow it. A PreSharedKey must still match. `client.IsLoopback` tells.
- Under ASP.NET, call `server.EnableLoopback(port)`.
- **Objects are shared:** once sent, a request (and a returned response) must not be modified by either side.
- Per channel, `GetProxyAsync<T>(loopback: LoopbackDetection.Disabled)` (or `GetSharedProxyAsync<T>(LoopbackDetection.Disabled)`) forces real serialization on that channel, so each side gets its own copies, while the rest of the link stays in memory.

---

## 16. Unix domain sockets (same machine)

When a client dials a server on the **same machine but another process**, the link moves to a Unix domain socket: no TCP, HTTP upgrade or WebSocket masking, and about 2x the throughput of a WebSocket. Everything above the socket is unchanged.

- On by default (`"UnixSocket": true`); both ends must allow it. `client.IsUnixSocket` tells.
- The listener binds `UnixSocketPath` (default `wsl-<port>-<pid>.sock` in `XDG_RUNTIME_DIR` or the temp folder). The dialer learns the path in the handshake, redials there, and remembers it for reconnects (except over TLS). Any failure falls back to the WebSocket. The client stays `Connecting` through the move, and calls made meanwhile go out on the socket link (section 6.1).
- "Same machine" is decided by a hashed machine id (`MachineId` overrides it, e.g. for containers that share a socket folder).
- Compression and link encryption are turned off on a socket link (the key exchange and PreSharedKey check still run; `RequireEncryption` methods stay encrypted).
- Needs Linux, macOS or Windows 10 1803 and later; never in a browser. Under ASP.NET call `server.EnableUnixSocket(port)` / `DisableUnixSocketAsync()`.

---

## 17. Forwarding (proxy nodes)

A proxy node gives clients channels to workers behind it, relaying their frames without deserializing them.

```json
"Endpoints": {
  "External": { "Listen": { "Port": 443 }, "UseTls": true, "Forward": "Internal" },
  "Internal": { "Listen": { "Port": 9000 } }
}
```

Workers are clients of `Internal` (each with its own `Name`, hosting services). Clients of `External`:

```csharp
string[] routes = await client.GetRoutesAsync<WorkerProxy>();     // names of connected workers hosting the service
WorkerProxy worker = await client.GetProxyAsync<WorkerProxy>(routes[0]);
int result = await worker.ComputeAsync(42);                        // runs on that worker
string[] all = await client.GetRoutesAsync();                      // every route
```

- In code: `externalServer.ForwardTarget = internalServer`. Custom routing: `ForwardTo` (`Func<RpcPeer, RpcRouteRequest, RpcPeer?>`) and `RoutesProvider` (`Func<RpcPeer, string?, string[]>`).
- Each hop keeps its own TLS, encryption and compression. The relay copies a frame as it is when both links agree, and converts it otherwise. `RequireEncryption` frames stay encrypted on every hop.
- Blob payloads cross the relay in whatever form each hop uses (chunks, HTTP side channel, loopback).
- If the worker drops, calls in flight fail with `RpcTargetLostException`, `channel.TargetLost` fires, the channel retries the route every reconnect interval, and `TargetRestored` fires when it's back. The proxy object stays valid. If the client's own link drops, the route is rebound after reconnecting.
- A route is refused when the two links give the service's contract assembly different id ranges.

---

## 18. Mesh: networks, roles and call signs

The mesh layer lets every endpoint (server or client) find other agents by **network** and **role**, see their call signs, names and details, and open a proxy to any of them by **call sign** over the fastest path, even when there is no direct link. You only configure the usual `Dial`/`Listen` links; the directory spreads over them.

### 18.1 Concepts

- **Agent:** an endpoint with a mesh identity: a unique **call sign**, its endpoint `Name`, **roles** (`"pricer"`, `"worker"`...), the **networks** it belongs to, free-form `Metadata` (key/value) and `Description` (any text), plus what the library adds: hashed machine id, process id, the addresses it can be dialed at (`Advertise`) and its WebSocketLite version.
- **Network:** a named group with an Ed25519 key pair. The **network owner** keeps the private key and signs one **membership certificate** per agent (network, call sign, allowed roles, expiry). Every agent has the network's **public key** in its configuration and checks every certificate against it. An agent can't claim a network, another agent's call sign, or a role its certificate doesn't allow: such claims are dropped. A network can also be **open** (no certificates, anyone configured with it may join).
- **Visibility:** an agent sees only members of networks it belongs to, and sees each of them only with the networks they share (never their other memberships). Records cross a link only with the memberships of networks both ends carry, so a network's membership never reaches a node outside it.
- **Links:** only the existing `Dial`/`Listen` links are configured (e.g. every agent dials one or two hubs). When a link comes up, its two ends exchange salted tags of their networks (a node outside a network can't tell which network a tag means), then the records of the agents the shared networks may see. After that **only changes travel**, hop by hop: an agent that joins or updates itself is announced; when a link drops, each end withdraws the agents it reached only through it. There is no periodic broadcast, no timer and no thread: liveness is the links' own (their heartbeat). Each node keeps, per agent, the best route (next hop and hop count), with split horizon, poison reverse and a hop limit (`MaxHops`, 16) so a lost route never loops for long. Sized for tens of agents (every node keeps the full directory of its networks).

Example: A links to B; B links to C and D. A, B and D are in `trading`, B and C in `ops`. A sees B (1 hop) and D (2 hops, through B) but not C; C sees only B; B sees everyone; A sees B only as a member of `trading`.

### 18.2 Keys and certificates

Use the `wsl-tools` command line (project `WebSocketLite.Tools`, `dotnet run --project WebSocketLite.Tools -- <command>`) or the `RpcNetworkKeys` class.

```bash
wsl-tools network-key
#   PublicKey:  BYyw1TfPyICdmI47Y6mXvpIQCBtgztmDYEAgDmEXYlA=     -> every agent (Mesh:Keys)
#   PrivateKey: H0WFf8pNTWlQJ3Yzkq/ryGFhrf4mFwJ2xJsKFg+pcbc=     -> network owner only, keep it secret
wsl-tools issue --key <private key> --network trading --callsign pricer-1 --roles pricer,quoter --days 365
#   AQd0cmFkaW5n...                                                -> that agent's Mesh:Networks:trading
wsl-tools inspect <certificate> --public-key <public key>         # shows network, call sign, roles, expiry, and checks it
wsl-tools public-key --key <private key>
```

`--roles` lists the roles the agent may claim in that network; leave it out (or `*`) for any role. `--expires 2027-12-31` instead of `--days`. In code:

```csharp
RpcNetworkKeyPair pair = RpcNetworkKeys.CreateKeyPair();                  // pair.PublicKey, pair.PrivateKey (base64, 32 bytes)
string cert = RpcNetworkKeys.IssueCertificate(pair.PrivateKey, "trading", "pricer-1", ["pricer"], DateTimeOffset.UtcNow.AddYears(1));
string? error = RpcNetworkKeys.Verify(pair.PublicKey, cert, out RpcMembershipCertificate? decoded);   // null when valid
RpcMembershipCertificate info = RpcNetworkKeys.ReadCertificate(cert);     // Network, CallSign, Roles (null = any), Expires
```

Certificates are checked at startup (an agent whose own certificate is invalid, expired, for another call sign or another network, or whose network has no key, fails to start with `InvalidOperationException`), on every record received, and again when you query (an expired membership disappears from results without any timer). To revoke an agent, rotate the network key or issue short-lived certificates.

### 18.3 Configuration

Per endpoint, a `Mesh` section; the keys usually go once under `Defaults`:

```json
"Rpc": {
  "Defaults": {
    "Mesh": { "Keys": { "trading": "BYyw1TfP...YlA=", "ops": "Qm9w...", "lab": "open" } }
  },
  "Endpoints": {
    "Hub":   { "Listen": { "Port": 9000 },
               "Mesh": { "CallSign": "hub", "Networks": { "trading": "<cert>", "ops": "<cert>" } } },
    "Agent": { "Listen": { "Port": 9001 }, "Dial": [ { "Host": "hub.local", "Port": 9000 } ],
               "Mesh": {
                 "CallSign": "pricer-1",
                 "Roles": [ "pricer", "quoter" ],
                 "Networks": { "trading": "<cert>", "lab": "open" },
                 "Metadata": { "region": "eu", "gpu": "none" },
                 "Description": "Prices EU equities with the v2 models"
               } }
  }
}
```

| `Mesh` key | Default | Meaning |
|---|---|---|
| `CallSign` | none (mesh off) | Unique name of the agent, 1 to 255 UTF-8 bytes, without `/`. Required to turn the mesh on |
| `Roles` | none | Roles the agent claims. In each network only those its certificate allows are visible |
| `Networks` | none | Network name -> this agent's membership certificate (base64). For an open network write `"open"` (any non-empty value) in place of the certificate |
| `Keys` | none | Network name -> the network's public key (base64), or `"open"`. Needed for every network in `Networks` and `Transit` |
| `Transit` | none | Networks this node relays **without being a member** (see 18.6). Each needs a key |
| `Metadata` | none | Key/value pairs other members see |
| `Description` | none | Free-form text other members see (prose, JSON, a URL...) |
| `Advertise` | servers: the listen address (machine name when listening on all interfaces); clients: none | Addresses other agents may dial directly, `[ { "Host": "...", "Port": N } ]`, with this endpoint's `UseTls`. `[]` = never dialed directly |
| `Seeds` | none | Addresses of agents to link to and keep (`RpcMeshAgent`, or any mesh server): each is dialed, kept and redialed when it drops. The same list can go to every agent (under `Defaults`): an agent skips its own address, and two agents seeding each other keep one link |
| `ClientNetworks` | none | Networks whose members peers outside the mesh (Blazor and other plain clients of this agent) may list (`GetRoutesAsync`) and reach by `"@callsign"` through it (18.8). Each must be in `Networks` or `Transit` |
| `MaxHops` | `16` | Longer routes are dropped |
| `DirectLinks` | `true` | Let `GetProxyAsync` dial an agent's advertised address when it isn't a neighbour |

**Starting an agent:** `await RpcMeshAgent.StartAsync(options, serviceProvider, handlersFactory)` (or `services.AddRpcMeshAgent("Name", handlers)` + `await sp.StartRpcMeshAgentAsync("Name")`) listens when the agent has `Listen`, links to every seed, and returns; `await agent.Mesh.JoinAsync(ct)` completes when the first neighbour's directory arrived. Every agent is a host, so each registers the same contract list. Full example in 18.7.

In code, the same settings are `RpcOptions.Mesh = new RpcMeshOptions { CallSign = ..., Roles = [...], Networks = new() { ["trading"] = cert }, Keys = new() { ["trading"] = publicKey }, Metadata = ..., Description = ... }`. Any `RpcServer` or `RpcClient` whose options have a `Mesh` with a `CallSign` gets a mesh: `server.Mesh` / `client.Mesh` (`RpcMesh`, null otherwise). Every link of that endpoint takes part: accepted connections, dialed links, a client's link to its server, and direct links the mesh dials itself.

### 18.4 Discovering agents

```csharp
RpcMesh mesh = server.Mesh!;                       // or client.Mesh!

RpcAgent[] all      = mesh.Agents;                                   // everyone visible (itself excluded), sorted by call sign
RpcAgent[] traders  = mesh.Find("trading");                          // members of one network
RpcAgent[] workers  = mesh.Find(role: "worker");                     // a role in any of my networks
RpcAgent[] some     = mesh.Find(["trading", "lab"], ["pricer", "worker"]);   // OR within each list, AND across them
RpcAgent? one       = mesh.Get("pricer-1");                          // by call sign, null when not visible
RpcMeshNetwork[] networks = mesh.GetNetworks();                      // each of my networks with its visible members
RpcAgent[] ready    = await mesh.WaitForAsync("trading", "pricer", count: 2, ct);  // waits until 2 pricers are visible
RpcAgent arrived    = await mesh.WaitForAgentAsync("pricer-1", ct);  // waits until it is visible
string[] children   = mesh.Children;                                // this agent's connected child agents (18.9)
await mesh.JoinAsync(ct);                                           // the first neighbour's directory arrived
bool joined         = mesh.IsJoined;                                // a link to a neighbour sharing a network is up
RpcAgent me         = mesh.Self;                                     // how others see this endpoint
string[] mine       = mesh.Networks;                                 // networks this endpoint belongs to

RpcAgentPing ping   = await mesh.PingAsync("pricer-1");              // round trip over the best route (Latency null: no answer)
RpcAgentPing[] pings = await mesh.PingAllAsync();                    // every visible agent at once
```

A role matches in a network only when the agent's certificate there allows it. `RpcAgent` holds `CallSign`, `Name`, `Roles`, `Networks` (the ones you share), `Metadata`, `Description`, `MachineId`, `ProcessId`, `Endpoints`, `LibraryVersion`, `Version`, `Hops` (1 for a neighbour), `Path`: `Loopback`, `UnixSocket`, `WebSocket` (a direct link of that kind) or `Hop` (relayed), and `Via`: the first hop of a relayed route (the neighbour's call sign; null for a direct link). Each node knows only its next hop, so the route is `Via`, then that neighbour's own best route, `Hops` links in all. Results are snapshots; query again for fresh values. `RpcAgentPing` holds `CallSign`, `Latency` (`TimeSpan?`), `Hops`, `Path`; the ping is passed hop by hop and answered by the agent itself, and fails after the links' `RequestTimeout`.

Events (raised on a link's dispatch loop: keep handlers short):

```csharp
mesh.AgentJoined  += agent => ...;        // became visible and reachable
mesh.AgentUpdated += agent => ...;        // its record (roles, metadata, description, networks) or its route (hops, path) changed
mesh.AgentLeft    += callSign => ...;     // no longer reachable (it left, or every route to it did)
```

Change your own record at runtime (it spreads to every member): `mesh.Update(roles: [...], metadata: ..., description: "...")` (null keeps a value).

### 18.5 Calling an agent by call sign

```csharp
PricerProxy pricer = await mesh.GetProxyAsync<PricerProxy>("pricer-1");
decimal price = await pricer.QuoteAsync("EURUSD");
```

`GetProxyAsync` picks the fastest path, in this order:

1. **A direct link that is up** to that agent (whatever its transport: in memory, Unix socket or WebSocket).
2. **A new direct link** to an address the agent advertises (`DirectLinks`, on by default). The dial is an ordinary `RpcClient` link, so it is made **in memory** when the agent is in the same process, over a **Unix socket** when it is on the same machine, and over a WebSocket otherwise. It joins the mesh like any link, so the agent's `Path` becomes `Loopback`/`UnixSocket`/`WebSocket` with 1 hop and later calls reuse it. A failed dial is not retried for 30 seconds.
3. **The route**: a channel opened through the next hop with the route `@<callsign>`; each node on the way forwards it to its own next hop, relaying frames without deserializing them (as in section 17, each hop with its own TLS, encryption and compression). A node relays only for a link that shares one of the target's networks.

`mesh.ConnectAsync(callSign)` returns the direct peer (steps 1-2) or null when only the route works. Errors: `RpcMeshException` when the agent isn't known or has no route. A relayed channel keeps its route: if the route breaks, calls fail with `RpcTargetLostException`, `TargetLost` fires, the channel retries every reconnect interval and `TargetRestored` fires once a route is back (the same agent may have restarted). An open proxy does not move to a faster path by itself; get a new proxy to use one. Direct links the mesh dialed are closed when their agent becomes unreachable and when the endpoint stops (`RpcServerHost.StopAsync`, `client.DisconnectAsync()`); on a server they count among `server.Peers`, on a client among `client.Peers`, with the usual peer events.

Agents that are plain clients (no `Listen`) advertise nothing, so they are reached through their server; a listening client accepts one link at a time, so don't advertise its address unless it has no other link.

### 18.6 Relays and transit

A node carries (stores and relays) only the networks it belongs to. If a hub that is not a member must connect two members of a network, list that network in the hub's `Transit` with the network's public key: the hub then relays the network's records and channels, but doesn't list its members (`Find` returns nothing for it) and isn't listed in it. Without `Transit`, members connected only through a non-member never see each other: that is deliberate, so a network's membership never leaks to a node outside it.

### 18.7 Worked example: from keys to a call

Three agents in one network, `trading`: a hub, a pricer and a trading desk. Every agent gets the **same seed list** (the hub and the pricer); each links to every seed but itself and keeps those links. The desk finds the pricers, sees the route to each, and calls one by call sign.

```
desk ──seed──▶ hub ◀──seed──▶ pricer-1
  └──────────────seed──────────────┘           (one link per pair; pricer-1 also advertises its own address)
```

**Step 1: keys and certificates** (the network owner, once):

```bash
wsl-tools network-key
#   PublicKey:  <TRADING_PUBLIC>
#   PrivateKey: <TRADING_PRIVATE>        keep it with the owner
wsl-tools issue --key <TRADING_PRIVATE> --network trading --callsign hub      --days 365
wsl-tools issue --key <TRADING_PRIVATE> --network trading --callsign pricer-1 --roles pricer --days 365
wsl-tools issue --key <TRADING_PRIVATE> --network trading --callsign desk     --roles trader --days 365
#   -> <HUB_CERT>, <PRICER_CERT>, <DESK_CERT>
```

**Step 2: configuration.** Each process has its own appsettings.json; here they share one file to keep it short. The public key and the seed list sit once under `Defaults`; each agent has its call sign, roles and certificate, and a `Listen` port if others may link to it.

```json
{
  "Rpc": {
    "Contracts": [ "Trading.Shared" ],
    "Defaults": {
      "Mesh": {
        "Keys":  { "trading": "<TRADING_PUBLIC>" },
        "Seeds": [ { "Host": "hub.local", "Port": 9000 }, { "Host": "pricer.local", "Port": 9101 } ]
      }
    },
    "Endpoints": {
      "Hub": {
        "Listen": { "Port": 9000 },
        "Mesh": { "CallSign": "hub", "Networks": { "trading": "<HUB_CERT>" } }
      },
      "Pricer": {
        "Listen": { "Port": 9101 },
        "Mesh": {
          "CallSign": "pricer-1",
          "Roles": [ "pricer" ],
          "Networks": { "trading": "<PRICER_CERT>" },
          "Metadata": { "region": "eu" },
          "Description": "EU equities, v2 models"
        }
      },
      "Desk": {
        "Mesh": {
          "CallSign": "desk",
          "Roles": [ "trader" ],
          "Networks": { "trading": "<DESK_CERT>" }
        }
      }
    }
  }
}
```

**Step 3: start the agents and join.** One call per agent; no link is managed by hand. `RpcMeshAgent` listens when the agent has a `Listen` port, dials every seed (skipping its own address), keeps each link and redials it when it drops (by the existing heartbeat, no extra timer), so the agent stays in the mesh while any seed is reachable. `JoinAsync` completes when the first neighbour's directory has arrived.

```csharp
// Every process: the same few lines, only the endpoint name and the services differ.
var services = new ServiceCollection().AddSingleton<IConfiguration>(configuration).AddLogging();
services.AddRpcMeshAgent("Pricer", (sp, server) => [new PricerService(server)]);   // "Hub": (sp, server) => [];  "Desk": no services
IServiceProvider sp = services.BuildServiceProvider();
RpcContracts.Register(sp.GetRpcConfiguration());                   // every agent: the same contract list

await using RpcMeshAgent agent = await sp.StartRpcMeshAgentAsync("Pricer");
using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
await agent.Mesh.JoinAsync(timeout.Token);                         // in the mesh: agent.Mesh.Agents is filled
```

Without DI: `await RpcMeshAgent.StartAsync(RpcConfiguration.Load(configuration, "Pricer"), serviceProvider, (sp, server) => [...])`, or with options built in code (`RpcOptions.Mesh = new RpcMeshOptions { CallSign = ..., Seeds = [...], ... }`). `agent.Server` is the `RpcServer` behind it (services, peers, events), `agent.Host` its listener (null without `Listen`), `agent.StopAsync()` leaves the mesh.

The lower-level way still works: any `RpcServer` / `RpcServerHost` or `RpcClient` with a `Mesh` section joins through whatever links it has (`Dial`, `Listen`, a client's server link); a server also dials `Seeds`. A plain `RpcClient` keeps one link, so it uses `Dial` (alternatives tried in turn), not `Seeds`.

In the desk, wait for what you need instead of polling:

```csharp
RpcMesh mesh = agent.Mesh;
RpcAgent[] pricers = await mesh.WaitForAsync("trading", "pricer", count: 1, cancellationToken: timeout.Token);
RpcAgent pricer1   = await mesh.WaitForAgentAsync("pricer-1", timeout.Token);
```


**Step 4: query members and routes** (in the desk process, after the waits above):

```csharp
mesh.AgentJoined += a => Console.WriteLine($"joined: {a}");
mesh.AgentLeft   += callSign => Console.WriteLine($"left: {callSign}");

foreach (RpcMeshNetwork network in mesh.GetNetworks())
{
    Console.WriteLine($"{network.Name}:");
    foreach (RpcAgent member in network.Members)
    {
        Console.WriteLine($"  {member.CallSign,-10} {member.Name,-8} roles={string.Join(",", member.Roles)}" +
                          $"  hops={member.Hops} path={member.Path} via={member.Via ?? "-"}  {member.Description}");
    }
}
//   trading:
//     hub        Hub      roles=           hops=1 path=WebSocket via=-
//     pricer-1   Pricer   roles=pricer     hops=1 path=WebSocket via=-    EU equities, v2 models
//   (with only the hub as a seed, the desk would show: pricer-1 ... hops=2 path=Hop via=hub)

RpcAgent[] now = mesh.Find("trading", "pricer");                 // [pricer-1], without waiting

foreach (RpcAgentPing ping in await mesh.PingAllAsync())
{
    Console.WriteLine($"  {ping.CallSign}: {ping.Latency?.TotalMilliseconds:0.00} ms over {ping.Hops} hop(s)");
}
```

**Step 5: call by call sign.** The desk already has a link to the pricer (it is a seed), so the proxy uses it. Had the desk seeded only the hub, the mesh would dial the address the pricer advertises (`<its machine name>:9101`: in memory if it runs in the desk's process, over a Unix socket on the same machine, else a WebSocket), and if that dial failed, the call would go through the hub.

```csharp
PricerProxy pricer = await mesh.GetProxyAsync<PricerProxy>(pricers[0].CallSign);
decimal price = await pricer.QuoteAsync("EURUSD");

RpcAgent current = mesh.Get("pricer-1")!;
Console.WriteLine($"{current.CallSign}: hops={current.Hops} path={current.Path} via={current.Via ?? "-"}");   // pricer-1: hops=1 path=WebSocket via=-
```

With only the hub as a seed and `"DirectLinks": false` on the desk (or `"Advertise": []` on the pricer), the proxy goes through the hub: `Path` stays `Hop`, `Via` stays `hub`, and every call is relayed by the hub without being deserialized.

### 18.8 Web clients (Blazor) through a gateway agent

A browser can't hold a network's certificates, accept links or join the mesh. It doesn't need to: it connects to a **gateway agent** like any WebSocketLite client, and the gateway lets it reach the workers of chosen networks by call sign. The browser's channel to a worker is relayed by the gateway (and by any agents on the route) without being deserialized, so calls go to the worker and the worker's events come straight back to the browser, in order.

```
Blazor app (browser) ──wss──▶ gateway agent ──mesh──▶ hub ──▶ worker-1 (role "algo", hosts AlgoService)
```

**Gateway** (an agent with a TLS listener; `ClientNetworks` names what web clients may reach):

```json
"Gateway": {
  "Listen": { "Port": 443 }, "UseTls": true, "CertificatePath": "gateway.pfx",
  "Mesh": {
    "CallSign": "gateway",
    "Networks": { "trading": "<GATEWAY_CERT>" },
    "ClientNetworks": [ "trading" ]
  }
}
```

```csharp
services.AddRpcMeshAgent("Gateway", (sp, server) => []);
await using RpcMeshAgent gateway = await sp.StartRpcMeshAgentAsync("Gateway");
gateway.Server.HandshakeValidator = connection => /* your check, or null to accept */ null;   // who may connect
```

**Worker** (an ordinary agent in `trading`; its service pushes events on the caller's channel, as in section 7):

```csharp
services.AddRpcMeshAgent("Worker", (sp, server) => [new AlgoService(server)]);
await using RpcMeshAgent worker = await sp.StartRpcMeshAgentAsync("Worker");

// AlgoService (generated AlgoServiceBase): pushes progress to the channel that started the run
protected override void Start(AlgoServiceProxy sender, StartRequest request, CancellationToken ct)
{
    _ = Task.Run(async () =>
    {
        for (int step = 0; step < request.Steps; step++)
        {
            sender.ProgressOneWay(step, ComputeStep(step));      // arrives as ProgressReceived in the browser
            await Task.Delay(10);
        }
    });
}
```

**Blazor app** (a plain client: `Rpc:Endpoints:Gateway` in `wwwroot/appsettings.json` with `Name`, `Dial` and `"UseTls": true`, no `Mesh`; see section 14):

```csharp
RpcClient client = sp.GetRpcClient("Gateway");
await client.ConnectAsync(ConnectionMode.Wait);

string[] workers = await client.GetRoutesAsync<AlgoServiceProxy>();   // ["@worker-1", ...]: client-network agents hosting AlgoService
AlgoServiceProxy algo = await client.GetProxyAsync<AlgoServiceProxy>(workers[0]);   // a channel to worker-1, through the gateway

algo.ProgressReceived += e => { _progress = e.Request.Value; StateHasChanged(); };   // events "directly" from the worker
algo.StartOneWay(steps: 1000);
```

- Routes are `"@callsign"`. `GetRoutesAsync<T>()` lists the reachable agents of the gateway's `ClientNetworks` that host `T` (each agent's record carries its services: `RpcAgent.Services`, `RpcAgent.Hosts<T>()`); `GetRoutesAsync()` lists them all. Agents of other networks are neither listed nor reachable from a web client, even if the gateway is in them.
- If the worker goes away, calls fail with `RpcTargetLostException`, `algo.TargetLost` fires, and the channel rebinds (`TargetRestored`) when a worker with that call sign is back, with its event subscriptions. If the browser's link drops, the client reconnects and rebinds its channels.
- Security: the web client never sees certificates or the directory beyond the route names. Decide who may connect with `HandshakeValidator`, pass auth tokens to `GetProxyAsync(route, authToken)` and check them in the worker (`sender.AuthToken`), and use TLS (section 10). Blob payloads cross the gateway as in section 17.
- The same works for any non-mesh client, e.g. a console app that shouldn't hold certificates.

### 18.9 Child agents: worker processes without certificates

An agent often spawns its own processes: one per broker connection, one per backtest. They don't need certificates or a mesh identity of their own. Each links to its parent as a **plain client**, and the parent **vouches** for it: while the child is connected, the parent lists it inside its own (signed) record, so every member that sees the parent sees the child as `parent/name`, and web clients of a gateway see it too. Channels to the child are relayed through the parent like any route.

```
Blazor ──wss──▶ gateway ──mesh──▶ agent1 ──Unix socket──▶ algo-7 (child process: plain RpcClient, hosts AlgoService)
```

**Parent** (an agent, e.g. `RpcMeshAgent` or any mesh `RpcServer`): declare the child, then start the process.

```csharp
RpcMesh mesh = agent1.Mesh;
Process process = Process.Start("AlgoWorker.exe", $"--name algo-7 --parent localhost:{agent1Port}")!;
string callSign = mesh.AddChild("algo-7", roles: ["algo"], description: "backtest of strategy 7", processId: process.Id);   // "agent1/algo-7"
// AddChild may come before or after the process connects: the child is listed while its link is up.
// ... later, when it is done for good:
mesh.RemoveChild("algo-7");
```

**Child process**: an ordinary client whose `Name` is the child's name. It hosts the services the mesh will reach; no `Mesh` section, no certificate.

```csharp
var options = new RpcOptions
{
    Name = "algo-7",                                       // must match AddChild
    Dial = [new RpcAddress("localhost", parentPort)],      // same machine: the link moves to a Unix socket by itself
};
var client = new RpcClient(options, null, loggerFactory, c => [new AlgoService(c)]);
await client.ConnectAsync(ConnectionMode.Wait);
```

**Anyone else**: members query and call it like any agent; web clients get it from the gateway (when the parent is in one of the gateway's `ClientNetworks`).

```csharp
// A mesh member
RpcAgent[] algos = mesh.Find("trading", "algo");                           // includes "agent1/algo-7" (Hops = parent's + 1, Via = first hop)
AlgoServiceProxy algo = await mesh.GetProxyAsync<AlgoServiceProxy>("agent1/algo-7");
mesh.AgentJoined += a => ...;  mesh.AgentLeft += callSign => ...;          // raised as children come and go

// Blazor, through the gateway
string[] routes = await client.GetRoutesAsync<AlgoServiceProxy>();         // [..., "@agent1/algo-7"]
AlgoServiceProxy algo = await client.GetProxyAsync<AlgoServiceProxy>("@agent1/algo-7");
algo.ProgressReceived += e => { _progress = e.Request.Value; StateHasChanged(); };
algo.StartOneWay(steps: 1000);
```

- The child appears while its link to the parent is up, leaves (`AgentLeft`) when it drops, and comes back when it reconnects; a web client's or member's open channel gets `TargetLost`, then `TargetRestored` with its subscriptions when the same child name is back (a restarted process included).
- The child is in the parent's networks, with the roles given to `AddChild`; in each network only those the parent's certificate allows are visible. Its services are those it advertised in its handshake (`RpcAgent.Services`, `Hosts<T>()`).
- Only the parent can vouch: the child's entries travel inside the parent's record, which carries the parent's certificates, so nobody else can add children to it. The child is identified by its endpoint name on the parent; gate who may connect to the parent with `HandshakeValidator` (or a `PreSharedKey`) if other processes could reach its port.
- The parent reaches its child directly (`mesh.GetProxyAsync<T>("agent1/algo-7")` uses the child's link). `mesh.Children` lists the connected children; `PingAsync("agent1/algo-7")` measures the round trip through the parent.
- Call signs and child names can't contain `/`.

### 18.10 Notes

- **Where the mesh works, and where it doesn't:** the mesh runs when links come up or drop, when an agent changes, and when a channel is opened (to pick the path). Calls never go through it. On a direct link (in memory, Unix socket or WebSocket) a proxy's calls are exactly those of an ordinary proxy. On a relayed route each relay rewrites two header bytes and passes the frame on without deserializing it (the forwarding path of section 17; it converts only when its two links use different encryption or compression).
- Mesh traffic is control traffic on each link's system channel (core contracts 18-22: hello, announce, withdraw, ping and its answer), handled under one lock per endpoint, apart from calls; it never touches the per-call paths. Messages are batched per link and change.
- Every agent in a mesh needs this version of WebSocketLite (the core contract layout changed).
- Two agents with the same call sign and valid certificates (a copied certificate): the newer record (higher `Version`) wins. Issue one certificate per agent.
- `Metadata` and `Description` travel with every update of the record; keep them reasonably small.
- Without a `Mesh` call sign nothing changes: no mesh messages are sent, and incoming ones are ignored.
- A mesh agent without a `NodeId` gets one derived from its call sign, so several agents can run in one process and each pair of agents keeps one link.

---

## 19. Large messages, interleaving and batching

- Messages larger than `InterleavingThreshold` (default 64 KB, minimum 16 KB) are sent as chunks interleaved with other channels' traffic, so a large message doesn't hold up small calls. The order within a channel is kept. Chunks are the threshold size while other messages wait, and up to 8 times that when the link is idle.
- Small messages queued behind each other are batched into one WebSocket message (one write), without adding latency.
- Interleaving orders what WebSocketLite sends, not what the network already holds: a busy stream keeps up to about 512 KB in the socket's buffers, and every call queues behind it there (and behind its TCP retransmits on a lossy network). So streams go on a WebSocket of their own by default (`StreamLink`, section 4.2) and calls never wait behind them.
- For really large payloads use Blobs (section 13).

---

## 20. Events reference

**`RpcClient`:** `Connected` (first link up), `Reconnected` (link restored, channels rebound), `Disconnected(DisconnectReason)` (`Graceful`, `Error`, `RemoteClosed`, `Timeout`) are `Func<Task>`-style and awaited; `PeerConnected(RpcPeer)`, `PeerDisconnected(RpcPeer, DisconnectReason)`, `ChannelReserved(RpcChannel)`, `ChannelReleased(RpcChannel)`, `StateChanged(ConnectionState)` (`Connecting` when a link starts, `Connected` once it is usable: handshake accepted, channels restored; section 6.1).

**`RpcServer`:** `ClientConnected(RpcConnection)`, `ClientDisconnected(RpcConnection, DisconnectReason)`, `ClientStateChanged(RpcConnection)`, `PeerConnected(RpcPeer)`, `PeerDisconnected(RpcPeer, DisconnectReason)`. `PeerConnected` is raised before the peer can send anything, so services can subscribe to its channel events without missing any.

**`RpcMesh`:** `AgentJoined(RpcAgent)`, `AgentUpdated(RpcAgent)`, `AgentLeft(string callSign)` (section 18.4).

**Services (`XxxBase`):** override `OnPeerConnected`, `OnPeerDisconnected`, `OnChannelAdded`, `OnChannelRemoved`.

**Channels (`XxxProxy`):** `MReceived` per method, `TargetLost`, `TargetRestored`, `RequestReceived` (any request without a typed handler).

**Streams (`RpcStreamReader<T>`):** `Interrupted` (the link dropped, the stream waits for it), `Resumed` (it continues), raised on the thread pool; `State`, `WaitResumedAsync()`; named sessions: `SessionId`, `Sequence`, `Committed`, `Commit()` (section 4.2).

---

## 21. Errors and exceptions

| Exception | When |
|---|---|
| `RpcResponseException` | The remote handler threw, or refused the call (`ex.Response.ErrorMessage`, `ErrorCode`). A stream (section 4.2) ends with it when its producer throws, and with `ErrorCode = LinkLost` when the link ends (for a stream a client reads from a server, when the link does not come back within `StreamResume`). Also "Method X requires encryption." for a `RequireEncryption` call that arrived unencrypted, `ErrorCode = NotReady` (`ex.IsRetryable`) for a request that reached the peer before the link's handshake was accepted, and `ErrorCode = SessionBusy` (`ex.IsRetryable`) for a named stream session whose producer still runs on another link. A handler that throws `RpcResponseException` with an error code of its own keeps that code and message |
| `TimeoutException` ("RPC request timed out.") | No answer within `RequestTimeout` |
| `InvalidOperationException` | The link is down (the call must be retried; the client reconnects by itself), or more than 256 two-way calls are in flight |
| `RpcTargetLostException` | A routed channel's worker went away (section 17), or a mesh route broke (section 18) |
| `RpcMeshException` | `RpcMesh.GetProxyAsync` / `ConnectAsync`: the call sign is not visible or has no route (section 18) |
| `RpcConnectionRejectedException` | The server refused the connection in the handshake (validator, duplicate link, key confirmation failure / PreSharedKey mismatch, contract mismatch) |
| `RpcBlobException` (`StatusCode`) | A Blob ticket transfer was refused (404 unknown, used or expired ticket; 413 too large; 500 handler failed) |
| `FormatException` / `InvalidOperationException` at startup | Invalid configuration JSON, unknown endpoint, bad PreSharedKey, unknown provider, invalid contract list, incomplete mesh identity or a refused own certificate (section 18.2) |

---

## 22. Wire format and limits

- WebSocket path `/ws/`, binary messages. Wire protocol 20; peers with another version are refused in the handshake.
- Frame: `[Flags:1][ChannelId:2 LE][Envelope]`. Envelope: `[Head:1]([CallbackId:2 LE] two-way only)[TypeId:2 LE]([TokenLength: varint][Token])[Body]`; head bits 0-1 kind (0 one-way, 1 request, 2 response), 0x04 auth token present, bits 4-7 serializer id (0 for WebSocketLite's own messages, ids below 50, in its built-in format). Flags: 0x01 compressed, 0x02 encrypted, 0x08 encryption required.
- Batch: `[0x10]([Length: varint][Frame])...`.
- Chunk: `[0x20 | First 0x80 | Last 0x40][Slot:1]([Total:4])[data]`, at most 8 large messages in flight per direction.
- Blob stream: first chunk `[0x20|0x80|0x10(|0x40)][Slot][Total:4][FrameLength:4][Frame][piece]`, then `[0x20(|0x40)][Slot][piece]`. Pieces are encrypted one by one when the frame is, and never compressed.
- Blob reference (HTTP side channel): `[0x70][0][Length:4][FrameLength:4][Frame][Id:16]`.
- Channels: 16-bit ids (the dialer opens odd ids, the acceptor even); channel 0 is the system channel.
- Stream frame (section 4.2): an ordinary frame of the call's channel whose payload is `[0xC8][Kind:1][StreamId:2 LE][Body]`; kinds 1 item (the serialized item; the serializer id in the high 4 bits of the kind byte, as for 6), 2 complete, 3 error (`[Code:1][UTF-8 message]`), 4 cancel, 5 credit (`[Count:4 LE]`), 6 items (`([Length: 7-bit varint][Item])...`: a producer packs the items its source has ready, as far as its credit goes, into one frame of up to 32 KB (below the interleaving threshold), sent as soon as the source has to wait; the consumer is woken once per frame). Stream ids are per channel, chosen by the caller; frames from the side that did not open the stream carry bit 0x8000. An id is reused only after both sides sent and received a final frame.
- 256 two-way calls in flight per link. `MaxMessageSize` per message (16 MB default). Blob HTTP threshold 1 MB.
- HTTP endpoints under `/ws/blob/`: `<ticket>` (tickets), `u/<token>/<id>`, `d/<token>/<id>`, `p/<token>` (side channel).
- Mesh (section 18): one-way `MeshHello`, `MeshAnnounce`, `MeshWithdraw` and two-way `MeshPing` on the system channel (core contracts 18-22); routed channels name the agent as route `@<callsign>`.
- Groups (section 7.2): one-way `GroupMessage` and two-way `GroupQuery` on the system channel, one-way `ChannelGroups` from host to client (core contracts 23-26); `ReserveChannel` carries the channel's group names.

---

## 23. Setup checklist for a new project

1. **Contract project:** reference `WebSocketLite`, `WebSocketLite.CodeGen` (`PrivateAssets="all"`) and a serializer, `WebSocketLite.MemoryPack` or `WebSocketLite.MessagePack`. Add `WebSocketLite.Zstd` if links will compress. Write `[RpcService]` interfaces and DTOs the serializer handles (`[MemoryPackable] partial` or `[MessagePackObject]`). Build twice (WSL001 the first time). Check in the `.g.cs` files.
2. **Server app:** reference the contract project, `WebSocketLite` and `WebSocketLite.Kestrel`. Implement `XxxBase` classes. Add `Rpc` to appsettings.json with `Contracts` and an endpoint with `Listen` (plus `UseTls`/`CertificatePath` for TLS). Then `AddRpcServerHost("Name", (sp, server) => [...])`, `RpcContracts.Register(provider.GetRpcConfiguration())`, `await GetRpcServerHost("Name").StartAsync()`. Under ASP.NET instead: `AddRpcServer`, `RegisterClientAsync` in a middleware, `UseRpcBlobs`.
3. **Link settings on the server endpoint:** `UseCompression`, `UseEncryption` (or TLS), `MaxMessageSize` (raise it for large payloads), `RequestTimeout`, `PreSharedKey` (same on clients) when encrypting without TLS.
4. **Client app:** reference the contract project and `WebSocketLite`. Configure `Rpc:Endpoints:<Name>` with `Name`, `Dial`, `UseTls` (and `PreSharedKey` if the server has one). Then `AddRpcClient("<Name>")`, `GetRpcClient("<Name>").ConnectAsync(ConnectionMode.Wait)`, `GetProxyAsync<XxxProxy>()`.
5. **Large binary payloads:** mark the methods `[RpcMethod(RpcMethodFlags.Blob)]`, raise `MaxMessageSize`, and set `BlobPort` on the server (the listen port is fine) for the HTTP side channel. For files on disk or browser uploads, return `RpcBlobTicket`s from `server.Blobs.CreateUpload/CreateDownload` and use `client.UploadAsync/DownloadAsync` or `BrowserFiles.UploadFileAsync`.
6. **Blazor client:** additionally reference `WebSocketLite.Blazor`, call `builder.Services.AddWebSocketLiteBlazor()`, put the endpoint in `wwwroot/appsettings.json`, use TLS, and set `BlobOrigins` on the server if you want to restrict browser origins.
7. **Several processes on one machine, or client and server in one process:** nothing to do. Unix sockets and loopback are on by default (turn them off with `"UnixSocket": false` / `"Loopback": false`).
8. **Proxy in front of workers:** two endpoints on the proxy, `"Forward": "Internal"` on the public one; workers dial `Internal`; clients use `GetProxyAsync<T>(route)`.
9. **Discovery by network and role (mesh):** create a key pair per network (`wsl-tools network-key`) and a certificate per agent (`wsl-tools issue`). Give every endpoint a `Mesh` section with `CallSign`, `Roles`, `Networks` (certificates) and `Keys` (public keys, under `Defaults`). Give every agent the same `Seeds` list (under `Defaults:Mesh`) and a `Listen` port if others may link to it. Start each with `services.AddRpcMeshAgent("Name", ...)` + `await sp.StartRpcMeshAgentAsync("Name")` and `await agent.Mesh.JoinAsync(ct)`. Then `mesh.Find(network, role)`, `mesh.WaitForAsync(...)` and `mesh.GetProxyAsync<T>(callSign)`.

---

## 24. Performance

The two-process numbers below come from five Windows machines that ran the same self-contained `WebSocketLite.Benchmark --suite all` package (`--full`: 1 s warm-up and 3 s measured per cell) in the night of 2026-12-15 (01:04-02:44), with version 20.1.0, MemoryPack, .NET 10, Release and Server GC. Each machine ran its own client and server; nothing crossed machines.

| Machine | CPU | Logical CPUs | Dies (CCDs) | Memory | Memory speed | Power plan | Windows build |
|---|---|--:|--:|--:|--:|---|---|
| A (reference) | Ryzen 9 9950X | 32 | 2 | 64 GB | 5200 MT/s | High performance | 26300 |
| B | Ryzen 9 9950X | 32 | 2 | 192 GB | 3600 MT/s | High performance | 26100 |
| C | Ryzen 9 7940HX | 32 | 2 | 32 GB | 5200 MT/s | High performance | 26300 |
| D | Ryzen 9 7940HS | 16 | 1 | 96 GB | 5600 MT/s | Balanced | 26300 |
| E | Ryzen 9 7940HS (laptop) | 16 | 1 | 32 GB | 6400 MT/s (LPDDR5X) | Turbo | 26300 |

Two differences matter most in the results. A, B and C have two CPU dies, each with its own L3 cache, while D and E have one; code that hands work between threads pays more on two dies (section 24.9). B has the slowest memory and an older Windows build, and SignalR runs faster on B than on any other machine.

Tables with absolute numbers are from machine A; the cross-machine tables show how the comparison holds on the others. Treat the numbers as relative: compare WebSocketLite with SignalR in the same cell rather than across tables, since repeated runs drift by 10-30% (E, a laptop, drifts most). SignalR runs with its defaults (one invocation at a time per connection; JSON sends `byte[]` as base64). Higher is better unless the column says otherwise.

**Like with like.** Every comparison with SignalR pairs the same work: WebSocketLite plain against SignalR plain, and WebSocketLite with TLS against SignalR with TLS (on a TLS link WebSocketLite skips its own encryption, so both encrypt once, in TLS). WebSocketLite's own encryption (`UseEncryption` without TLS) has no SignalR counterpart: rows and columns marked **WSL only** show what that feature costs against WebSocketLite plain, and no ratio or count against SignalR includes them. Compression is each framework's own (zstd for WebSocketLite, permessage-deflate for SignalR), so compressed cells compare two different codecs on the same payload, not identical work. The raw results are in [WebSocketLite.Benchmark/BenchmarkResults](https://github.com/WebSocketLite/WebSocketLite/tree/main/WebSocketLite.Benchmark/BenchmarkResults), one folder per machine for this run (`*-20261215-*`, next to the folders of earlier runs) plus `cross-5-machines.md`, every cell of this run side by side. Each folder also holds `push-1die` and `push-2dies`, the push suite pinned to 16 logical CPUs on one die and spread over two (section 24.9). The stream blocks are JSON-like text, so zstd has work to do. The in-process numbers (test suite) are from the 16-thread laptop (machine E) in [WebSocketLite.Tests/PerformanceResults](https://github.com/WebSocketLite/WebSocketLite/tree/main/WebSocketLite.Tests/PerformanceResults) (`20261205-025738-*`). [README.html](https://websocketlite.github.io/WebSocketLite/) has an interactive table of every cell on every machine, and a tooltip on every outlier with the machine, its setup, how it differs from the others and a reading of the cause.

**Where WebSocketLite leads.** Every stream cell on every machine: 240 of 240 head-to-head cells (plain, TLS, compressed, TLS and compressed), 1.19-11.3x SignalR MessagePack (24.5). Small calls next to a running stream, where streams get a WebSocket of their own: 4.3-102x SignalR's calls per second with a p99 8-204 times lower, while the stream itself moves 2-7x the bytes (24.5). Calls without compression: 231 of 240 cells (24.3). Push to clients: 163 of 180 plain cells and 164 of 180 TLS cells (24.9).

**Open items.** Three results in this run are behind where they should be:

1. **Push streams to many clients on two dies.** Streams to 10 or 100 clients on A, B and C run at 0.56-0.83x SignalR in a few cells (64 B and 1 KB items), where D and E, with one die, lead most of them by up to 1.9x. Push in general costs several times the server CPU per message on two dies; pinned to one die those machines are the fastest of the five. Section 24.9.
2. **Plain client-to-server streams on machine A** ran at 0.67-0.79x of the previous version from 1 KB to 32 KB items (1 KB: 1.55 to 1.06 million items/s; 32 KB: 74,000 to 56,000) while B rose 1.08-1.20x and C and D held at 0.90-1.05x; A is still 1.8-3.1x SignalR there. An earlier run on A had the 4 KB cell as low, so part of it is drift, but these are the streams that now travel on the stream link and reach their handler through the main link's receive queue; a profile on A will tell. Machine E is lower too, by as much as its SignalR cells.
3. **One call at a time on A**: SignalR MessagePack is 3-14% quicker for 64-byte and 1 KB calls (A's WebSocketLite p50 is where it was, 41 µs; SignalR's fell from 46 to 38 µs). All eight such cells are A's; every other machine leads them.


### 24.1 How it is measured

| Tool | What it runs | Output |
|---|---|---|
| Test suite, `Category=Performance` | In one process (client and server share the CPUs, both sides counted): part 1 echo against SignalR, part 2 forwarding cost, part 2b forwarding over each transport, part 3 transports (same/other process x WebSocket/Unix socket/loopback), part 4 100 MB serialized against Blob, part 5 streams against SignalR, then the loopback, codec, serializer and compression studies. 3 s per cell (`WSL_PERF_SECONDS`), about 45 minutes | `WebSocketLite.Tests/PerformanceResults/<time>-perf-run.md` plus one CSV per part; `WSL_PERF_RUN=<stamp>` adds parts to an existing report |
| `WebSocketLite.Benchmark` | Two processes on loopback TCP, a console client and a console server it starts, so each side's CPU and allocations are measured on their own. Suites: `matrix` (TLS x encryption x compression x interleaving x auth x size x calls in flight, plus small calls during a 1 MB transfer), `compare` (hosts and security), `stream`, `scale` (1-128 connections), `push` (server to client: one-way per connection, group, stream, two-way; 1-100 clients, 64 B-16 KB) | `BenchmarkResults/benchmark-<time>-<suite>.md` and `.csv` |
| `WebSocketLite.Benchmark --suite all` | Every suite, each against its own server process (on 32 or more logical CPUs also the push suite on half of them, one die and then two, about 25 minutes more): about 75 minutes in the runs below, about 2.5 hours with `--long` (2 s + 6 s per cell); `--parts` picks suites, `--cores N` limits both processes to N logical CPUs, `--auth off` or `on` keeps one auth setting | A folder `<machine>-<N>t-<time>` with `machine.json`, `summary.md`, `console.log` and each suite's md + csv |
| `WebSocketLite.Benchmark report <folder> <folder>...` | Puts complete runs from several machines (or core counts) side by side | `cross-<time>.md` |

To compare machines, `publish.ps1` builds a self-contained zip (no SDK needed on the target) with `run-full.cmd` / `run-full.sh` (it installs a trusted localhost certificate for the TLS cells first when needed) and `compare-runs.cmd`. Details: [WebSocketLite.Benchmark/README.md](https://github.com/WebSocketLite/WebSocketLite/blob/main/WebSocketLite.Benchmark/README.md).

### 24.2 Calls against SignalR (two processes)

`--suite matrix`, one connection, a `byte[]` echo, TLS off, auth off, WebSocketLite in the same Kestrel server as SignalR. Machine A:

| Payload | WSL calls/s, 128 in flight | SignalR MessagePack | SignalR JSON | vs MessagePack | WSL CPU µs/call | MessagePack CPU µs/call | JSON CPU µs/call |
|---|--:|--:|--:|--:|--:|--:|--:|
| 64 B | 1,322,439 | 586,191 | 532,135 | 2.26x | 5.1 | 22.9 | 25.1 |
| 1 KB | 1,192,610 | 344,142 | 221,850 | 3.47x | 6.8 | 31.4 | 42.5 |
| 16 KB | 98,738 | 29,893 | 7,469 | 3.30x | 80.5 | 238.4 | 153.1 |
| 256 KB | 2,444 | 1,358 | 355 | 1.80x | 1,007 | 3,140 | 3,115 |

CPU is client plus server per call. A 64-byte call allocates about 340 bytes on the client and 170 on the server, against about 1,710 and 1,060 for SignalR MessagePack.

**The Windows send buffer.** Windows gives a TCP socket a 64 KB send buffer. With about 2 MB of 16 KB calls in flight, a link with that buffer stops and starts: every 10-30 ms all its calls finish in one burst, so p99 reaches 20-40 ms while p50 stays near 2 ms. WebSocketLite sets 4 MB on the sockets it dials and on its Kestrel listener (`SocketSendBufferSize`, Windows only). Plain 16 KB calls at 128 in flight run at 58,384-103,217 calls/s across the machines, with p99 from 1.9 ms (A) to 12.2 ms (C; B 9.0 ms, E 5.6 ms, D 3.7 ms). SignalR JSON shows the stall: its p99 for the same cell is 21-64 ms on every machine.

WebSocketLite against SignalR MessagePack on each machine, calls/s at 128 in flight:

| Machine | 64 B | 1 KB | 16 KB | 256 KB | 64 B, TLS | 1 KB, TLS | 16 KB, TLS | 256 KB, TLS |
|---|--:|--:|--:|--:|--:|--:|--:|--:|
| A: 9950X, 32 threads | 2.26x | 3.47x | 3.30x | 1.80x | 1.86x | 2.53x | 1.75x | 2.81x |
| B: 9950X, 32 threads | 2.87x | 2.63x | 2.43x | 2.36x | 2.60x | 1.90x | 1.75x | 2.15x |
| C: 7940HX, 32 threads | 1.92x | 2.39x | 2.66x | 1.84x | 1.62x | 2.18x | 2.05x | 2.48x |
| D: 7940HS, 16 threads | 1.91x | 2.67x | 3.04x | 3.02x | 1.32x | 2.29x | 1.98x | 2.41x |
| E: 7940HS, 16 threads | 1.86x | 2.55x | 3.12x | 2.09x | 1.46x | 2.33x | 2.25x | 3.13x |

Latency of one call at a time (p50, machine A): 64 B 41 µs against 38 µs for SignalR MessagePack and 38 µs for JSON; 1 KB 41 / 40 / 40 µs; 16 KB 56 / 69 / 62 µs; 256 KB 268 / 701 / 489 µs. The 64-byte p50 on the other machines: B 28 against 43 µs, C 44 against 54, D 61 against 70 (Balanced power plan: each call pays a core wake-up), E 64 against 78. On A SignalR is quicker with one call at a time (the third open item).

**Small calls during a large transfer:** 16 64-byte calls in flight on one channel while a 1 MB echo runs on another. Median small-call latency on machine A: WebSocketLite 171 µs, SignalR MessagePack 2,448 µs, SignalR JSON 11,690 µs (14x and 68x); across the five machines WebSocketLite 171-341 µs against 1,965-5,148 µs for MessagePack. The 1 MB echo itself runs at 261 MB/s with interleaving (870 MB/s with interleaving off, when the small calls wait behind whole 1 MB frames: p50 820 µs) against 545 MB/s for SignalR MessagePack; bulk data belongs in [Blob methods](#13-large-payloads-blobs). A stream next to calls is a different case: section 24.5.

**In one process** (test suite part 1, machine E, 3 s cells, 32 in flight), WebSocketLite against SignalR MessagePack: 64 B 484,002 vs 374,969 (1.29x), 1 KB 301,428 vs 250,414 (1.20x), 16 KB 51,036 vs 19,412 (2.63x), 256 KB 1,748 vs 721 (2.42x). CPU per call at 1 KB: 17.3 µs, against 41.1 for MessagePack and 53.0 for JSON. With TLS: 64 B 396,578 vs 321,471 (1.23x), 16 KB 26,663 vs 15,741 (1.69x).

### 24.3 Security, compression and auth

The same matrix, every combination of TLS, WebSocketLite encryption (`UseEncryption`, AES-GCM here) and zstd (`UseCompression`, level Low), calls/s at 128 in flight, auth off, machine A. The payload is text, so zstd has something to compress. SignalR has no encryption of its own; its compression is WebSocket permessage-deflate. Rows with WSL encryption on are WSL only (compare them with the same row with encryption off); the like-for-like rows are WSL encryption off against SignalR with the same TLS setting.

| TLS | WSL encryption | Compression | 64 B | 1 KB | 16 KB | 256 KB |
|---|---|---|--:|--:|--:|--:|
| off | off | off | 1,322,439 | 1,192,610 | 98,738 | 2,444 |
| off | off | zstd | 1,312,878 | 295,218 | 31,095 | 1,952 |
| off | on | off | 810,851 | 851,886 | 73,539 | 2,629 |
| off | on | zstd | 776,560 | 266,487 | 30,856 | 1,932 |
| on | off | off | 1,111,792 | 740,298 | 41,969 | 3,500 |
| on | off | zstd | 1,107,780 | 280,843 | 28,610 | 1,807 |
| on | on | off | 750,254 | 557,938 | 38,930 | 3,082 |
| on | on | zstd | 709,500 | 262,491 | 29,407 | 1,845 |
| WSL on HttpListener | off | off | 1,162,699 | 807,062 | 60,122 | 951 |
| SignalR MessagePack | | off | 586,191 | 344,142 | 29,893 | 1,358 |
| SignalR MessagePack | | deflate | 603,795 | 256,547 | 12,145 | 244 |
| SignalR MessagePack, TLS | | off | 597,305 | 292,032 | 23,988 | 1,248 |
| SignalR MessagePack, TLS | | deflate | 609,344 | 238,640 | 11,666 | 241 |
| SignalR JSON | | off | 532,135 | 221,850 | 7,469 | 355 |
| SignalR JSON, TLS | | deflate | 552,178 | 164,003 | 53,266 | 336 |

What to take from it:

- **Without compression and without its own encryption, WebSocketLite is ahead of SignalR MessagePack in 231 of 240 cells** across the five machines (TLS off and on, auth off and on, every size and 1, 16 or 128 in flight). Eight of the nine exceptions are one call at a time on machine A, 64 B and 1 KB (0.86-0.97x, the third open item); the ninth is B at 1 KB with 16 in flight (0.93x).
- **TLS or WSL encryption, not both.** The benchmark host registers sockets without `transportEncrypted`, so its "TLS on, encryption on" rows encrypt twice. A real host listening with TLS (`UseTls`, `CertificatePath`, or `RegisterClientAsync(..., transportEncrypted: true)`) skips WSL encryption on those links and lands on the "TLS on, encryption off" row. Without TLS, WSL encryption costs 32-47% of throughput on 64-byte calls at 128 in flight depending on the machine (an AES-GCM seal and open per message) and less as messages grow; at 16 in flight, 64-byte and 1 KB calls run at 0.75-1.14x SignalR MessagePack, which encrypts nothing, and 16 KB and 256 KB calls at 1.67-2.62x. The most is on machine B, where encryption costs 47% against 39% on A with the same CPU; the data is in cache, so the platform (build, possibly memory integrity) is the likelier cause than the memory speed.
- **Compression costs CPU that loopback doesn't pay back.** zstd at level Low turns a 1 KB echo from 1,193,000 into 295,000 calls/s here, because loopback moves bytes for free. On a real network the smaller messages win once the link, not the CPU, is the limit: the test suite's compression study (`*-perf-compression.csv`) ranks the algorithms and levels by link speed. Leave `UseCompression` off on fast LANs and on loopback; turn it on per service (`RequireCompression`) for large compressible data over slow links. Messages under 1 KB are never compressed (`MinCompressLength`), so the 64-byte rows match with and without zstd. Most of the cells where SignalR MessagePack is ahead are compressed ones (its permessage-deflate against zstd).
- **Latency of one call** moves less: 41.4 µs plain, 43.6 µs with WSL encryption (WSL only), 48.1 µs with TLS, 48.8 µs with both, against 38.4 µs (43.1 µs with TLS) for SignalR MessagePack at 64 B.

**Auth.** Every matrix cell ran twice back to back, auth off and then on. With auth on, WebSocketLite opens its channel with a token and the handler checks it the way section 12 ("Authorization per method") shows: compared once, then `RpcChannel.TryGetTrust` on every later call. SignalR connects with a bearer token (an authentication handler reads it) and calls a hub method with `[Authorize]`, which evaluates the policy on every invocation. Change from auth off to auth on, geometric mean over all cells of each framework on each machine:

| | Calls/s | p50 latency | CPU per call |
|---|--:|--:|--:|
| WebSocketLite, Kestrel | -2.3% to -0.1% | -0.2% to +3.1% | +0.2% to +2.3% |
| WebSocketLite, HttpListener | -2.1% to +0.4% | -2.1% to +2.8% | +0.3% to +3.1% |
| SignalR MessagePack | -7.4% to -3.0% | +3.0% to +7.3% | +2.4% to +6.9% |
| SignalR JSON | -6.4% to -1.9% | +1.3% to +6.5% | +0.7% to +8.3% |

A trusted channel makes WebSocketLite's check nearly free; SignalR pays for the policy on each call.

The `compare` suite (hosts and security, in the same folders) repeats a subset of these cells; `cross-5-machines.md` lists it with the others.

### 24.4 Scaling with connections

`--suite scale`: N connections at once, 16 calls in flight each, both processes on the same machine. One connection is bound by its own three loops, so throughput grows with connections until the CPUs are shared out. Machine A:

| Scenario | 1 conn | 8 conns | 32 conns | 128 conns | Peak | Server CPU µs/call at peak |
|---|--:|--:|--:|--:|--:|--:|
| WSL Kestrel, 64 B | 363,164 | 1,018,337 | 2,283,978 | 3,309,801 | **3,309,801** (128) | 4.11 |
| WSL Kestrel + WSL encryption, 64 B | 303,592 | 916,028 | 1,930,246 | 2,988,936 | 2,988,936 (128) | 4.64 |
| WSL Kestrel + TLS, 64 B | 318,524 | 921,725 | 2,059,702 | 3,143,918 | 3,143,918 (128) | 4.47 |
| WSL HttpListener, 64 B | 317,872 | 875,226 | 1,987,568 | 2,270,673 | 2,496,934 (64) | 5.05 |
| SignalR MessagePack, 64 B | 270,854 | 781,698 | 446,880 | 413,096 | 891,959 (16) | 14.69 |
| SignalR MessagePack + TLS, 64 B | 248,842 | 725,306 | 412,074 | 394,912 | 811,371 (16) | 16.28 |
| WSL Kestrel, 1 KB | 302,596 | 789,654 | 1,304,383 | 2,092,413 | 2,092,413 (128) | 6.80 |
| WSL Kestrel + TLS, 1 KB | 235,957 | 639,100 | 1,073,957 | 1,367,274 | 1,367,274 (128) | 9.01 |
| SignalR MessagePack, 1 KB | 195,252 | 513,464 | 401,558 | 411,720 | 594,571 (16) | 21.94 |

Peak 64-byte calls/s on each machine:

| Machine | WSL Kestrel | SignalR MessagePack | Ratio |
|---|--:|--:|--:|
| A: 9950X, 32 threads | 3,309,801 | 891,959 | 3.7x |
| B: 9950X, 32 threads | 4,596,800 | 1,719,627 | 2.7x |
| C: 7940HX, 32 threads | 3,368,611 | 829,890 | 4.1x |
| D: 7940HS, 16 threads | 2,653,133 | 632,673 | 4.2x |
| E: 7940HS, 16 threads | 2,165,702 | 513,053 | 4.2x |

SignalR peaks at 4-16 connections and falls back after on A, C, D and E (A: 413,000 calls/s at 128); on B (1.72 million calls/s; B is the one machine on Windows build 26100) it holds its peak to 128 connections; WebSocketLite keeps growing to 128 connections at about a quarter of SignalR's server CPU per call. Each two-way call takes its pending-call object from a lock-free slot per CPU core, so 2,048 calls in flight share no lock. At 128 connections the 64-byte p99 on machine A is 1.5 ms for WebSocketLite and 29.6 ms for SignalR MessagePack.

### 24.5 Streams against SignalR

One stream at a time on one connection, whole streams back to back (per stream 100,000 ints, or blocks of JSON-like text: about 2 MB of them in two processes, 20,000 1 KB or 2,000 16 KB in one), default credit window (256 items, and about 512 KB for items over 2 KB). Server to client is an `IAsyncEnumerable` result (SignalR: a streaming hub method read with `StreamAsync`); client to server an `IAsyncEnumerable` parameter (SignalR: a client-to-server stream).

Two processes (`--suite stream`), items/s, machine A. The ratio column pairs WSL plain with SignalR MessagePack and WSL TLS with MessagePack TLS; the two WSL only columns have no SignalR counterpart and compare with WSL plain:

| Direction | Item | WSL plain | WSL encryption (WSL only) | WSL zstd + encryption (WSL only) | WSL TLS | SignalR MessagePack | MessagePack TLS | SignalR JSON | WSL vs MessagePack (plain / TLS) |
|---|---|--:|--:|--:|--:|--:|--:|--:|--:|
| server -> client | int | 5,537,033 | 5,159,655 | 5,643,599 | 5,452,256 | 2,603,033 | 2,720,946 | 1,734,548 | 2.13x / 2.00x |
| server -> client | 1 KB | 2,619,656 | 2,039,896 | 1,979,571 | 2,176,756 | 632,200 | 566,652 | 308,143 | 4.14x / 3.84x |
| server -> client | 4 KB | 746,478 | 547,745 | 478,199 | 574,691 | 126,529 | 211,995 | 146,898 | 5.90x / 2.71x |
| server -> client | 8 KB | 361,691 | 251,587 | 184,366 | 300,255 | 74,448 | 154,964 | 70,407 | 4.86x / 1.94x |
| server -> client | 16 KB | 170,930 | 120,270 | 41,143 | 146,575 | 58,514 | 87,333 | 33,520 | 2.92x / 1.68x |
| server -> client | 32 KB | 87,494 | 70,315 | 24,035 | 79,736 | 27,577 | 44,559 | 7,948 | 3.17x / 1.79x |
| client -> server | int | 5,790,027 | 5,745,886 | 5,505,067 | 5,401,891 | 3,391,129 | 3,334,612 | 2,074,471 | 1.71x / 1.62x |
| client -> server | 1 KB | 1,059,326 | 1,377,462 | 1,950,163 | 1,248,702 | 575,276 | 461,934 | 296,029 | 1.84x / 2.70x |
| client -> server | 4 KB | 350,538 | 384,302 | 468,331 | 329,856 | 147,766 | 119,188 | 145,870 | 2.37x / 2.77x |
| client -> server | 8 KB | 182,834 | 216,990 | 180,028 | 153,952 | 75,331 | 60,248 | 127,028 | 2.43x / 2.56x |
| client -> server | 16 KB | 115,632 | 104,410 | 39,575 | 59,814 | 37,889 | 30,141 | 32,000 | 3.05x / 1.98x |
| client -> server | 32 KB | 55,983 | 77,615 | 23,185 | 35,481 | 19,038 | 15,014 | 9,445 | 2.94x / 2.36x |


Across the five machines WebSocketLite leads SignalR MessagePack in all 60 plain cells and all 60 TLS cells (1.51-6.92x plain, 1.27-3.84x with TLS), and in all 120 compressed cells, zstd against permessage-deflate (1.19-11.3x); per int item it uses 0.48-1.08 µs of CPU (both sides together) against 2.07-4.16 µs for SignalR MessagePack. Large items are paced by bytes: with items over 2 KB a stream keeps about 512 KB unacknowledged instead of 256 items, so a plain client-to-server stream of 32 KB items runs at 34,600-71,300 items/s on every machine (2.6-3.9x SignalR MessagePack) without filling the 4 MB socket send buffer. Plain client-to-server streams on machine A ran below the previous version (0.67-0.79x from 1 KB to 32 KB) while the other machines held: the second open item.

WSL only: with zstd on, a stream of text blocks is bound by the codec, which runs in the link's send loop: 8 KB items at 86,000-191,000 per second, the same with or without WSL encryption on every machine, so encryption adds nothing measurable on top of compression.

**Calls next to a stream.** Interleaving orders frames before they reach the socket, but a running stream keeps about 512 KB in the socket buffers, and a call queued behind those bytes waits for them; on a lossy network it also waits for the stream's retransmits. So a client link carries streams on a WebSocket of its own by default (`RpcOptions.StreamLink`, on the listen port unless `StreamPort` names another; see 4.2). `--suite stream` measures it: 4 callers make 64-byte echo calls back to back on their own channels while a stream of 16 KB blocks runs flat out on another channel of the same connection; SignalR runs both on its hub connection. Machine A, TLS off:

| Stream direction | Setup | Calls/s | p50 µs | p99 µs | Stream MB/s |
|---|---|--:|--:|--:|--:|
| server -> client | WebSocketLite | 69,057 | 46 | 169 | 2,375 |
| server -> client | WebSocketLite, stream link off | 20,786 | 68 | 1,738 | 976 |
| server -> client | SignalR MessagePack | 4,344 | 156 | 15,557 | 338 |
| client -> server | WebSocketLite | 84,086 | 43 | 128 | 1,447 |
| client -> server | WebSocketLite, stream link off | 24,439 | 67 | 381 | 844 |
| client -> server | SignalR MessagePack | 2,716 | 1,388 | 17,021 | 495 |

On every machine and in every TLS and compression setting the calls run at 4.3-102x SignalR's rate (7.5-41x plain, the most with the stream going up) with a p99 8-204 times lower, while WebSocketLite's stream moves 2.0-7.0x SignalR's bytes. Against WebSocketLite with the stream on the calls' socket, the separate link gives the calls 2.2-3.6x the rate and a p99 1.6-33 times lower, and the stream runs faster too (1.06-2.4x). Calls per second with the stream link on, plain, down / up: A 69,057 / 84,086, B 110,926 / 116,694, C 58,590 / 74,450, D 55,174 / 72,767, E 46,037 / 59,729. The test suite's part 7 (`DedicatedStreamLinkPerformanceTests`) runs the same setup through a network emulator: with 1% loss on a WAN path a call's p50 drops from 450 ms to 31 ms, with 2% loss and 50 ms delay from 1.4 s to 62 ms. The raw cells are `stream-calls.csv` in each machine folder.

One process (test suite part 5, machine E), items/s and CPU per item:

| Direction | Item | WSL WebSocket | CPU µs/item | SignalR MessagePack | CPU µs/item | Ratio | WSL Unix socket | WSL in memory |
|---|---|--:|--:|--:|--:|--:|--:|--:|
| server -> client | int | 5,878,989 | 0.75 | 2,299,532 | 3.33 | 2.56x | 9,077,868 | 33,726,190 |
| server -> client | 1 KB | 1,319,805 | 3.48 | 584,544 | 6.29 | 2.26x | 2,736,751 | 34,119,514 |
| server -> client | 16 KB | 75,287 | 49.6 | 36,854 | 62.4 | 2.04x | 214,565 | 28,785,637 |
| client -> server | int | 5,524,881 | 0.74 | 2,600,136 | 2.92 | 2.12x | 8,645,297 | 93,260,860 |
| client -> server | 1 KB | 992,299 | 3.85 | 351,133 | 16.45 | 2.83x | 2,891,598 | 83,996,889 |
| client -> server | 16 KB | 71,363 | 68.2 | 22,503 | 226.3 | 3.17x | 219,026 | 55,629,977 |

With zstd and WSL encryption, 1 KB items stream at 1.85-1.87 million per second in one process, faster than plain, because the compressible blocks shrink to a fraction before they cross. In memory the consumer pulls from the producer by reference, so nothing is copied.

### 24.6 Transports and forwarding

Test suite parts 1, 2, 2b and 3 (machine E), echo calls/s against a plain WebSocket in the same topology:

| Path | 64 B, 32 in flight | 1 KB, 32 | 16 KB, 32 | 256 KB, 32 |
|---|--:|--:|--:|--:|
| Unix socket, same process | 2.38x | 2.23x | 2.70x | 1.73x |
| Unix socket, other process | 1.47x | 1.88x | 2.68x | 1.23x |
| In-memory loopback, same process | 7.6x | 11.4x | 62x | 2,117x |
| Forwarded through a relay (plain -> plain), against a direct call | 0.53-0.60x | 0.63-0.66x | 0.84-0.88x | 1.05-1.06x |
| Forwarded, both hops on Unix sockets, against both hops on WebSockets | 2.20-2.33x | 2.45-2.48x | 2.64-2.66x | 2.08-2.13x |
| Forwarded, both hops in memory, against both hops on WebSockets | 7.7-7.8x | 7.5-8.7x | 5.0-5.2x | 4.1-5.9x |

In one process at 64 B, 32 in flight: WebSocket 484,002 calls/s, Unix socket 1,058,609, in-memory loopback 3,332,570, SignalR MessagePack 374,969. A relay costs 35-45% for small calls (one more hop, each with its own encryption and compression plan, and both hops share this process's CPUs here) and nothing for large ones, where the relay overlaps the two hops.

### 24.7 Large payloads

Test suite part 4 (machine E), one 100 MB incompressible call, median of 6. This cell swings up to 2x from run to run (the GC and the socket buffers dominate), so read it as orders of magnitude: plain WebSocket 231 ms serialized and 383 ms as a Blob in this run (the best of 6: 209 / 162 ms); XChaCha20 link 604 ms serialized against 266 ms as a Blob (each piece encrypted on its own, in parallel with the socket); Unix socket 103 ms serialized against 22 ms as a Blob; other process: WebSocket with AES-GCM 387 / 267 ms, XChaCha20 627 / 253 ms, Unix socket 56 / 28 ms. Browser numbers are in [13.4](#134-measured-100-mb-localhost).

### 24.8 Serializers

Messages are serialized through per-link codec tables indexed by type id (`RpcSerializer`, `RpcCodecTable`), so finding a message's codec costs an array index, not a dictionary lookup. MessagePack, the other serializer package, matches MemoryPack end to end on small messages (0.95-1.08x for ints, byte arrays, strings and single DTOs) and falls to 0.74-0.84x on lists of 137-547 DTOs, where MemoryPack's raw speed (up to 1.8x) shows; MessagePack's messages are about 20% smaller (the serializer study in the test suite's report, `SerializerPerformanceTests`).

### 24.9 Server to client: one-way calls, groups, streams and two-way calls

The same tick goes from the server to every connected client four ways (test suite part 6, `PushPerformanceTests`, one process, Ryzen 7940HS laptop, Release, 3 s per cell):

- **One-way per channel:** `channel.TickOneWay(tick)` on each of the service's `Channels`.
- **Group:** `TickOneWay(Groups.All, tick)`.
- **Stream per client:** each client reads `FeedAsync()`; the server writes into each stream's buffer.
- **Two-way per channel:** `await channel.TickAckAsync(tick)`, answered by the client, 32 in flight per client.

Each client has its own WebSocket. Throughput is measured in rounds of 256 ticks per client, and the server waits for each round to arrive before sending the next, so queues stay bounded. Msg/s sums the deliveries over all clients. Latency is one tick sent to all clients, timed until the last one has it. A tick is a sequence number, a symbol and a price (about 30 bytes); the second size adds 1 KB of random bytes.

| Settings | Clients | Item | One-way per channel | Group | Stream | Two-way | p50 / p99 µs (one-way, group, stream) |
|---|--:|---|--:|--:|--:|--:|---|
| plain | 1 | tick | 1,844,387 | 2,155,693 | 2,701,291 | 230,398 | 18/222, 25/57, 22/48 |
| plain | 10 | tick | 8,906,399 | 7,556,135 | 11,004,482 | 1,788,430 | 30/117, 31/153, 32/75 |
| plain | 100 | tick | 7,635,958 | 7,411,817 | 12,093,975 | 2,912,643 | 248/1,117, 248/952, 257/501 |
| plain | 100 | tick + 1 KB | 2,466,177 | 2,702,677 | 2,933,804 | 1,733,160 | 246/811, 250/699, 257/506 |
| zstd + encryption (WSL only) | 10 | tick | 5,600,618 | 5,061,416 | 10,128,355 | 1,766,409 | 33/135, 32/62, 41/93 |
| zstd + encryption (WSL only) | 100 | tick | 6,075,193 | 5,497,571 | 9,306,216 | 1,660,815 | 253/513, 526/1,638, 248/399 |
| zstd + encryption (WSL only) | 100 | tick + 1 KB | 1,171,469 | 1,168,244 | 3,327,249 | 985,338 | 461/5,011, 400/1,103, 328/519 |

Allocation per delivered message for a tick, both sides together: one-way per channel 205 B, group 150 B, stream 92 B, two-way 526 B. Most of it is the deserialized tick itself on the client (the object and its symbol string). A stream keeps at most four Items frames queued on its link (`RpcStreamWriter.MaxQueuedFrames`) and reuses the buffers the send loop hands back, so a 16 KB stream to 100 clients allocates about 130 bytes per item on the server.

**Two processes, against SignalR, three payload sizes.** `WebSocketLite.Benchmark --suite push` (part of `--suite all`) runs the same four methods with the clients in one process and the server in another: a `byte[]` of JSON-like text of 64 B, 1 KB or 16 KB to 1, 10 and 100 clients, for WebSocketLite plain, with zstd + its own encryption and with TLS, and SignalR MessagePack plain and with TLS (`Clients.Client(id).SendAsync` per connection, `Clients.All.SendAsync`, a `ChannelReader` hub stream, client results with `InvokeAsync`). Throughput rounds carry about 512 KB per client; latency is one message to every client, from the request that starts it until the last client has it. Machine A, 0.6 s + 2 s per cell, TLS off, messages delivered per second, WebSocketLite / SignalR MessagePack:

| Clients | Size | One-way per channel | Group | Stream | Two-way |
|--:|--:|--:|--:|--:|--:|
| 1 | 64 B | 2.79M / 1.84M (1.52x) | 2.30M / 1.74M (1.32x) | 3.74M / 1.81M (2.06x) | 537k / 223k (2.41x) |
| 1 | 1 KB | 1.57M / 1.34M (1.17x) | 1.46M / 1.30M (1.13x) | 1.87M / 1.32M (1.41x) | 384k / 174k (2.21x) |
| 1 | 16 KB | 139k / 101k (1.37x) | 133k / 98k (1.36x) | 137k / 102k (1.35x) | 20k / 15k (1.38x) |
| 10 | 64 B | 2.59M / 1.32M (1.96x) | 1.69M / 1.39M (1.21x) | 2.27M / 3.31M (0.69x) | 1.16M / 379k (3.06x) |
| 10 | 1 KB | 4.15M / 1.09M (3.80x) | 1.40M / 1.18M (1.19x) | 3.75M / 3.16M (1.19x) | 1.18M / 309k (3.82x) |
| 10 | 16 KB | 308k / 226k (1.37x) | 303k / 210k (1.45x) | 298k / 251k (1.19x) | 52k / 59k (0.88x) |
| 100 | 64 B | 1.36M / 1.12M (1.22x) | 1.25M / 1.23M (1.01x) | 4.13M / 4.96M (0.83x) | 4.52M / 2.80M (1.61x) |
| 100 | 1 KB | 1.84M / 763k (2.42x) | 1.81M / 884k (2.05x) | 2.27M / 3.99M (0.57x) | 2.85M / 2.26M (1.26x) |
| 100 | 16 KB | 313k / 207k (1.51x) | 323k / 228k (1.42x) | 245k / 239k (1.03x) | 280k / 240k (1.16x) |


With TLS on both sides (WebSocketLite with TLS against SignalR MessagePack with TLS), msg/s ratio, machine A:

| Clients | Size | One-way per channel | Group | Stream | Two-way |
|--:|--:|--:|--:|--:|--:|
| 1 | 64 B | 1.39x | 1.83x | 1.83x | 1.59x |
| 1 | 1 KB | 1.82x | 1.31x | 1.78x | 1.55x |
| 1 | 16 KB | 1.75x | 1.78x | 1.68x | 1.23x |
| 10 | 64 B | 5.92x | 2.13x | 0.59x | 3.52x |
| 10 | 1 KB | 3.63x | 3.41x | 1.21x | 2.59x |
| 10 | 16 KB | 1.70x | 1.67x | 1.18x | 0.90x |
| 100 | 64 B | 2.20x | 1.23x | 0.57x | 1.63x |
| 100 | 1 KB | 3.73x | 2.67x | 1.04x | 1.42x |
| 100 | 16 KB | 1.49x | 1.37x | 1.01x | 1.41x |


**Streams to one client** keep up with one-way calls on the same link: 16 KB items reach 69,000-190,000 items/s (1.17-1.76x SignalR, 1.63-1.72x with TLS) against 59,000-168,000 for one-way calls, and 1 KB items 1.41-1.63x SignalR on every machine. With 10 clients 16 KB streams run at 1.19-1.57x, with 100 clients at 0.92-1.03x.

**One die against two.** Push is where the machines differ most. The same cell, 64-byte one-way calls per channel to 10 clients, TLS off, in the full run (all logical CPUs) and in the two passes `--suite all` adds on machines with 32 or more logical CPUs, the push suite pinned to half of them: first on one die (the first 16 CPUs, `push-1die`), then 8 on each die (`push-2dies`). D and E have one die and 16 logical CPUs; their full runs are the comparison:

| Machine | Run | WebSocketLite msg/s | SignalR msg/s | WSL server CPU µs/msg | SignalR server CPU µs/msg |
|---|---|--:|--:|--:|--:|
| A: 9950X | all 32 CPUs, two dies | 2.59M | 1.32M | 4.42 | 13.18 |
| A: 9950X | 16 CPUs, one die | 10.05M | 2.83M | 0.71 | 3.79 |
| A: 9950X | 16 CPUs, two dies | 5.31M | 1.96M | 1.56 | 5.53 |
| B: 9950X | all 32 CPUs, two dies | 1.74M | 1.02M | 8.76 | 14.94 |
| B: 9950X | 16 CPUs, one die | 11.26M | 2.37M | 0.69 | 3.86 |
| B: 9950X | 16 CPUs, two dies | 4.60M | 1.43M | 2.10 | 6.25 |
| C: 7940HX | all 32 CPUs, two dies | 1.85M | 1.19M | 5.38 | 15.13 |
| C: 7940HX | 16 CPUs, one die | 8.61M | 2.27M | 0.78 | 5.04 |
| C: 7940HX | 16 CPUs, two dies | 4.03M | 1.67M | 1.93 | 6.63 |
| D: 7940HS | all 16 CPUs, one die | 7.32M | 2.09M | 1.02 | 4.95 |
| E: 7940HS | all 16 CPUs, one die | 6.51M | 1.81M | 1.01 | 5.60 |

On one die the 16-core desktops are the fastest machines of the five: A and B deliver 10.1-11.3 million messages per second at about 0.7 µs of server CPU each, 1.4-1.7x D and E. The same 16 CPUs spread over two dies deliver about half as much at 2-3x the CPU, and all 32 CPUs a quarter to a seventh as much at 6-13x the CPU. SignalR shows the same pattern, less steeply (2.83M on one die, 1.96M spread, 1.32M on all CPUs on A). The cost is cache lines moving between the dies and threads waking each other across them: the server's sender, each link's send loop and the client's receive loops hand messages along through shared queues, and with all 32 CPUs the thread pool runs the 10 links' loops on both dies. Two-way calls, which wait for each answer, lose less (A: 2.43M on one die, 1.16M on all CPUs). On a two-die server, an affinity mask that keeps the process on one die (Task Manager, `start /affinity`, or `DOTNET_PROCESSOR_COUNT` with an affinity mask) delivers the most for push-heavy work; it is the first open item.

Across the full runs SignalR MessagePack is ahead in 17 of 180 plain cells (WebSocketLite plain against SignalR plain) and 16 of 180 TLS cells, mostly streams to 10 and 100 clients on A, B and C (24 of the 33; the rest three group cells, four two-way cells and two one-way cells). With compression (zstd against permessage-deflate) it is ahead in 23 of 180 and, with TLS, 17 of 180 cells, mostly one 1 KB message to one client at a time, where zstd costs more CPU than deflate. On D and E WebSocketLite leads with 64-byte and 1 KB messages to 10 and 100 clients by 1.7-3.6x for one-way calls, 1.3-2.1x for groups, 0.8-1.9x for streams, 1.4-1.7x for two-way calls.

Server CPU per delivered 64-byte message at 100 clients (TLS off), machine A against machine D:

| Method | WebSocketLite, A | SignalR, A | WebSocketLite, D | SignalR, D |
|---|--:|--:|--:|--:|
| One-way per channel | 12.09 µs | 20.05 µs | 1.16 µs | 4.05 µs |
| Group | 14.44 µs | 18.23 µs | 1.06 µs | 2.08 µs |
| Stream | 5.76 µs | 4.15 µs | 0.73 µs | 0.73 µs |
| Two-way | 3.23 µs | 6.06 µs | 2.08 µs | 3.25 µs |

With zstd + encryption a stream of 1 KB items to 100 clients carries 5.8M msg/s against 2.7M for one-way calls on the same link (machine A): compression and encryption run once per frame of packed items. Fan-out latency is close for both frameworks: about 40-42 µs to one client (SignalR 45-46 µs), 324-330 µs to 100 for 64 B and 1 KB (SignalR 320-330 µs), 0.48 ms for 16 KB to 100 clients (SignalR 0.57 ms).

What this means:
- **Streams carry the most with small items:** 1.2-1.6x one-way calls with ticks, 2.6-3x with compression and encryption. The sender packs the items that are ready into one frame, so one frame header, compression pass and encryption tag cover several items. Across processes a stream to one client now keeps up with one-way calls at every size; to 10 and 100 clients on two-die machines it can trail them (the first open item).
- **Groups and one-way calls are close in throughput:** per-link work dominates (envelope, compression, encryption, the socket, and the client's receive). A group still serializes once instead of once per member, allocates nothing per member on the server (150 against 205 B per delivered tick), and costs less CPU at 100 clients. The saving grows with the cost of serializing the message. A group is also the only one of the four that needs no loop over channels, follows clients across reconnects, and spans a mesh.
- **Two-way calls cost 2-8x** in throughput in one process and add an answer per message. Use them only when the server needs the answer. Against SignalR's client results WebSocketLite leads on every machine at 100 clients (1.26-1.83x for 64 B and 1 KB), and by 2.5-3.8x with 10 clients on the two-die machines.
- **Against SignalR** the largest lead is in one-way calls per connection (1.22-3.80x with 10 or 100 clients on machine A; 1.7-3.6x for 64 B and 1 KB on D and E): SignalR's `Clients.Client(id).SendAsync` costs more per call than its `Clients.All`, while WebSocketLite's per-channel call is as cheap as its group send.
- **Latency is the same** for one-way calls, groups and streams at a given load (tens of µs to one client or ten, about 250 µs to fan out to 100 clients from one process). Streams have the tightest p99.

So: push market data with groups (one serialization, membership kept across reconnects, mesh-wide). Use a stream per subscriber for per-client feeds that must not lose items or that need backpressure (execution reports with a sequence number, history, exports). Use two-way calls only when the server needs an answer.

---

## 25. Dependencies and building

| Package | Purpose |
|---|---|
| MemoryPack | WebSocketLite.MemoryPack only: binary serialization |
| MessagePack | WebSocketLite.MessagePack only: binary serialization |
| Chaos.NaCl.Standard | Curve25519 key exchange, Ed25519 mesh certificates |
| NaCl.Core | WebSocketLite.XChaCha20 only: XChaCha20-Poly1305 where the OS has no ChaCha20 (browsers) |
| ZstdSharp.Port | WebSocketLite.Zstd only: Zstandard compression (managed) |
| Microsoft.Extensions.Configuration (+ Binder, Json), DependencyInjection.Abstractions, Logging.Abstractions | Configuration, DI, logging |
| Microsoft.AspNetCore.App (framework reference) | WebSocketLite.Kestrel only |
| Microsoft.AspNetCore.Components.Web | WebSocketLite.Blazor only |
| Microsoft.CodeAnalysis.CSharp | The source generator (build time only) |

```bash
dotnet build WebSocketLite.sln
dotnet run --project WebSocketLite.Tools -- network-key                       # mesh keys and certificates (section 18.2)
dotnet test WebSocketLite.Tests -c Release --filter "Category!=Performance"
dotnet test WebSocketLite.Tests -c Release --filter Category=Performance   # writes WebSocketLite.Tests/PerformanceResults/<time>-perf-run.md
dotnet run --project WebSocketLite.Benchmark -c Release -- --suite all         # two-process benchmark against SignalR, about 60 minutes (section 24.1)
```

Building needs the .NET 11 SDK and the .NET 10 runtime: the packages target net10.0 and net11.0, and the tests run on both. Apps on the .NET 10 SDK (10.0.4xx or later) use the net10.0 build. Release notes: `ReleaseNotes.txt`.

**License:** proprietary, evaluation only (`LICENSE.txt`, shipped in every package, which asks for license acceptance; every source file carries a copyright header pointing to it). You may evaluate the unmodified packages free of charge for 30 days in development and test. Any other use, commercial or not, including production use and use in free, open-source, personal, educational or non-profit projects, needs prior written authorization (a signed license) from Kirill Prokopenko (websocketlite@outlook.com).
