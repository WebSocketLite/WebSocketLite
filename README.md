**Interactive version:** [the full guide with diagrams and animations](https://websocketlite.github.io/WebSocketLite/) | **SDK reference:** [.NET](https://websocketlite.github.io/WebSocketLite/sdk-dotnet.html), [Java](https://websocketlite.github.io/WebSocketLite/sdk-java.html), [Python](https://websocketlite.github.io/WebSocketLite/sdk-python.html), [JavaScript](https://websocketlite.github.io/WebSocketLite/sdk-javascript.html) | **NuGet:** [all packages](https://www.nuget.org/profiles/WebSocketLite)

# WebSocketLite

**A unified, high-performance communication framework for distributed .NET, Java and Python applications, with clients for the browser in Blazor, JavaScript and TypeScript.**

Strongly typed bidirectional RPC, real-time broadcasting, resumable streams, durable queues, transparent forwarding and secure mesh networking — all in one framework. Connect services across processes, machines and browsers using ordinary C# interfaces, with low latency, minimal resource consumption and built-in resilience.

`High Throughput` · `Low Latency` · `Low Allocation` · `Automatic Reconnection` · `Durable Messaging` · `Service Discovery` · `Blazor Native`

**[Quick start](#18-quick-start)** · [Compatibility](#compatibility-matrix) · [Performance at a glance](#performance-at-a-glance) · [.NET SDK](https://websocketlite.github.io/WebSocketLite/sdk-dotnet.html) · [Java SDK](https://websocketlite.github.io/WebSocketLite/sdk-java.html) · [Python SDK](https://websocketlite.github.io/WebSocketLite/sdk-python.html) · [JavaScript SDK](https://websocketlite.github.io/WebSocketLite/sdk-javascript.html) · [Downloads](https://websocketlite.github.io/WebSocketLite/downloads/) · [GitHub](https://github.com/WebSocketLite/WebSocketLite) · [NuGet](https://www.nuget.org/profiles/WebSocketLite)

```powershell
dotnet add package WebSocketLite
dotnet add package WebSocketLite.CodeGen
```

**Author:** Kirill Prokopenko (websocketlite@outlook.com) | **GitHub:** [WebSocketLite/WebSocketLite](https://github.com/WebSocketLite/WebSocketLite) | **Version:** 22.4.0 | **Target:** .NET 10 and .NET 11 | **License:** [Free for personal and educational use · 60-day commercial evaluation](#licensing)

> **Upgrading.** Version 22 speaks wire protocol 22. A peer on another protocol version is refused in the handshake, so update servers and clients to 22 together.

This file is meant to be complete: it covers every feature, how to turn it on in code and in configuration, and how to use it. You should not need to read the source to set WebSocketLite up. For every public type and member, and what each is for, see the SDK reference of your language: [.NET](https://websocketlite.github.io/WebSocketLite/sdk-dotnet.html), [Java](https://websocketlite.github.io/WebSocketLite/sdk-java.html), [Python](https://websocketlite.github.io/WebSocketLite/sdk-python.html) or [JavaScript and TypeScript](https://websocketlite.github.io/WebSocketLite/sdk-javascript.html).

---

## Core capabilities

One programming model for service calls, events, streams and messaging, from local processes to distributed networks.

- **[Strongly typed RPC](#2-defining-services).** Define services as C# interfaces. A source generator writes typed proxies, service bases and binary messages for your serializer (MemoryPack, MessagePack or LitePack) at build time; contract ids need no id file.
- **[Java and Python](#12-java-and-python).** The same contracts generate proxies and service bases for Java 21 and Python 3.11: clients and servers that talk to .NET and to each other.
- **[Bidirectional channels](#5-calling-in-both-directions-events-auth-tokens).** Client and server are roles, not capabilities: both peers host and call services, and servers can dial clients. Many independent channels share one link; one-way calls and events keep their order per channel, two-way calls run concurrently.
- **[Built-in resilience](#52-mesh-groups-group-calls-failover-and-queries).** Automatic reconnection, restored channels and subscriptions, and groups that follow clients when they fail over to another mesh agent. [Streams](#22-streams-iasyncenumerablet-and-channelreadert) (`IAsyncEnumerable<T>` and `ChannelReader<T>` in both directions) resume after a dropped link or a restart, on a stream WebSocket of their own that keeps bulk traffic away from latency-sensitive calls.
- **[Durable queues](#6-durable-queues-rpcdurablequeuet).** Server-hosted queues with a journal that survives restarts: publisher confirms, competing consumers, acknowledgements, retries, delays and dead letters.
- **[Durable streams](#61-durable-streams-rpcdurablestreamt).** Append-only, numbered records that stay after they are read: any number of readers replay the history from any position and go on live, across dropped links and restarts. A stream can also [carry the messages of services](#62-service-calls-through-a-stream-rpcdurablestream) and join its parties like a FIX session: missed messages first and then live, and what a side sends is either delivered or reported as not delivered, never sent late.
- **[Real-time broadcasting](#51-groups-one-call-to-many-channels).** Send to groups, rooms or single users, serialized once per send. Memberships come back with their channels after a reconnect.
- **[Flexible transports](#13-loopback-same-process).** In the same process, messages pass in memory by reference; on the same machine they go over a [Unix domain socket](#14-unix-domain-sockets-same-machine); otherwise over a WebSocket, with or without TLS.
- **[Security and compression](#8-security-tls-encryption-pre-shared-key).** TLS, or Curve25519 + XChaCha20/AES-GCM link encryption with an optional pre-shared key; per-channel authentication; zstd, Brotli or your own compression; encryption and compression chosen per method.
- **[Large binary payloads](#11-large-payloads-blobs).** Blob methods stream raw bytes with one copy per side, interleaved with small calls, and can leave the link over a plain HTTP side channel.
- **[Transparent forwarding](#15-forwarding-proxy-nodes).** A proxy node relays channels to workers behind it by rewriting two header bytes, without deserializing anything.
- **[Distributed mesh](#16-mesh-networks-roles-and-call-signs).** Agents find each other by network and role, with Ed25519 membership certificates, and call each other by call sign over a direct link or relays.
- **[Blazor WebAssembly](#12-blazor-webassembly).** Browser apps use the same typed contracts as the back end, with a fast path for large uploads and downloads and file uploads straight from an input.
- **[JavaScript and TypeScript](#121-javascript-and-typescript).** The same contracts generate typed clients for web pages without WebAssembly: one module of 57 KB (compressed) with calls, streams, queues and services of the page.

Zero-allocation hot paths: the send, receive and dispatch loops, framing and relaying. The architecture is in [How it works](#how-it-works).

---

## Compatibility matrix

.NET, Java and Python have clients, servers and mesh agents, all generated from the same C# contract, and speak the same wire protocol (22) to each other. Any of them can be on either end of a link. Browsers have clients: Blazor WebAssembly with the .NET library, and a library of its own for JavaScript and TypeScript.

### Who connects to whom

| Client ↓ · Server → | .NET | Java | Python |
|---|---|---|---|
| **.NET** | In memory, Unix socket, WebSocket. MemoryPack, MessagePack or LitePack | Unix socket, WebSocket. LitePack or MessagePack | Unix socket, WebSocket. LitePack or MessagePack |
| **Java** | Unix socket, WebSocket. LitePack or MessagePack | In memory, Unix socket, WebSocket. LitePack or MessagePack | Unix socket, WebSocket. LitePack or MessagePack |
| **Python** | Unix socket, WebSocket. LitePack or MessagePack | Unix socket, WebSocket. LitePack or MessagePack | In memory (one event loop), Unix socket, WebSocket. LitePack or MessagePack |
| **Browser** (Blazor) | WebSocket. MemoryPack, MessagePack or LitePack | WebSocket. LitePack or MessagePack | WebSocket. LitePack or MessagePack |
| **Browser** (JavaScript, TypeScript) | WebSocket. LitePack or MessagePack | WebSocket. LitePack or MessagePack | WebSocket. LitePack or MessagePack |

In memory: both ends in one process ([loopback](#13-loopback-same-process)). Unix socket: both on [one machine](#14-unix-domain-sockets-same-machine). WebSocket: everywhere, with or without TLS. The link takes the fastest one by itself.

### What each language has

| Feature | .NET | Java | Python | Browser (Blazor) | Browser (JavaScript) | Details |
|---|---|---|---|---|---|---|
| Runs on | .NET 10, 11 | Java 21 and later | Python 3.11 to 3.14: Windows and Linux x64, macOS on Apple silicon | Blazor WebAssembly on .NET 10, 11 | Browsers: Chrome and Edge 94, Firefox 93, Safari 16.4 and later; Node 22 | Packages: [.NET](#171-packages-net), [Java](#172-packages-java), [Python](#173-packages-python), [JavaScript](#174-packages-javascript-and-typescript) |
| Client | ✓ | ✓ | ✓ | ✓ | ✓ | [Services](#2-defining-services) |
| Server | ✓ | ✓ | ✓ | – | – | [Java and Python](#12-java-and-python) |
| Calls, one-way calls, events, calls back | ✓ | ✓ | ✓ | ✓ | ✓ | [Calls](#5-calling-in-both-directions-events-auth-tokens) |
| Several server addresses, connection modes, connection events with the reason | ✓ | ✓ | ✓ | ✓ | ✓ | [Client](#41-creating-and-connecting) |
| Reconnects by itself; calls made meanwhile wait for the next link | ✓ | ✓ | ✓ | ✓ | ✓ | [Client](#41-creating-and-connecting) |
| Services on a client, which the server calls | ✓ | ✓ | ✓ | ✓ | ✓ | [Calls](#5-calling-in-both-directions-events-auth-tokens) |
| A client that listens, so that a server dials it | ✓ | ✓ | ✓ | – | – | [Configuration](#20-configuration-reference) |
| Refuses a client with a reason, drops silent clients | ✓ | ✓ | ✓ | – | – | [Server](#34-server-api) |
| Message log at the level of each method | ✓ | ✓ | ✓ | ✓ | ✓ | [Logs](#23-descriptive-parameters-in-rpc-logs) |
| Streams in both directions, resumed after a lost link; named sessions | ✓ | ✓ | ✓ | ✓ | ✓ | [Streams](#22-streams-iasyncenumerablet-and-channelreadert) |
| Groups on a server | Hosts | Hosts | Hosts | Member | Member | [Groups](#51-groups-one-call-to-many-channels) |
| Durable queues | Hosts, uses | Hosts, uses | Hosts, uses | Uses | Uses | [Durable queues](#6-durable-queues-rpcdurablequeuet) |
| Durable streams | Hosts, uses | Hosts, uses | Hosts, uses | Uses | Uses | [Durable streams](#61-durable-streams-rpcdurablestreamt) |
| Service calls through a stream | Hosts, uses | Hosts, uses | Hosts, uses | Uses | Uses | [Through a stream](#62-service-calls-through-a-stream-rpcdurablestream) |
| Forwarding to workers | ✓ | ✓ | ✓ | – | – | [Forwarding](#15-forwarding-proxy-nodes) |
| Mesh agent, groups across the mesh | ✓ | ✓ | ✓ | Through a gateway, also as child agent | Through a gateway, also as child agent | [Mesh](#16-mesh-networks-roles-and-call-signs), [mesh groups](#52-mesh-groups-group-calls-failover-and-queries), [web clients](#168-web-clients-blazor-through-a-gateway-agent) |
| Raw `Blob` payloads, large ones over HTTP | ✓ | ✓ | ✓ | ✓ | ✓ | [Blob](#111-the-blob-flag), [HTTP](#112-transparent-http-side-channel-blobport) |
| Blob tickets: files over HTTP | Hosts, uses | Hosts, uses | Hosts, uses | Uses | Uses | [Tickets](#113-blob-tickets-streaming-files-over-http) |
| Several sockets per link | ✓ | ✓ | ✓ | Works, no faster | ✓ | [Sockets](#43-several-sockets-per-link-calllinks-streamlinks) |
| LitePack, MessagePack | ✓ | ✓ (default LitePack) | ✓ (default LitePack) | ✓ | ✓ (default LitePack) | [Serializers](#11-serializers) |
| MemoryPack | ✓ (default) | – | – | ✓ | – | [Serializers](#11-serializers) |
| zstd | With [its package](#171-packages-net) | ✓ | ✓ | With [its package](#171-packages-net) | ✓ | [Compression](#9-compression) |
| Brotli | ✓ | ✓ | ✓ | – | – | [Compression](#9-compression) |
| TLS | ✓ | ✓ | ✓ | By the browser | By the browser | [Security](#8-security-tls-encryption-pre-shared-key) |
| Link encryption, pre-shared key | AES-GCM, XChaCha20 | AES-GCM, XChaCha20 | AES-GCM, XChaCha20 | XChaCha20 | XChaCha20 | [Security](#8-security-tls-encryption-pre-shared-key) |
| Compression and encryption per method | ✓ | ✓ | ✓ | ✓ | ✓ | [Flags](#10-method-and-service-flags) |
| Token per channel | ✓ | ✓ | ✓ | ✓ | ✓ | [Auth tokens](#5-calling-in-both-directions-events-auth-tokens) |
| Own serializers, compression, encryption | ✓ | – | – | ✓ | – | [Serializers](#11-serializers) |
| Schedulers | ✓ | – | – | – | – | [Schedulers](#44-schedulers-heavy-services-on-threads-of-their-own-advanced) |
| Settings | `appsettings.json` or code | Code | Code | `appsettings.json` or code | Code | [Configuration](#20-configuration-reference) |

### Blazor or JavaScript in the browser

Both are full clients, for the same servers and services. They differ in this:

| | Blazor | JavaScript, TypeScript |
|---|---|---|
| Runs on | WebAssembly: the page loads the .NET runtime | The browser itself, or Node 22: one module of 57 KB |
| Written in | C#, with the types of the contract | JavaScript or TypeScript, with generated types; `[RpcTypeMapping]` chooses the browser type of a value ([12.1](#121-javascript-and-typescript)) |
| Serializers | MemoryPack, MessagePack, LitePack, your own | LitePack, MessagePack. A .NET server that has only MemoryPack needs one of the two as well |
| Compression, encryption | zstd and XChaCha20, or your own | zstd and XChaCha20 |
| Settings | `appsettings.json` or code | Code |

The JavaScript client is for JavaScript and TypeScript alike:

| | Language |
|---|---|
| The package `websocketlite` | JavaScript, with hand-written declarations (`.d.ts`) for TypeScript and editors |
| Generated code | Both, from every build: TypeScript, readable JavaScript and small JavaScript with declarations |
| Samples | GettingStarted: a page in JavaScript and one in TypeScript. TradingDesk: JavaScript |

---

## Performance at a glance

WebSocketLite 22.1.5 · December 20–21, 2026 standard runs (durable stream delivery measured with 22.1.5, the others with 22.1.3) · Five machines, default settings, TLS off. Figures show the median and the WebSocketLite range.

|  | WebSocketLite | Competitor | Scenario |
|---|--:|--:|---|
| **Concurrent RPC throughput** | **892K calls/s** (759K-1.08M) | SignalR MessagePack: 307K calls/s | 1 KB echo, 128 calls in flight on one connection on both sides, Kestrel |
| **RPC latency during streaming** | **107 µs p99** (87-162) | SignalR MessagePack: 10,622 µs p99 | 1 KB echo calls alongside a server-to-client stream, with the default stream link (a WebSocket of its own) |
| **Streaming throughput** | **1,711 MB/s** (1,491-2,468) | SignalR MessagePack: 793 MB/s | One server-to-client stream of 1 KB items on one connection |
| **Durable queue delivery** | **983K messages/s** (815K-1.61M) | RabbitMQ persistent queue: 69K messages/s | 1 KB messages from a durable queue (`Flush`: on disk before it is confirmed) to 4 consumers; both brokers in Linux containers |
| **Durable stream delivery** | **321K messages/s** (253K-468K); replay 912K messages/s | RabbitMQ stream: 152K messages/s; replay 285K messages/s (3.2x) | 1 KB messages appended to a durable stream and read live by one reader (`Write`, RabbitMQ's own guarantee); replay is one reader reading a stored backlog; both in Linux containers |

Client and server ran on the same machine. RabbitMQ comparisons ran in Linux containers. [Switch payload size and TLS (On, Off, Custom)](readme.html#performance-highlights) · [Compare workloads](#26-performance-by-workload) · [CPU and memory charts](readme.html#resource-charts) · [How we measured](#how-we-measured)

---

## Use cases

Where WebSocketLite fits best.

- **Finance and trading:** order routing, market data and execution, where every microsecond and every message counts.
- **Online games and live events:** multiplayer backends and live audiences that need instant updates for everyone.
- **IoT, industry and energy:** devices, sensors and sites reporting around the clock to a central system.
- **Collaboration, chat and dashboards:** web apps where many people see the same data change live.
- **Distributed systems and operations centres:** many services and sites working together as one network.
- **Internal company platforms:** the communication layer between a company's own services and apps.

---

## Ways to connect

Five ways to talk over WebSocketLite, shown on one mesh: two Blazor apps are clients of a gateway agent; the gateway links the queue server `orders-1` directly (an agent too, also linked to the hub) and a hub that links the agents `pricer-1` and `desk-1` (the hub is the internal relay agents dial; in a small system the gateway can be the hub). The same calls work on a single link between one client and one server; only the route changes. [readme.html](https://websocketlite.github.io/WebSocketLite/#connect) plays each one as an animation.

```
┌──────────────┐                                    ┌────────────┐
│ Blazor app 1 │──┐                            ┌────│  pricer-1  │ MarketService ─┐
│ child app-1  │  │  ┌───────────┐       ┌─────┴┐   └────────────┘                │ direct
└──────────────┘  └──│  gateway  │ mesh  │ hub  │                                 │ link
               wss   │   agent   │───────│      │                                 │
┌──────────────┐  ┌──│  (edge)   │       └─┬───┬┘   ┌────────────┐                │
│ Blazor app 2 │──┘  └─────┬─────┘         │   └────│   desk-1   │ agent ─────────┘
│ child app-2  │           │               │ mesh   └─────┬──────┘
└──────────────┘           │     ┌─────────┴──────┐       │
                           └─────│    orders-1    │───────┘ direct link
                                 │ queue "orders" │
                                 └────────────────┘
```

| Way | Who starts it | What it is for | Code |
|---|---|---|---|
| **Client → server** | The client opens a proxy and calls | Requests with answers, one-way commands kept in order | `var market = await client.GetProxyAsync<MarketProxy>("@pricer-1");` then `await market.QuoteAsync("EURUSD")`; against one server, `GetProxyAsync<MarketProxy>()` |
| **Server callbacks** | The server, on a channel a client opened, or through the caller's peer | Events, notifications, asking the client something; no dial back to the browser needed | `sender.QuoteChangedOneWay(quote)` (raises `QuoteChangedReceived` in the app), or `await sender.Peer.GetProxyAsync<AlertsProxy>()` (section 5) |
| **Server streaming** | The client calls a method that returns `IAsyncEnumerable<T>` | Live data while the call runs, with flow control; streams also go client to server and both ways | `await foreach (Tick t in market.TicksAsync("EURUSD", ct))` (section 2.2) |
| **Peer to peer** | Either side, by call sign | Services that call each other both ways, with calls and streams, over a direct link or a route; browsers cannot accept connections, so two Blazor apps talk through the gateway, which declares them child agents | `await mesh.GetProxyAsync<MarketProxy>("pricer-1")` from desk-1 (a direct link), `GetProxyAsync<DeskProxy>("desk-1")` back; between the apps, `gateway.Mesh.AddChild("app-2")` on the gateway and `client.GetProxyAsync<ChatProxy>("@gateway/app-2")` in app 1 (section 16) |
| **Queues** | A producer publishes; consumers take when they run | Work that must not be lost while nobody is consuming: here both apps publish orders, `pricer-1` and `desk-1` compete for them, and each pushes a fill to both apps through a mesh group | Apps: `await client.GetQueueAsync<Order>("orders", "@orders-1")`; consumers: `await mesh.GetQueueAsync<Order>("orders-1", "orders")` (a direct link when it can dial `orders-1`, else via the hub), then `FilledOneWay(Groups["fills"], fill)` (sections 6 and 5.1) |

In this picture the relays (the gateway, and the hub for agents behind it) pass every message on without deserializing it: they rewrite the channel id and pass the frame on. Security is per hop (TLS or WSL encryption on each link), and an auth token travels with the channel to the agent that checks it.

---

## How it works

Every link carries many channels at once, in both directions. The first five points below follow frames between two peers; the last three go beyond the pair. [readme.html](https://websocketlite.github.io/WebSocketLite/) shows each one as an animation.

- **Three loops on every link.** A proxy puts its call in the send queue, and the send loop writes it to the socket as a frame. On the other side the receive loop reads the frame and the dispatch loop runs the handler of its channel. The answer comes back the same way, and the caller's dispatch loop completes the waiting call. These three loops serve every channel of the link: there are no threads per call or per channel.
- **Large messages do not hold up small calls.** A frame over the interleaving threshold (64 KB by default) is sent as chunks, and the send loop puts frames of other channels between them. A call on one channel does not wait for a large message on another channel to finish; the receiver joins the chunks back into one message. Frames of one channel always keep their order (section 24).
- **Small frames travel together.** When several frames wait in the send queue, the send loop packs them into one WebSocket message: one write and one read instead of one per frame. Requests and answers of any channel share a batch. A batch is sent once it holds `BatchSize` bytes (32 KB by default), and a frame over a quarter of that (8 KB) goes in a message of its own.
- **Streams have a link of their own.** With `StreamLink` on (the default), each client link gets a second WebSocket for streams, joined with a one-time token and no second login. Stream items then never queue in front of calls: calls on the main link keep their latency while a stream runs at full speed. Unix socket and in-memory links carry streams on their one link.
- **A link can spread over several sockets.** Each socket's loops run one send and one receive at a time, so one socket tops out at a few GB/s. A link can join more: `CallLinks` WebSockets for calls and `StreamLinks` stream links, all with the link's one-time token. A new channel takes the call socket with the least traffic at that moment and keeps it, so a channel's order holds; the streams of a channel take the least busy stream link. 1-1 (the default) fits apps and browsers; 4-4 or 4-8 fit busy pairs of servers (section 4.3).
- **Proxy nodes relay channels.** A client opens a channel to a worker through a proxy node. The node gives the channel a new id on its link to the worker and passes each frame on without deserializing it; answers come back the same way. Each hop keeps its own TLS, encryption and compression (section 15).
- **The mesh finds agents and paths.** When an agent joins, its record spreads hop by hop as announces, so other agents learn about it without a link to it. A call by call sign takes a direct link when there is one, dials one when the agent advertises an address, and otherwise goes as a route through a hub, which relays the frames as they are. When an agent leaves, a withdrawal spreads the same way (section 16).
- **Browsers reach any agent through a gateway.** A Blazor app is an ordinary client of a gateway agent. It opens a channel to a route such as `@agent1/algo-7`, and every agent on the way, down to the child process at the end, relays the frames without deserializing them. The call goes out once, and the worker's progress events come straight back to the browser, in order (sections 16.8 and 16.9).

---

## Case studies

### Trading desk

A foreign exchange dealing floor built from WebSocketLite alone: traders sign in from the browser, watch live prices, place orders that dealing desks fill in the back end, see their execution reports survive restarts, and talk to each other on a floor chat. It is the [TradingDesk](https://github.com/WebSocketLite/WebSocketLite.Samples/tree/main/DotNet/Source/TradingDesk) sample of the [WebSocketLite.Samples](https://github.com/WebSocketLite/WebSocketLite.Samples) repository, and it runs on one machine with one command:

```powershell
git clone https://github.com/WebSocketLite/WebSocketLite.Samples.git
cd WebSocketLite.Samples/DotNet/Source/TradingDesk/WebSocketLite.Examples.TradingDesk.Launcher; dotnet run
```

The first start makes a certificate for localhost and prints the command that lets your system trust it. Run that once, then open https://localhost:7443 in up to three browser windows and sign in as `alice` / `alice-demo`, `bob` / `bob-demo` or `carol` / `carol-demo`. The app is there twice, in Blazor and in plain JavaScript and CSS, from the same gateway: the link **JavaScript version** in the header changes to the other one, and the trader stays signed in.

#### Architecture

![Trading desk: nodes, roles and links](images/tradingdesk/architecture.svg)

Three zones, two boundaries. Browsers are untrusted and reach only the gateway, over TLS. Behind the gateway, every node is a mesh agent on a trusted network, linked by plain WebSockets: no TLS, no link encryption and no compression on those hops, except for the methods that ask for them. Arrows point from the side that dials to the side that listens.

| Node | Process, port | Mesh role and networks | What it does |
|---|---|---|---|
| Trader app | Blazor WebAssembly, one per tab | Child agent `gateway/<account>` | Login, desk and account pages; the floor chat docked on every page. One `RpcClient` per tab, made at sign-in. Hosts `ITrader`, so other traders can send it private messages. |
| Gateway | ASP.NET, https 7443 (page), wss 7444 (links) | `gateway`; backend + market; `ClientNetworks: market`; DirectLinks off | Serves the app and takes its WebSocket (`RegisterClientAsync`). Hosts `DeskService` (sign-in, tokens, orders onto the queue, report streams) and `FloorService` (the mesh group `floor`, presence per trader, chat, notices). Checks each channel's token once. |
| Hub | 9300 | `hub`; backend + market | Hosts nothing. Every agent dials it; it relays routed channels and the mesh gossip. |
| Orders | 9301 | `orders`; backend | The durable queues `orders` (3 attempts, 1 s apart, TTL 10 minutes) and `orders.dead`, and the execution journal: FIX-style reports with a sequence number per account, fsynced, replayed from any number. Puts every fill on the tape. |
| MarketData | 9302 | `marketdata`; backend + market | A simulated market: 12 instruments, a tick every 250 ms, quotes that widen with size. Browsers reach it as `@marketdata` through the gateway and the hub; desks dial it directly. |
| Db | 9303 | `db`; backend | SQLite: trader accounts (salted PBKDF2-SHA256, last login, lockout after five wrong passwords) and every fill (`ITradeStore.Save`). |
| Desk | no listener; one process | `desk1`, `desk2`, `desk3`; role `execution`; backend | Three dealing desks that compete for the `orders` queue, two orders at a time each. Desk *n* fills an order in *n* legs, each at a firm quote, journals each fill on the orders node and saves it in the db, then acknowledges the order. |
| Launcher | console | | Builds and starts every node in order, prefixes each line with its node, stops them all on Ctrl+C. |

The network split is the security model of the back end: orders, db and the desks are only in `backend`, so no browser can route to them; market data and the apps are also in `market`, the only network the gateway lets browsers route in. The apps reach the queue, the journal and the accounts only through the gateway's own methods.

#### Configuration

Every process reads one file, `TradingDesk.json`, and starts the endpoint of its name, so the whole topology is in one place. It holds only what differs from the library's defaults:

```json
"Rpc": {
  "Contracts": [ "WebSocketLite.Examples.TradingDesk.Shared" ],
  "Defaults": {
    "UnixSocket": false,
    "Mesh": {
      "Keys": { "backend": "open", "market": "open" },
      "Seeds": [ { "Host": "localhost", "Port": 9300 } ]
    }
  },
  "Endpoints": {
    "gateway": {
      "UseEncryption": true,
      "Mesh": {
        "CallSign": "gateway", "Roles": [ "gateway" ],
        "Networks": { "backend": "open", "market": "open" },
        "ClientNetworks": [ "market" ],
        "DirectLinks": false,
        "Seeds": [ { "Host": "localhost", "Port": 9300 }, { "Host": "localhost", "Port": 9301 }, { "Host": "localhost", "Port": 9303 } ]
      }
    },
    "hub": { "Listen": { "Port": 9300 }, "Mesh": { "CallSign": "hub", "Roles": [ "hub" ], "Networks": { "backend": "open", "market": "open" } } },
    "orders": {
      "Listen": { "Port": 9301 },
      "Storage": { "Path": "storage" },
      "Queues": {
        "Declare": {
          "orders": { "MaxAttempts": 3, "RetryDelay": "1s", "DeadLetter": "orders.dead" },
          "orders.dead": { }
        }
      },
      "Mesh": { "CallSign": "orders", "Roles": [ "orders" ], "Networks": { "backend": "open" } }
    },
    "db": { "Listen": { "Port": 9303 }, "Mesh": { "CallSign": "db", "Roles": [ "db" ], "Networks": { "backend": "open" } } },
    "marketdata": { "Listen": { "Port": 9302 }, "Mesh": { "CallSign": "marketdata", "Roles": [ "marketdata" ], "Networks": { "backend": "open", "market": "open" } } },
    "desk": { "Mesh": { "Roles": [ "execution" ], "Networks": { "backend": "open" } } }
  }
}
```

The keys are `open` to keep the example short; a real deployment issues Ed25519 membership certificates with `wsl-tools` (section 16.2). The browser app's own `wwwroot/appsettings.json` holds only the address to dial. Encryption and compression are chosen per method in the contracts, not per link:

```csharp
[RpcService]
public interface IDesk
{
    [RpcMethod(RpcMethodFlags.RequireEncryption)]
    Task<SignInResult> SignIn(string user, [StringFormatterText(mask: true)] string password);   // masked in the message log

    [RpcMethod(RpcMethodFlags.RequireEncryption)]
    Task<OrderAck> PlaceOrder(NewOrder order);   // the account comes from the channel, never from the browser

    [RpcMethod(RpcMethodFlags.RequireCompression)]
    IAsyncEnumerable<ExecutionReport> Reports(long afterSeq);
}
```

#### What it does

![The desk: prices, order ticket, execution reports, the tape and the floor chat](images/tradingdesk/desk.png)

- **Login.** The gateway asks the db node to verify the password (`IAccounts.Verify`, encrypted on its plain hop because the method is `RequireEncryption`) and answers with a signed token valid 8 hours, kept in sessionStorage, so a reload signs in again and every tab can be another trader.
- **Prices.** The price ladder is a server stream (`IAsyncEnumerable<PriceTick>`) from the market data node through the route `@marketdata`; a quote is a call on the same route.
- **Orders.** Buy and Sell publish to the durable queue `orders`, confirmed once on disk. A desk takes it, fills it in legs at firm quotes, journals and saves each fill and acknowledges the order. An order over 1,000,000 is refused by every desk, three times, then goes to `orders.dead`, which the orders node turns into a Rejected report and a notice.
- **Execution reports.** Each fill is a report with a sequence number per account. The app reads `Reports(afterSeq)` from the last number it showed, so after a restart of the browser, the gateway or the orders node the stream reopens where it stopped; reports that came in while the app was closed are marked "new while away".
- **The tape.** The orders node puts every fill on the floor's tape with one send to the mesh group `floor`; it reaches every app on the gateway.
- **Floor chat and presence.** Chat goes to the group; the gateway counts each trader's tabs from the group's membership events and tells the floor when a trader signs in, signs out, loses the connection or comes back. Private messages go app to app through `@gateway/<account>`.

![Floor chat and a sign-in pop-up](images/tradingdesk/floor.png)

The account page shows the sign-in, the token's expiry, the app's call sign and the traders on the floor; the chat comes with the trader to every page. The Architecture and Features links in the top bar open the diagram above and the table below inside the app.

![Account page](images/tradingdesk/account.png)

![Login page](images/tradingdesk/login.png)

Things to try: stop the desks, place orders (they wait in the queue), restart the orders node, start the desks again and watch the fills arrive. Restart the gateway: the apps reconnect, join the floor again and their report streams resume. Stop one desk process while it holds orders: the other desks get them.

#### WebSocketLite features used

| Area | Feature | Where the trading desk uses it |
|---|---|---|
| Contracts and calls | Services from interfaces, generated proxies and bases | `IDesk`, `IFloor`, `IMarketData`, `IExecutions`, `IAccounts`, `ITradeStore`, `ITrader` in one Shared project, used by every node and the app |
| | Contract layout from the host | Nodes list the Shared assembly in `Rpc:Contracts`; the browser app gets the layout from the gateway in the handshake |
| | Two-way and one-way calls | SignIn, PlaceOrder, Quote, Verify, Record, Save are calls; the floor's Join, Leave and Say are one-way |
| | Server streams with flow control | Market data `Ticks`; the execution reports (`Replay` on the orders node, passed through by the gateway's `Reports`) |
| | Services hosted by a client | The app hosts `ITrader`; other traders' private messages reach it |
| Mesh | Mesh agents, call signs, roles | All back-end nodes; they find each other by call sign (`GetProxyAsync<TradeStoreProxy>("db")`, `WaitForAgentAsync("db")`) |
| | Routed channels | The app reaches `@marketdata` through the gateway and the hub; relays pass the bytes on without deserializing them |
| | Direct links | Desks dial the market data and db nodes directly; the gateway stays on the hub |
| | Networks | `backend` for every agent, `market` for what browsers may reach |
| | Child agents | Each signed-in app is `gateway/<account>` |
| Groups | Group sends, serialized once | The floor: chat, presence pop-ups, notices to every tab of one trader (`Groups.User`) |
| | Mesh groups | The orders node prints every fill to `floor` with one send; the apps on the gateway receive it |
| | Membership events and follow | The gateway counts tabs from `RpcGroup.Changed`; members come back with their channels after a lost link |
| Queues | Durable queues with confirms, retries and dead letters | `orders` and `orders.dead`, declared in `TradingDesk.json`; three desks as competing consumers |
| | Queues by call sign | The gateway and the desks open the queue as `("orders", "orders")` |
| Security | TLS outside, plain inside | Browsers over HTTPS; every back-end hop a plain WebSocket |
| | Encryption per method | SignIn, PlaceOrder, Whisper and Verify are encrypted on every hop, the plain ones too |
| | Authorization per channel | The token is checked on the first call of each channel and the trader set as the channel's user |
| Compression | Compression per method | Instruments and the report streams are compressed with zstd on the plain hops too |
| Hosting | ASP.NET hosting | The gateway serves the Blazor app and accepts its WebSockets |
| | Blazor WebAssembly | The whole trader app, with managed XChaCha20 in the browser |
| | Reconnect and restore | Apps after a gateway restart, desks after an orders restart, every node after the hub comes back |
| Operations | One configuration file | `TradingDesk.json` for all processes |
| | Message log per method level | `--debug` logs every request and response each node sends and receives, passwords masked |

#### The same desk from third-party parts

For comparison, here is how the same functionality is usually assembled from common products: SignalR for the browser link, YARP as the edge router, gRPC between services, RabbitMQ for the queue and the reports, Redis as the SignalR backplane and for presence, PostgreSQL for the accounts and the execution history, and Consul (or Kubernetes with a service mesh) for discovery and mTLS.

![The same trading desk from third-party parts](images/tradingdesk/third-party.svg)

| Concern | WebSocketLite | Third-party stack |
|---|---|---|
| Browser link | One WebSocket per tab (plus one for streams) carrying every service as channels | Two SignalR connections (desk hub, market hub through YARP), handlers registered by method name |
| Service to service | The same contracts and links, by call sign | gRPC with `.proto` files, addresses from Consul |
| Browser to a back-end service | A route, `@marketdata`, relayed by the gateway and the hub, limited by mesh networks | A YARP route per service and path, kept in step with Consul |
| Contracts | One C# interface per service, generated code on both sides | Hub interfaces, `.proto` files, AMQP message classes and routing keys, the SQL schema |
| Durable queue, retries, dead letters | `RpcDurableQueue<T>` on the orders node, declared in configuration | RabbitMQ quorum queue with a delivery limit and a dead-letter exchange; retry delays through a TTL queue or a plugin |
| Execution reports and replay | Journal with a sequence per account; a stream that resumes from a number | SQL table with a locked counter per account, an outbox so a report is not lost between commit and publish, an outbox relay, a reports exchange, a consumer per gateway |
| Groups and presence | Mesh groups with membership events; members follow their channels after a reconnect | SignalR groups over the Redis backplane; presence kept in Redis by app code; groups rejoined by the app after a reconnect |
| Peer to peer | Child agents: `@gateway/<account>` | `Clients.User(...)` through the backplane |
| Discovery and membership | Mesh gossip, networks and certificates, no central registry | Consul catalog and health checks, intentions for who may call whom |
| Encryption | TLS at the edge; per method on any hop (`RequireEncryption`) | TLS at the edge; mTLS on every internal link (sidecars) or none; no per-method choice |
| Compression | Per method (`RequireCompression`), zstd | permessage-deflate on the browser socket, gzip on gRPC; per connection, not per method |
| Reconnect | Channels, streams and group memberships restored by the library | `WithAutomaticReconnect`, then app code rejoins groups and restarts streams |
| What to run | 6 programs of your own, one configuration file | 3 programs of your own plus Redis, RabbitMQ (3 nodes for quorum queues), PostgreSQL and Consul (plus sidecars); 5 protocols, 5 client libraries, each with its own configuration, security, backups and upgrades |

**Where the third-party stack is the better choice:** mobile clients and languages other than .NET, Java, Python and JavaScript; a team that already runs RabbitMQ, Redis, PostgreSQL or Kubernetes and has the tooling and on-call knowledge for them; managed services (Azure SignalR Service, hosted RabbitMQ and PostgreSQL) instead of servers you run; very large history kept in a database with ad-hoc queries and reporting; independent scaling and replacement of each part by different teams. **Where WebSocketLite is the better choice:** .NET services and Blazor apps that call each other a lot, where one library, one set of contracts and one configuration file replace five products and there is far less to install and operate.

---

## Contents

1. [Contract projects and code generation](#1-contract-projects-and-code-generation)
2. [Defining services](#2-defining-services)
3. [Hosting a server](#3-hosting-a-server)
4. [Clients](#4-clients)
5. [Calling in both directions, events, auth tokens](#5-calling-in-both-directions-events-auth-tokens), [groups](#51-groups-one-call-to-many-channels), [mesh groups](#52-mesh-groups-group-calls-failover-and-queries)
6. [Durable queues: `RpcDurableQueue<T>`](#6-durable-queues-rpcdurablequeuet), [durable streams: `RpcDurableStream<T>`](#61-durable-streams-rpcdurablestreamt), [service calls through a stream: `RpcDurableStream`](#62-service-calls-through-a-stream-rpcdurablestream)
7. [Contract registration (servers)](#7-contract-registration-servers)
8. [Security: TLS, encryption, pre-shared key](#8-security-tls-encryption-pre-shared-key)
9. [Compression](#9-compression)
10. [Method and service flags](#10-method-and-service-flags)
11. [Large payloads: Blobs](#11-large-payloads-blobs)
12. [Blazor WebAssembly](#12-blazor-webassembly), [JavaScript and TypeScript](#121-javascript-and-typescript)
13. [Loopback (same process)](#13-loopback-same-process)
14. [Unix domain sockets (same machine)](#14-unix-domain-sockets-same-machine)
15. [Forwarding (proxy nodes)](#15-forwarding-proxy-nodes)
16. [Mesh: networks, roles and call signs](#16-mesh-networks-roles-and-call-signs)
17. [Packages](#17-packages): [.NET](#171-packages-net), [Java](#172-packages-java), [Python](#173-packages-python), [JavaScript and TypeScript](#174-packages-javascript-and-typescript)
18. [Quick start](#18-quick-start)
19. [Setup checklist for a new project](#19-setup-checklist-for-a-new-project)
20. [Configuration reference](#20-configuration-reference)
21. [Events reference](#21-events-reference)
22. [Errors and exceptions](#22-errors-and-exceptions)
23. [Dependencies and building](#23-dependencies-and-building)
24. [Large messages, interleaving and batching](#24-large-messages-interleaving-and-batching)
25. [Wire format and limits](#25-wire-format-and-limits)
26. [Performance by workload](#26-performance-by-workload)
27. [Recommendations](#27-recommendations)

---

## 1. Contract projects and code generation

Put the `[RpcService]` interfaces and the DTOs they use in a class library that both server and client reference, together with a serializer package ([section 1.1](#11-serializers)).

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="WebSocketLite" Version="22.4.0" />
    <PackageReference Include="WebSocketLite.CodeGen" Version="22.4.0" PrivateAssets="all" />
    <PackageReference Include="WebSocketLite.MemoryPack" Version="22.4.0" />
  </ItemGroup>
</Project>
```

All WebSocketLite packages of an app carry the same version. Version 22 speaks wire protocol 22. A peer on another protocol version is refused in the handshake, so update servers and clients to 22 together.

(Inside this repository the generator is referenced as `<ProjectReference Include="..\WebSocketLite.CodeGen\WebSocketLite.CodeGen.csproj" OutputItemType="Analyzer" ReferenceOutputAssembly="false" />`.)

What the generator does:
- It writes `<Interface>.g.cs` **next to the source file** (MemoryPack's generator needs real files). Check these files in.
- When a `.g.cs` file changes, that build fails once with **WSL001** ("... was out of date and has been regenerated. Build again."). Build again.
- It checks `[RpcInclude]` / `[RpcExclude]` and generated names at build time (WSL002 to WSL007, see [section 2.1](#21-inherited-members-inherited-rpcinclude-rpcexclude)).
- It numbers the methods: services in full-name order, then their methods in name order, from 0. Each proxy lists its codes in a nested enum, `XxxProxy.Methods` (for example `OrdersProxy.Methods.Count`), for reference and logs. A method's request gets type id 2 * code and its response 2 * code + 1, inside the assembly's range (see [section 7](#7-contract-registration-servers)). There is no id file to keep: the same sources give the same ids on every machine. Adding, removing or renaming a method can renumber others, which is fine because both sides must be built from the same contracts anyway (the handshake compares them and refuses a mismatch).
- It gives the generated request, response and event types the attributes of the serializers the project references, and an id table with a `Visit` method that hands each contract type to the serializer without reflection.
- DTOs used as parameters or results must be serializable by the chosen serializer: `[MemoryPackable] partial` for MemoryPack, `[MessagePackObject]` with `[Key(n)]` for MessagePack, `[LitePackable]` for LitePack (several on one type are fine), or types the serializer handles natively (primitives, strings, arrays, lists, dictionaries, `DateTime`, `Guid`, `decimal`, tuples...).

### 1.1 Serializers

WebSocketLite has no serializer of its own for your types: its own messages (handshake, pings, channel and mesh control) use a small built-in format, and services' requests, responses and stream items go through a serializer package. Reference one in the contract project:

| Package | Name | Wire id | Good for |
|---|---|---|---|
| `WebSocketLite.MemoryPack` | `MemoryPack` | 1 | .NET to .NET, the fastest; the default when several are referenced |
| `WebSocketLite.MessagePack` | `MessagePack` | 2 | Smaller messages for lists of DTOs, version tolerance, other languages |
| `WebSocketLite.LitePack` | `LitePack` | 3 | Java and Python peers ([section 1.2](#12-java-and-python)), version tolerance |

How a link picks one:
- The **host** decides, like the other link settings: `RpcConnectionOptions.Serializer` (`"Serializer": "MessagePack"` in a server endpoint or under `Defaults`). Empty (the default) means the only serializer the process has, or `MemoryPack` when it has several; a Java or Python client that asks for another one the host has gets that. `RpcConnectionOptions.DefaultSerializer` sets the default for the whole process.
- The name goes to the client in the handshake. A client that lacks it refuses the link with `RpcConnectionRejectedException` ("reference WebSocketLite.MessagePack").
- A host with no serializer at all fails at startup and says which package to reference.
- Packages are found by assembly name, like the Kestrel listener: referencing one is enough. Every message carries its serializer's id, so a receiver (or a relay between links with different serializers) always knows how to read it.

Writing your own: derive from `RpcSerializer` (`Name`, an `Id` from 4 to 15, `CreateCodec<T>()` returning an `RpcCodec<T>` with `Write(IBufferWriter<byte>, in T)` and `Read(ReadOnlySpan<byte>)`), then call `RpcSerializers.Register(new MySerializer())` at startup or put `[assembly: RpcSerializerProvider(typeof(MySerializer))]` on its assembly and call `RpcSerializers.RegisterFrom(assembly)`. Codecs are created once per type and link layout; contract ids do not change with the serializer.

`RpcBlobTicket` carries no serializer attributes: both packages register a formatter for it, and the generator marks generated members of that type `[MemoryPackAllowSerialize]`. In a DTO of your own, mark an `RpcBlobTicket` member `[MemoryPackAllowSerialize]` for MemoryPack.

### 1.2 Java and Python

Java 21 and Python 3.11 have clients, servers and mesh agents of their own. They speak wire protocol 22 to .NET and to each other, so the three can be mixed in any way. The C# contract stays the only source: WebSocketLite.CodeGen writes the proxies, service bases and records for them.

```xml
<PropertyGroup>
  <WslForeignOutput>$(MSBuildProjectDirectory)/obj/foreign</WslForeignOutput>   <!-- a full path: java/ and python/ are made in it -->
</PropertyGroup>
<ItemGroup>
  <PackageReference Include="WebSocketLite.LitePack" Version="22.4.0" />
</ItemGroup>
```

```csharp
[LitePackable]
public sealed record Quote(string Symbol, double Bid, double? Ask);

[RpcService]
public interface IQuotes
{
    Quote GetQuote(string symbol);
    IAsyncEnumerable<Quote> Live(string symbol);
}
```

```java
try (var client = new RpcClient(URI.create("ws://localhost:5000/ws"), "java-1", new RpcClient.Options()).connect()) {
    var quotes = QuotesProxy.open(client);
    Quote quote = quotes.getQuoteAsync("MSFT").join();
    for (Quote next : quotes.liveAsync("MSFT")) { System.out.println(next); }
}
```

```python
async with RpcClient("ws://localhost:5000/ws", "python-1") as client:
    quotes = await QuotesProxy.open(client)
    quote = await quotes.get_quote_async("MSFT")
    async for quote in quotes.live_async("MSFT"):
        print(quote)
```

How to install the libraries: [Packages: Java](#172-packages-java), [Packages: Python](#173-packages-python). The generated code needs only `websocketlite-contracts` of its language, so it can be a package of its own that clients and servers share.

What they have, as client and as server unless it says otherwise:

| | Java and Python |
|---|---|
| Serializers | LitePack (their default) and MessagePack. With `Serializer` unset, a .NET host that references WebSocketLite.LitePack uses it for them and MemoryPack for .NET clients. In a mesh that mixes .NET with Java or Python, set `"Serializer": "LitePack"` under `Defaults` of every .NET agent: a route can cross a link between two .NET agents, and what the last .NET agent writes there has to be readable for a Java or Python peer at the other end |
| Calls | Two-way, one-way, events, calls back over the same channel, raw `Blob` payloads, errors with code and message |
| Streams | As result and as parameters, both at once, paced by credit and by bytes as in .NET (large items: about half a megabyte unread); they go on after a lost link, and named sessions go on in a new process |
| Protection | TLS, or WSL encryption (`auto`, AES-GCM, XChaCha20) with the pre-shared key; flags per method |
| Compression | zstd and Brotli, from 1,024 bytes on, with the level of the host. A server uses Brotli for methods with `RequireCompression` when it names no provider; with browsers behind it, name zstd (`requiredCompression("zstd")`, `required_compression="zstd"`) |
| Sockets per link | `CallLinks` and `StreamLinks`, as in [section 4.3](#43-several-sockets-per-link-calllinks-streamlinks) |
| Large messages | Sent in pieces between the small ones of other channels, by the `InterleavingThreshold` of the host |
| Large payloads | `Blob` payloads of 1 MB and more over HTTP, when the host has a `BlobPort` |
| Files | `RpcBlobTicket` for one upload or download over HTTP, made and used, on the server's own port or its `BlobPort` |
| Within a process | A client and a server of one Java or Python process are linked in memory: objects go by reference, with no socket, serializing, compression or encryption. In Python both have to run on the same event loop |
| On one machine | A Unix socket instead of a WebSocket, between any two of the three languages |
| Durable queues and streams | Hosted and used, with the files of .NET. Publishes, appends and acknowledgements made close together go in one message: publish, consume, append, read, live reads, history by date; they go on after a lost link |
| Streams that carry services | Hosted and used: replay and live, notifications, actions given out or claimed, what is stored only, days (`DayStart`), a client's own record of what was delivered |
| Forwarding | A server passes channels on to the workers behind it (`Forward`), and a worker dials it |
| Groups | Named, all, user, rule, except, union and intersection; one-way calls and calls with answers; local and across a mesh |
| Mesh | An agent with certificates, roles, metadata, routing, direct links, child agents and pings; `"@callsign"` routes for clients |
| Contract ids | An assembly gets 100 ids, the default of `Rpc:Contracts` in .NET. When .NET agents name another size or several assemblies, give a Java or Python agent the same list (`contracts`) |
| Tokens | A token per channel (`channel().token(...)`, `channel.token`), checked on the other side, as `AuthToken` in .NET |
| Connecting | One address or several, with the modes of `ConnectionMode` (one attempt, wait for the server, go on in the background), and events for connected, reconnected and disconnected with the reason |
| Reconnect | As in .NET: the client dials again after 100 ms at first, opens its channels, and calls made meanwhile wait for the link; proxies stay usable. It checks the link at the `PingInterval` of the host, and one that gives no answer ends after the `RequestTimeout` |
| Clients with services | A client can have services that the server calls, be an agent of a mesh, and listen, so that a server dials it |
| Server | `handshakeValidator` / `handshake_validator` refuses a client with a reason; events for clients that come and go; the link settings of [section 20](#20-configuration-reference) (compression level, interleaving, batch size, ping and reconnect interval and the others), in code |
| Message log | Each message with its times at the level of its method (`LogLevel`): the loggers `io.github.websocketlite.messages` and `websocketlite.messages` |

Not there: MemoryPack and schedulers. A .NET host with a serializer, compression or encryption of your own refuses them. Contract types they cannot have are reported at build time (WSL010) and left out.

Agents of a mesh that pass on each other's messages, servers that forward, and servers that dial each other need the same contract list in the same order: give a Java or Python server the list of `Rpc:Contracts` with `contracts`.

One setting is outside the library: the JDK gives a client's connection on Windows a small send buffer. For a high rate over a long way, start a Java client with `-Djdk.httpclient.sendbufsize=4194304`, which is what .NET and Python use. That client also tries only the first address of a host name, where .NET and Python try the others too.

**LitePack.** A record is its length, the number of its fields, one bit per nullable field and then the fields in constructor order, in little endian. So null costs one bit, and fields can be appended: older readers pass over them, newer ones take the default. Do not reorder fields, change their type or make them nullable: the handshake compares names and ids, not fields. `[LitePackCompact]` on an `int`, a `long` or an array of them writes varints.

---

## 2. Defining services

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
    byte[] Sign(byte[] data);                   // per-method flags, see section 10

    [RpcMethod(ignore: true)]
    void LocalOnly();                           // not part of the contract
}
```

`[RpcService(RpcGenerationMode.MarkedMethods)]` generates only the methods that carry `[RpcMethod(...)]`. The default, `AllMethods`, generates every method except those with `[RpcMethod(ignore: true)]`.

**Generated for `IOrders`:**

| Type | Use |
|---|---|
| `IOrdersRemote` | The narrow view of the service: `MAsync` and `MOneWay` for exactly the methods the service includes (see [4.1](#21-inherited-members-inherited-rpcinclude-rpcexclude)). `OrdersProxy` implements it. Write code that only calls the service against it, and mock it in tests: `IOrdersRemote orders = await client.GetProxyAsync<OrdersProxy>();` |
| `OrdersProxy` | The client side of a channel. For each method `M`: `Task<T> MAsync(...)` (or `Task MAsync(...)`), `void MOneWay(...)` (fire and forget, no answer, ordered with other one-way calls on the channel) and `event MDelegate MReceived` (raised when the **other side** calls `M` on this channel, see [section 5](#5-calling-in-both-directions-events-auth-tokens)). Disposable: `Dispose()` releases the channel |
| `OrdersBase` | The service. Derive from it and override either `M(OrdersProxy sender, MRequest request, CancellationToken ct)` (sync) or `MAsync(...)` returning `Task`/`Task<T>` (return `null` from the async one to fall back to the sync one). Constructor: `base(IRpcEndpoint endpoint)`, which is an `RpcServer` or an `RpcClient`. Also `Channels` (the proxies peers opened to this service), `OnPeerConnected`, `OnPeerDisconnected`, `OnChannelAdded`, `OnChannelRemoved`, `Endpoint` |
| `MRequest`, `MResponse` | Serializable types: parameters as public fields named after the parameters (capitalized: `request.Id`), the result as `response.Result` (tuple and record results by element name) |
| `MEventArgs`, `MDelegate` | The arguments of `MReceived`: `Sender`, `Request`, `Response` (set it to answer), `CancellationToken` |
| With `[RpcService(Groups = true)]` | `OrdersBase.Groups`, group overloads `MOneWay(RpcGroupTarget group, ...)` on `OrdersBase`, `IOrdersBroadcast` and `OrdersGroupTarget`: see [7.1](#51-groups-one-call-to-many-channels) |

Inside a handler, `sender` is the channel the call came in on: `sender.Peer` is the calling connection (call it back, see section 5), and `sender.AuthToken` is the token it sent.

A handler that throws makes the caller's call fail with `RpcResponseException` (the message is in `ex.Response.ErrorMessage`).

**Descriptive parameters in logs:** attributes such as `[StringFormatterText(mask: true)]` or `[StringFormatterN2]` on parameters and `[return: ...]` decide how the generated `ToString()` of requests and responses prints each value in the RPC debug log, see [4.3](#23-descriptive-parameters-in-rpc-logs).

**Names:** the generated types are named after the method (`Async` suffix dropped) in the interface's namespace, so two methods that end up with the same name in one namespace clash: overloads, `Get` and `GetAsync`, or two services in one namespace that both have (or both inherit) `GetQuotes`. The generator reports **WSL006** and skips the second one. Rename one, move one service to its own namespace, or leave one out with `[RpcExclude]`.

### 2.1 Inherited members: `Inherited`, `[RpcInclude]`, `[RpcExclude]`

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

**Ids.** Included members get method codes like own ones (`XxxProxy.Methods`, see [section 1](#1-contract-projects-and-code-generation)). Including or excluding a member can renumber others; both sides must be built from the same contracts, and the handshake refuses a mismatch.

**Build-time checks:**

| Id | Severity | When |
|---|---|---|
| WSL002 | Error | `[RpcInclude]`/`[RpcExclude]` names a type that is not a base interface of the service |
| WSL003 | Error | A name that the base (and its bases) does not have; use `nameof(...)` to catch typos early |
| WSL004 | Warning | A member is named in a service-level `[RpcInclude]` and also excluded, or carries both `[RpcInclude]` and `[RpcExclude]`: the exclude wins |
| WSL005 | Warning | An `[RpcInclude]` ends up including nothing, because everything it selects is excluded |
| WSL006 | Error | Two methods would generate the same type names in one namespace (see **Names** above) |
| WSL007 | Error | The wrong form for the place: arguments on a method-level attribute, or none on a service-level one |

### 2.2 Streams: `IAsyncEnumerable<T>` and `ChannelReader<T>`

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
| Flow control | Credit based: a producer sends at most `StreamWindow` items (default 256, section 20.4) ahead of what the consumer has read; the consumer gives credit back every half window. Large items are also paced by bytes: with items over 2 KB the producer keeps about 512 KB unacknowledged (fewer items in flight, sized to the running average), tells the consumer, and the consumer credits every half of that, so a link with a large socket buffer never holds megabytes of one stream. A slow consumer holds the producer (its `MoveNextAsync` / `ReadAsync` waits), nothing piles up in memory, and the producer does not pull items from its source while it has no credit |
| Ordering | Items arrive in order. Several streams and calls on one channel and on other channels interleave without blocking each other; an item larger than `InterleavingThreshold` is chunked like any message (section 24) |
| End and errors | The consumer's loop ends when the producer completes. A producer that throws ends the consumer with `RpcResponseException` carrying the message. A stream result can be enumerated once |
| Cancellation | Breaking out of `await foreach`, cancelling the call's token or the `WithCancellation` token, or disposing the reader stops the producer: its token is cancelled and it is disposed. Cancelling the token of a call with stream parameters stops the producers and fails the call with `OperationCanceledException` |
| Link loss | A stream a client reads from a server waits for the link to come back and continues (below, `StreamResume`, 2 minutes by default). Every other stream on the link ends: the consumer gets `RpcResponseException` with `ErrorCode = LinkLost`, the producer's token is cancelled |
| Stream link | Streams get a WebSocket of their own next to the link (`StreamLink`, on by default, section 20.3): the client opens it right after the handshake when either side hosts a streaming service, to the same host and port (or the server's `StreamPort`), and joins it to the link with a one-time token and a proof of the link key, so there is no second login, key exchange or client in `server.Clients`. Stream items, credit and the calls that carry stream parameters go there; everything else stays on the link, so a busy stream never sits in front of small calls (not in WebSocketLite's queues, not in the socket buffers, not behind a TCP retransmit). A call with a stream result stays on the link in order with the channel's other calls; a call with stream parameters goes on the stream link ahead of its items, so it may overtake calls sent before it on the same channel. If the stream link drops, the link is closed too and its streams resume on the next one like after any link loss; if it can't be opened, streams stay on the link. Not used on loopback, Unix socket or forwarded channels (a relay passes their items on its own links). `StreamLinks` gives a link more than one stream link (section 4.3) |
| Timeouts | A streaming call is not subject to `RequestTimeout`: it lasts as long as its streams |
| Security and compression | Items follow the method's flags like any message (section 10): `RequireEncryption` items are always encrypted and refused if they arrive in plaintext |
| Loopback | On an in-memory link (section 13) the consumer pulls straight from the producer's enumerator or reader, by reference: no serialization and no credit frames. With `LoopbackDetection.Disabled` items are serialized and credited as on a socket |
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
| The store | Per stream of a session: its id (a Guid made on first use), the number of items committed and, for a stream this side produces, a journal of the items sent and not committed yet (`IRpcStreamJournal`). In `RpcStreamSession.Store` or `RpcStreamSession.DefaultStore`; the server's own in `RpcServer.StreamSessions` (default `RpcStreamSession.DefaultStore`). Default: `RpcFileStreamSessionStore`, one file for all session records (streams/sessions.wsl in the storage folder, `Rpc:Storage:Path`, section 20.2; default LocalApplicationData/WebSocketLite/&lt;entry assembly&gt;) of fixed 128-byte slots (`SessionSlots`, 4096 by default, about 512 KB; a deleted or expired name's slot is reused), mapped into memory: a commit is one 8-byte write at the session's own position in the page cache (it survives a crash of the process at once; the client's heartbeat flushes it to disk). Journals: one file per producing stream (journals/&lt;id&gt;.wslj), plain positional writes to the page cache (no fsync: a crash of the process loses nothing, a power cut may), trimmed as the consumer commits. Slots are cache-line aligned; one process opens the file at a time, so give a second instance of the same app its own directory. In Blazor WebAssembly `AddWebSocketLiteBlazor` installs the browser store: ids and counts in localStorage (a commit is an 8-byte write into a pinned array that JavaScript flushes once per turn of the event loop), journals in IndexedDB, loaded before the client connects, so a reloaded tab continues its sessions like a restarted desktop process. `RpcMemoryStreamSessionStore` keeps them in memory. Cleanup: a session not opened or closed for `SessionTimeout` (default 3 days) is deleted with its journal, and so is a journal no session refers to; open sessions and journals are never touched (section 20.2). Your own store: `IRpcStreamSessionStore` (`Open`, `Delete`, `OpenJournal`, `ReadyAsync`, `Cleanup`) |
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

### 2.3 Descriptive parameters in RPC logs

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

With `WebSocketLite.Transport.RpcTransport` at `Debug`, every node logs what it sends and what it receives (pings only at `Trace`), so the caller logs the request it sent and the response it got, and the handler's side the request it got and the response it sent:

```
TwoWay request sent to desk-1/3 (#): Type: PlaceOrderRequest; Symbol: MSFT; Quantity: 1,500; Limit: (Market); Pin: (***); Document: 48,213 byte(s); SentAt: 2026-12-05 14:03:27.415
TwoWay request received from client-7/3 (#): Type: PlaceOrderRequest; Symbol: MSFT; Quantity: 1,500; Limit: (Market); Pin: (***); Document: 48,213 byte(s); SentAt: 2026-12-05 14:03:27.415
TwoWay response sent to client-7/3 (#): Type: PlaceOrderResponse; Result: 1,234.50
TwoWay response received from desk-1/3 (#): Type: PlaceOrderResponse; Result: 1,234.50
```

A group send logs one `Group message sent to ...` line per member link; a relay passes frames on without reading them, so it logs nothing for them.

A method can log at another level: `[RpcMethod(LogLevel = LogLevel.Information)]` to see it in a production log, `LogLevel.Trace` for a chatty one (`[RpcService(LogLevel = ...)]` sets it for a whole service, a method's own level wins). The generator writes the level into the request and response types as a constant, so the check costs the same as before and nothing is looked up per message:

```csharp
[RpcMethod(LogLevel = LogLevel.Information)]
void SendMessage([StringFormatterText] string text);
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

- Requests and responses are logged at their method's level (`Debug` unless `LogLevel` says otherwise), pings at `Trace`, by the side that sends them and by the side that receives them (a group send once per member link; a relay logs nothing for the frames it passes on). `ToString()` runs only when that level is enabled, so the formatting costs nothing in production.
- A result made of several values (a tuple or a type with properties) takes one `[return: ...]` per value, in order; they are applied only when their number matches the number of values.
- Put a masking or counting formatter on anything secret or large: without one, a parameter is printed in full, and an array prints as its type name (`System.Byte[]`).
- `ToString()` is ordinary generated code: use it in your own logs too (`logger.LogInformation("{Request}", request)` in a handler).

---

## 3. Hosting a server

A server is an `RpcServer` (services, connections, settings). It can be hosted three ways.

### 3.1 `RpcServerHost`: the library listens itself (recommended)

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

With HttpListener on Windows, listening on all interfaces needs a URL reservation (`netsh http add urlacl url=http://+:8080/ws/ user=Everyone`) and its TLS needs a certificate bound with `netsh http add sslcert`.

**TLS on Kestrel:** set `"UseTls": true` (uses Kestrel's default certificate: the ASP.NET Core development certificate or `Kestrel:Certificates:Default`) or set `"CertificatePath"` to a `.pfx` (that alone turns TLS on), with `"CertificatePassword"` kept out of appsettings.json (user secrets, environment). Clients then dial with `"UseTls": true`.

**Plain HTTP requests** on the HttpListener host: pass an `IHttpRequestProcessor` (`Task<bool> ProcessRequestAsync(HttpListenerContext)`, return `true` when handled) as the last argument of `AddRpcServerHost`. Kestrel ignores it (with a warning) and answers other requests with 400. Blob transfer requests (`/ws/blob/...`) are always served, on both listeners.

`RpcServerHost` also does by itself what an ASP.NET app must do by hand: it enables loopback links for its port (section 13), opens its Unix socket (section 14), serves Blob transfers (section 11) and starts dialing the `Dial` addresses.

### 3.2 Your own ASP.NET Core app (Kestrel)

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

rpc.EnableLoopback(port);       // optional: in-process clients dialing this port link in memory (section 13)
rpc.EnableUnixSocket(port);     // optional: same-machine clients move to a Unix socket (section 14)
rpc.StartDialing();             // optional: dial the configured Dial addresses
```

Pass `transportEncrypted: true` when the socket came in over TLS: the link then skips WebSocketLite's own encryption instead of encrypting twice. You configure Kestrel's ports and certificates yourself. Clients dial `ws(s)://host:port/ws/`, the fixed path.

### 3.3 Several endpoints in one process

Each named endpoint under `Rpc:Endpoints` is its own server, client or host: `AddRpcServerHost("External", ...)`, `AddRpcServerHost("Internal", ...)`, `AddRpcClient("Upstream")`. See [section 15](#15-forwarding-proxy-nodes) for relaying between them.

### 3.4 Server API

| Member | Purpose |
|---|---|
| `Clients`, `Peers` | Connected peers (copy-on-write snapshots, safe to iterate) |
| `ClientConnected`, `ClientDisconnected`, `ClientStateChanged`, `PeerConnected`, `PeerDisconnected` | Connection events (section 21) |
| `HandshakeValidator` | `Func<RpcConnection, string?>`: return a reason to refuse a connection in the handshake, or null to accept (the connection's `Name`, `RemoteNodeId` are known) |
| `ForwardTarget`, `ForwardTo`, `RoutesProvider`, `GetRoutes(...)` | Forwarding (section 15) |
| `Blobs` | Blob transfer tickets (section 11) |
| `Options` | The server's `RpcOptions` |

---

## 4. Clients

### 4.1 Creating and connecting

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
| `Monitor` | One attempt now (returns `true`/`false`, never throws), then keeps retrying in the background, after 100 ms at first and at most `ReconnectInterval`; `Connected` fires when a link comes up |
| `Wait` | Doesn't return until a link is up (dialed by this client, or dialed in by its server when the client also `Listen`s) and the `Connected` handlers ran; retries after 100 ms at first and at most `ReconnectInterval` |

After the first link, the client **reconnects by itself** after any drop. Channels it opened are restored on the new link, event subscriptions included, and the same proxy objects stay valid. Calls in flight when the link drops fail (`InvalidOperationException` "transport disconnected"), since the server may have run them. Two-way calls and `GetProxyAsync` made while there is no link wait for the next one, in their order, and fail with a `TimeoutException` after `RequestTimeout`; one that timed out never runs later. One-way calls made then fail or, sent by a generated `OneWay` method, are dropped. The first attempt comes 100 ms after the loss, and each pause is twice the one before, up to `ReconnectInterval`. `DisconnectAsync()` closes the link and stops reconnecting; `DisposeAsync()` too.

**Connecting, then Connected.** A link is `ConnectionState.Connecting` from the moment its socket opens until its handshake was accepted and the client's channels were restored; only then is it `Connected` (`StateChanged(Connected)`, before `Connected` / `Reconnected`). So `Connected` always means usable. Calls, one-way requests and `GetProxyAsync` made while a link is `Connecting` are held, in the order they were made, and go out once it is usable, behind the handshake and the restored channels. That includes a link the server moves to its Unix socket (section 14): what was held goes out on the socket link. If the link fails before it is usable, the held two-way calls of a client that reconnects wait for the next link; all others fail with `InvalidOperationException` and can be retried. A server accepts nothing but the handshake on a link it has not accepted yet: any other request gets `RpcResponseException` with `ErrorCode = NotReady` (`ex.IsRetryable`) and is not acted on. On the server, an accepted link is `Connected` once its handshake is accepted.

With several `Dial` addresses, a client tries them in turn (failover).

`RpcClient.PingAsync(address, timeout)` (static) checks that a server answers, without connecting. `client.LastPingLatency` / `LastPingOnUtc` show the heartbeat.

**`RpcClientFactory`** (`services.AddRpcClientFactory()`, `provider.GetRpcClientFactory()`) caches one connected client per address: `await factory.GetClientAsync(new RpcAddress("host", 8080), "My Client", ConnectionMode.Connect)`.

### 4.2 Proxies (channels)

```csharp
GreeterProxy a = await client.GetProxyAsync<GreeterProxy>();                  // a new channel each call
GreeterProxy b = await client.GetProxyAsync<GreeterProxy>(authToken: token);  // carries an auth token (section 5)
GreeterProxy s = await client.GetSharedProxyAsync<GreeterProxy>();            // one shared channel per peer and type
WorkerProxy  w = await client.GetProxyAsync<WorkerProxy>("Worker-1");          // a routed channel (section 15)
a.Dispose();                                                                   // releases the channel on both sides
```

A channel is cheap: a 16-bit id on the link. Calls on one channel are ordered as sent for one-way calls and events; two-way calls run concurrently on the receiving side (each handler runs as soon as its request arrives; answers come back in any order and are matched by id). Use separate channels for independent streams of work. A link holds up to 960 two-way calls in flight at once (its table of pending calls starts at 32 slots and grows in blocks of 32 as needed); a call beyond that waits for one to finish, at most the request timeout, instead of failing.

`client.State` (`ConnectionState`), `client.IsLoopback`, `client.IsUnixSocket`, `client.HasHttpChannel` (Blob side channel in use) describe the current link.

### 4.3 Several sockets per link: `CallLinks`, `StreamLinks`

A link shares one handshake, one key exchange and one set of channels across its WebSockets. Each socket has independent send, receive and dispatch loops. More sockets can spread work across CPU cores when several channels are busy.

| Profile | `CallLinks` | `StreamLinks` | Sockets | Fits |
|---|--:|--:|--:|---|
| 1-0 | 1 | 0 | 1 | The fewest connections: calls and stream items share one socket. Unix socket and in-memory links always work this way |
| 1-1 (default) | 1 | 1 | 2 | Apps, services, Blazor: a stream runs at full speed next to the calls without adding to their latency (section 2.2) |
| 4-4 | 4 | 4 | 8 | Busy server-to-server pairs: many large calls or callbacks in flight, several streams |
| 4-8 | 4 | 8 | 12 | Servers that run many streams at once to one peer |

![Clients on 1-1 links to a hub; 4-4 links from the hub to three workers, 4-8 links from the workers to a data service](images/multi-link.svg)

Clients keep the default 1-1; the links between servers that carry the heavy traffic take 4-4 or 4-8. Each is still one link, with one handshake and one set of channels.

```jsonc
// appsettings.json: the client's endpoint
"Rpc": { "Endpoints": { "Pricer": { "Dial": [{ "Host": "pricer", "Port": 9000 }], "CallLinks": 4, "StreamLinks": 4 } } }
```

```csharp
var client = new RpcClient(new RpcOptions
{
    Name = "Desk",
    Dial = [new RpcAddress("pricer", 9000)],
    CallLinks = 4,      // WebSockets for calls
    StreamLinks = 4,    // WebSockets for streams (0: streams on the call sockets)
}, null, null);
await client.ConnectAsync(ConnectionMode.Wait);
Console.WriteLine($"{client.CallLinks} call sockets, {client.StreamLinks} stream links");   // what the host granted
```

- **Asked by the client, granted by the host.** The client asks in its handshake; the host grants each up to its `MaxLinks` (default 16, at most 64; set it to 1 to keep every client at one call socket). The client then joins the other sockets right after the handshake, before its channels are restored, each with the link's one-time token and a proof derived from the link key: no second login, no second key exchange. Each socket encrypts with its own key derived from the link key. `client.CallLinks` and `client.StreamLinks` (also on a server's `RpcConnection`) show what the link got.
- **New work goes where the traffic is lightest.** Each socket keeps a running send rate (bytes per 50 ms, averaged over the last few windows), the frames waiting in its send queue, and how many channels it was given a moment ago. A new channel goes on the call socket with the least of that, and each side picks for its own sends, so a busy socket is avoided in both directions. The first stream of a channel picks the least busy stream link the same way, and the channel's later streams follow it. A socket that went quiet is a candidate again within 200 ms. A channel never moves: its frames take one socket each way, so the order rules of section 4.2 hold as on one socket.
- **Use several channels.** One channel sends on one socket, so the spread comes from channels: give each worker, task or stream of work its own proxy (`GetProxyAsync`) rather than one shared proxy for all.
- **One link, one fate.** If any socket of a link drops, the link drops: the client reconnects and restores its channels and streams as after any dropped link (section 4.1, streams in section 2.2). A socket that fails to join leaves the link with fewer.
- **Where it does not apply.** Unix socket and in-memory links use one connection and have no socket limit to lift. A Blazor client can ask for more sockets, but WebAssembly in the browser runs on one thread, so more sockets add connections and no speed: keep 1-1 there. The HTTP side channel for Blobs (section 11.2) is unchanged.

Start with one socket for calls and one for streams. For a busy server pair, try four of each and measure throughput, CPU and tail latency under your own workload. Use separate channels so calls can spread across sockets.

```jsonc
// appsettings.json of a server that dials another server
"Rpc": { "Endpoints": { "Orders": { "Dial": [{ "Host": "orders", "Port": 9000 }], "CallLinks": 4, "StreamLinks": 4 } } }
```



### 4.4 Schedulers: heavy services on threads of their own (advanced)

Handlers normally start on the link's dispatch loop and continue on the .NET thread pool: a synchronous handler holds its link's dispatch loop until it returns, and an asynchronous one gives it back at its first `await`. That suits short handlers. A service that burns CPU (pricing, risk, compression of reports) should neither hold up the other calls of its link nor take every CPU from the transport's loops and the light services. A scheduler does both by configuration, with no change to the handler: a fixed set of threads of its own (the cap), optionally pinned to one CPU die (CPUs that share a level-3 cache) or to CPUs you list. It is optional and off by default. An asynchronous handler that limits itself with a `SemaphoreSlim` gets the same in code (see the measurements below).

```csharp
[RpcService(Scheduler = "pricing")]
public interface IPricing
{
    double Price(string symbol, double spot, double vol);
}
```

```json
"Defaults": {
  "Schedulers": {
    "pricing": { "Threads": 4, "Die": 1, "OnePerCore": true },
    "reports": { "Threads": 2, "Cpus": "8-11,24-27" }
  }
}
```

In code: `options.Schedulers = new() { ["pricing"] = new RpcSchedulerOptions { Threads = 4, Die = 1, OnePerCore = true } }`. A hand-written `IRpcRequestHandler` names its scheduler with the `Scheduler` property.

| Key | Default | Meaning |
|---|---|---|
| `Threads` | one per CPU of `Die` / `Cpus`, else 2 | Handlers of the scheduler that run at once; the rest wait their turn |
| `Die` | none | Pins the threads to one die, counted from 0 in the order of its lowest CPU. On a machine with one die, any value means that die (logged once) |
| `Cpus` | none | Pins the threads to these logical CPUs, e.g. `"8-11,24-27"`; wins over `Die` |
| `OnePerCore` | `false` | Keeps one hardware thread of each physical core among the CPUs of `Die` or `Cpus` (every CPU when neither is set), from the core layout the OS reports, so no two scheduler threads share a core. The recommended setting for heavy handlers. Set `Threads` at most to the cores it leaves; more threads share cores (logged) |

How it runs:

- The dispatch loop decodes the request as always, then queues the handler to one of the scheduler's threads and goes on with the next frame. Answers go out through the send loop as always.
- Each thread is the `SynchronizationContext` of what it runs: after an `await` a handler continues on the same thread (unless it uses `ConfigureAwait(false)`).
- Two-way calls go to one queue the threads share and whichever thread is free takes the next one, so they run concurrently, up to `Threads` at once, and a call never waits behind a busy thread while another is free (a thread first runs the continuations of its own calls and its one-way requests).
- One-way requests (and events) of a channel always go to the same thread and start in the order they were sent; while an asynchronous one runs, the next one waits, as on the dispatch loop.
- A scheduler belongs to the process: the first endpoint that defines a name creates its threads, later endpoints with the same name share them. The threads sleep while idle; there is no timer.
- A service that names a scheduler the endpoint does not define runs as usual, with a warning in the log.
- Pinning works on Windows (one processor group) and Linux; elsewhere the threads run unpinned, with a warning. Dies are read from the OS (Windows `GetLogicalProcessorInformationEx`, Linux `/sys/devices/system/cpu`).

What it costs: one queue hand-off per call to the scheduler's thread. One-way requests to a scheduler are not held back by it: when the handlers are slower than the sender for a long time, the scheduler's queue grows. Use a scheduler for heavy services; leave light ones on the default.



For heavy handlers, pin with `"OnePerCore": true`, for example `{ "Threads": 8, "Die": 0, "OnePerCore": true }`: eight threads on eight different cores of die 0, whatever the machine numbers its CPUs. The cores are read from the OS (Windows `RelationProcessorCore`, Linux `topology/thread_siblings_list`), so it is right on Windows, where a core's two hardware threads are numbered in pairs, and on Linux, where they are often CPU n and n + cores. Keep `Threads` below the die's cores so the link loops have cores too.

---

## 5. Calling in both directions, events, auth tokens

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

**Auth tokens:** `GetProxyAsync<T>(authToken: bytes)` attaches a token to every call on that channel. The handler reads it as `sender.AuthToken` and decides. The library doesn't interpret tokens: they are your access control. A pre-shared key (section 8) is not access control.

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

### 5.1 Groups: one call to many channels

A group is a live set of channels of one service that one call reaches: a chat room, every tab of a user, every channel except the sender. You build a group once and pass it to a generated overload of a one-way method; the library keeps its members current as channels open, close, change user, drop with their link and come back with a reconnect. On an endpoint with a mesh the same groups are mesh-wide (section 5.2), and a group call collects every member's answer.

**Turning it on.** Add `Groups = true` to the service. The generator then emits, for that service only:

| Generated | What it is |
|-----------|------------|
| `XxxBase.Groups` | The service's `RpcGroups`: explicit groups by name, `All`, one group per user, filters, derived groups |
| `void MOneWay(RpcGroupTarget group, ...)` on `XxxBase` | For every method with no result, no stream and no Blob payload. Builds the request once and sends it to every member |
| `Task<RpcGroupReply<T>[]> MAsync(RpcGroupTarget group, ..., CancellationToken)` on `XxxBase` | For every method without a stream or Blob payload: calls every member and returns one reply per member (section 5.2) |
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

**How a send works.** `MessageOneWay(group, ...)` builds the request once and calls `Groups.Send(target, request, flags)`. It reads the member array once, serializes the request once per serializer in use among the members (usually one) into a pooled, reference-counted buffer, and queues that buffer on each member's link. Each link's send loop writes its own envelope head (the type id from its contract layout and the channel's token) in front of the shared bytes, then compresses and encrypts with that link's settings, as for any call. Members on an in-memory link (section 13) get the request object by reference, so do not change a request once sent. Nothing is allocated per member, and nothing per send in steady state (measured by `GroupTests.GroupSend_AllocatesNothingPerMember`).

- Ordering per member is that of one-way calls: a group send and direct calls on the same channel arrive in the order they were made.
- A slow member holds nobody: its copy waits in its own link's queue.
- `RequireEncryption` methods are encrypted on every link and refused by a receiver that gets them in plaintext, as for a direct call.
- Pushes go to a member whether or not its proxy subscribed to the event; check `channel.IsSubscribedTo(...)` in a filter group if you need that.

**Configuration.** Groups have no configuration keys: set `Groups.Grace` in code, for example in the service's constructor.

**Compared with a loop over `Channels`.** `foreach (var ch in Channels) ch.MessageOneWay(...)` serializes the request once per channel and allocates a message per channel; a group send serializes once and allocates nothing per member, and its members follow reconnects.

### 5.2 Mesh groups, group calls, failover and queries

On an endpoint with a mesh (section 16), groups are mesh-wide: `Groups["room"]`, `Groups.All` and `Groups.User(id)` reach their members on every agent of the service's mesh network. That covers a room whose members are connected to different servers, or every tab of a user wherever it is connected. The service code is the same as in 7.1. No agent owns a mesh group: each agent keeps its own members in the group of the same name and service, and only announces to the mesh that it has members. A send reaches each member once, along the mesh routes. Without a mesh the same calls give local groups. `Groups.Local` keeps a group on one agent even when there is a mesh.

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

**Groups follow the client.** With `Groups.FollowClients` (default true), the server tells the client which rooms (explicit groups, local and mesh) each of its channels is in. When the client restores the channel, it names those rooms again. A client that reconnects after the grace period, or fails over to another server of the service (another address in its `Dial` list, another agent), is put back in its rooms with no app code. Parked memberships (section 5.1) take precedence while they are valid.

Because the client names its own rooms, set `Groups.RestoreFilter = (channel, group) => ...` when being in a room is a privilege. It is asked for each named room (outside the lock), and returning false leaves the channel out of that room. `FollowClients = false` keeps room names on the server. Routed channels (through forwarding or mesh routes) do not carry room names.

**Wire.** Groups use these core contracts:

- 23 `GroupMessage`: one-way, on the system channel.
- 24 and 25 `GroupQuery`, request and response: two-way, hop by hop. They carry counts, lists and group calls; a call adds the sender, the request body and the remaining time budget, and its response carries one result per member.
- 26 `ChannelGroups`: from the server to the client.

Mesh records carry their group tags, and the channel reserve carries the room names. A local group call is an ordinary two-way request on each member's channel. Peers of 18.x and 19 refuse each other in the handshake.

## 6. Durable queues: `RpcDurableQueue<T>`

A server can host named queues, like a message broker. Producers publish messages, the server stores them, and each message goes to one of the queue's consumers, which acknowledges it once it is handled. Messages wait while no consumer runs, survive a restart of the server (unless the queue keeps them in memory only), and go to another consumer when one fails or disconnects before acknowledging. Groups (5.1) are the other way to fan out: a group message goes to every member that is connected now and is not stored.

**Declaring queues.** In the server's configuration (or in code with `server.Queues.Declare(name, options)`):

```json
{
  "Rpc": {
    "Storage": { "Path": "D:/OrderData/rpc" },
    "Endpoints": {
      "Main": {
        "Listen": { "Host": "0.0.0.0", "Port": 8443 },
        "Queues": {
          "AutoCreate": false,
          "Defaults": { "Durability": "Flush" },
          "Declare": {
            "orders": { "MaxAttempts": 5, "RetryDelay": "10s", "DeadLetter": "orders.dead", "MessageTtl": "3d" },
            "orders.dead": { },
            "ticks": { "Durability": "None", "MaxLength": 100000, "Overflow": "DropHead" }
          }
        }
      }
    }
  }
}
```

`Queues` is an endpoint key (also in `Defaults`). `Declare` lists the queues, each read over `Defaults`; `AutoCreate` lets a peer open a queue that is not declared, with the `Defaults` settings. Names use letters, digits, `.`, `_` and `-` (up to 128). A server declares its queues when it is created and again on each `RpcServerHost.StartAsync`; `StopAsync` closes them.

| Key | Default | Meaning |
|---|---|---|
| `Durability` | `Flush` | `Flush`: a publish is confirmed once it is written and flushed to disk (fsync, grouped across publishers; on Linux fdatasync, into space the segment file already has, zero-filled ahead, so each flush writes only the data). `Write`: once it is written to the OS cache (survives a crash of the process, not of the machine). `None`: memory only, lost when the server stops |
| `MaxLength` / `MaxBytes` | 0 (no limit) | Ready messages, or their bytes, the queue holds at most |
| `Overflow` | `RejectPublish` | What a full queue does: refuse the publish (`RpcDurableQueueFullException`), or `DropHead`: drop its oldest messages (to the dead-letter queue, reason `Overflow`), ready ones first, then the delayed ones that are due soonest |
| `MessageTtl` | 0 (none) | A message not delivered within this time goes to the dead-letter queue (reason `Expired`), or is dropped without one. A publish can give its own |
| `MaxAttempts` | 0 (no limit) | Deliveries a message gets at most (up to 255); after the last one fails it goes to the dead-letter queue (reason `Rejected`) |
| `RetryDelay` | 0 | How long a nacked message waits before it is delivered again (a nack can give its own) |
| `DeadLetter` | none | The queue that receives rejected, expired and dropped messages, with the reason |
| `MemoryLimit` | `32MB` | Message bytes kept in memory; beyond it, messages stay on disk and are read back in order as consumers catch up |
| `SegmentSize` | `64MB` | Size of one journal file |

Durations and sizes take the forms of section 20.2. The queue files live in `<Storage.Path>/<server name>/queues/<queue>/`; a browser keeps no files, so its queues are memory only.

**Publishing.** Any peer of the server, or the server itself, opens a queue by name and publishes:

```csharp
RpcDurableQueue<OrderPlaced> orders = await client.GetQueueAsync<OrderPlaced>("orders");
await orders.PublishAsync(new OrderPlaced(42, "AAPL", 100));                    // completes when stored
_ = orders.PublishAsync(next);                                                  // fire and forget, still in order
await orders.PublishAsync(reminder, delay: TimeSpan.FromMinutes(5));           // not delivered before 5 minutes
await orders.PublishAsync(quote, ttl: TimeSpan.FromSeconds(30));               // expires after 30 s
await orders.FlushAsync();                                                     // everything published so far is stored

RpcDurableQueue<OrderPlaced> local = server.Queues.Get<OrderPlaced>("orders");        // the server's own handle, no link
```

`T` is any type the link's serializer handles (a MemoryPack or MessagePack type, `string`, `byte[]`). `PublishAsync` completes when the queue stored the message at its durability: that is the publisher confirm. With `Flush`, a publish whose messages were all delivered and acknowledged before the flush is confirmed then, without waiting for the disk (as RabbitMQ does): a consumed message needs no fsync to be safe. Publishes are batched: up to `MaxInFlight` (8) batches wait for their confirm at a time, and what is published meanwhile goes in the next batch, so many small publishes cost few messages on the wire. A batch that was sent when the link dropped is sent again when the client reconnects, and the server stores it once; the resent batch is confirmed once everything the queue had written by then is on disk, so never before the first send could have been. If a flush to disk fails (a full or failing disk), the queue stops confirming: that publish and every later one, resent batches included, fail with the error, and no later flush counts as durable until the queue is opened again, for example by a restart. `GetQueueAsync<T>(name, route)` also opens a queue through a forwarding node or a mesh route (sections 15 and 16), like any channel.

**Across nodes.** A queue is opened on a channel like any service, so it can also be reached through a route: `GetQueueAsync<T>("orders", "@orders-agent")` opens the queue of the mesh agent `orders-agent` through the hub or gateway in between (an agent writes `mesh.GetQueueAsync<T>("orders-agent", "orders")`, which also takes a direct link when there is one), and a browser behind a gateway agent does the same with the gateway's `ClientNetworks`. The relays pass the frames on as they are; publish confirms, deliveries and acknowledgements cross every hop, and the queue stays on the agent that hosts it.

**Consuming.** A handler, or a loop:

```csharp
// Acknowledged when the handler returns, nacked (retried after RetryDelay) when it throws.
await orders.ConsumeAsync(async (delivery, ct) =>
{
    await Fill(delivery.Message, ct);
}, prefetch: 64, concurrency: 4, cancellationToken: stop);

// Or settle each delivery yourself.
await foreach (RpcDurableQueueDelivery<OrderPlaced> delivery in orders.Consume(prefetch: 64, stop))
{
    if (Valid(delivery.Message))
    {
        delivery.Ack();
    }
    else
    {
        delivery.Reject();                               // to the dead-letter queue now
    }
}
```

- `prefetch` is how many unacknowledged messages a consumer holds at most; the server sends the next ones as acknowledgements come back. Acknowledgements are sent in batches, at the latest when half the prefetch is settled or nothing else is waiting.
- `Ack()` removes the message. `Nack(delay)` puts it back after `delay` (default the queue's `RetryDelay`), and counts the attempt. `Reject()` sends it to the dead-letter queue (or drops it) at once.
- `RpcDurableQueueDelivery<T>` also has `Sequence` (the queue's number for the message), `Attempt` (1 on the first delivery), `Redelivered`, `EnqueuedAt` and, in a dead-letter queue, `DeadLetterReason`.
- Several consumers of one queue (on any peers) share its messages: each goes to one of them, round robin in batches. Messages are delivered in publish order; a redelivered message goes back to the front of the queue.
- Leaving the loop, or cancelling, stops new deliveries; what the consumer still holds can be settled until it disposes the queue. After a reconnect the consumer subscribes again by itself; settles of deliveries from before the drop are ignored, since those messages were already given back. When a consumer disposes its queue, or its link drops, every message it had not acknowledged goes back to the front of the queue for the others.
- `ConsumeAsync` with `concurrency` above 1 runs that many handlers at once (completion order may then differ from publish order).

**Guarantees.** At least once: a message is delivered until it is acknowledged, so a consumer that fails after its work but before its acknowledgement reaches the server gets the message again (`Redelivered` is true). Make handlers idempotent, or check `Sequence`. With `Flush`, a confirmed publish survives a crash of the machine; with `Write`, a crash of the process. Attempts, acknowledgements and the order survive a restart.

**Managing queues** (server side, `server.Queues`): `Names`, `Exists(name)`, `GetInfo(name)` (`RpcDurableQueueInfo`: `Ready`, `Unacked`, `Delayed`, `Consumers`, `Published`, `Acked`, `DeadLettered`, `Durability`), `Purge(name)` (removes ready and delayed messages, returns how many), `Declare(name, options)`, `Close()`. A peer reads the same counters with `await queue.GetInfoAsync()`.

**How it is stored.** Each queue appends its messages to journal files (`<seq>.wslq`, records with a CRC-32C, checked on start; a torn tail is cut) and its acknowledgements to an ack log (`acks.wsla`, rewritten when it grows over 1 MB). A file is deleted once every message in it is acknowledged. Messages over the memory limit are read back from the journal when consumers reach them. Retries and delayed publishes are released by the server's existing sweeper (every 100 ms to 1 s), with no thread or timer of their own. Each queue has one lock; publishes and deliveries go as batches of up to 256 messages (256 KB).

**Not covered.** Queues live on one server: no replication to another node (run a queue on the agent that owns the work, and reach it through the mesh), no exchanges or routing keys (name the queue), no priorities.

### 6.1 Durable streams: `RpcDurableStream<T>`

A stream is an append-only, numbered list of records on a server's disk. Unlike a queue, reading takes nothing away: any number of readers each get every record, from any position, and then go on live. Use it for what must be replayed: audit trails, market data, event feeds, the history behind a screen. A reader keeps its own position (the last number it handled); the server stores none, and there is nothing to acknowledge.

```csharp
server.Streams.Declare("events", new RpcDurableStreamOptions { MaxAge = TimeSpan.FromDays(30) });   // or in configuration
RpcDurableStream<TradeEvent> stream = server.Streams.Get<TradeEvent>("events");
long number = stream.Append(new TradeEvent(...));                    // returns once it is stored
long first = stream.Append(batch);                                   // a batch stays together; its first number

// On any peer: history after the last record it has, then live, as one stream.
RpcDurableStream<TradeEvent> events = await client.GetStreamAsync<TradeEvent>("events");
await foreach (RpcDurableStreamRecord<TradeEvent> record in events.ReadAsync(lastSequence, logId, cancellationToken: stop))
{
    Apply(record.Value);
    lastSequence = record.Sequence;                               // keep it, with events.Id, where the result is kept
}
```

A stream also works inside one process without a server: `RpcDurableStream<T>.Open(directory, options)`. Through the mesh, `mesh.GetStreamAsync<T>("events-agent", "events")` opens an agent's stream by call sign, and `GetStreamAsync<T>("events", "@events-agent")` takes a route.

**Configuration.** `Streams` is an endpoint key (also in `Defaults`), in the form of `Queues`:

```json
"Main": {
  "Listen": { "Host": "0.0.0.0", "Port": 8443 },
  "Streams": {
    "Defaults": { "Durability": "Flush" },
    "Declare": {
      "events": { "MaxAge": "30d" },
      "audit": { "AllowRemoteAppend": true, "SegmentSize": "256MB" }
    }
  }
}
```

| Key | Default | Meaning |
|---|---|---|
| `Durability` | `Flush` | `Flush`: an append returns once its record is flushed to disk, one flush for all appends that arrived meanwhile. `Write`: once in the OS cache (survives a crash of the process, not of the machine). `None`: memory only, at most `MemoryLimit` of records, and a new stream `Id` each time it opens |
| `SegmentSize` | `64MB` | A new segment file starts at this size (or with `Roll(label)`) |
| `SegmentAge` | 0: a day with `MaxAge`, else no limit | A new segment file also starts once the current one's first record is this old. With `MaxAge` and no `SegmentAge` that is after a day (or after `MaxAge`, if shorter), so `"MaxAge": "60d"` keeps 60 to about 61 days |
| `DayStart` | none | When the stream's days start, a time of day and a time zone: `"17:00 America/New_York"` (without a zone: the machine's). Each day then has segment files of its own, labelled with the date it started on, and a read can start with the current day. Numbers go on from day to day |
| `MaxAge` / `MaxBytes` / `MaxSegments` | 0 (keep everything) | Oldest segments beyond it are deleted: whole segments only, never the current one |
| `AllowRemoteAppend` | `false` | Whether peers may append |
| `MemoryLimit` | `32MB` | Newest records kept in memory while there are readers: the buffer fills up to this once and is then reused; readers further behind read from the files |
| `AppendBatchSize` | `256KB` | Set on the endpoint that appends to a stream of a peer, next to `Defaults` and `Declare`: bytes of records one message carries at most while earlier ones wait for their confirm (up to 8 at a time). Raise it, for example to `1MB`, for records of 16 KB and more on a fast link; it costs memory on both sides. Never more than half of `MaxMessageSize`; at least 4 KB |

The files live in `<Storage.Path>/<server name>/streams/<stream>/`.

**Appending.** `Append` is local and synchronous: it returns the record's number once the record is stored at the stream's durability, so it can serve as a write-ahead stream. `AppendAsync` does the same without holding the thread, and is the way to append from a peer. Appends are thread-safe, numbers follow the order in the file, and no reader can hold an append up. `kind` is a free byte per record that readers see, and can filter on, without deserializing. `RpcDurableStream<byte[]>` stores the bytes as they are.

- Numbers start at 1, rise by 1 and never start over, whatever is restarted or deleted.
- An append that fails because the disk is full throws and uses no number. When a flush fails, nobody knows what the disk holds: the stream refuses appends (`StreamFaulted`) until it is opened again; on a server, `server.Streams.Close(name)` and then `Declare`.
- A peer's appends travel in batches (`AppendBatchSize`) and keep their order. A batch in flight when the link dropped is sent again and stored once. Only when the server process itself ended in between can the peer not know: the append then fails with `AppendInDoubt`, and the record may or may not be in the stream.

**Reading.** `ReadAsync(after)` gives the records after number `after` (0: from the start): first history, then live records, without gap or repeat. `follow: false` ends at the last record the stream had when the read began.

- `RpcDurableStreamReader<T>` tells where it is: `HeadSequence` (the last record when it opened), `IsCaughtUp` and the event `CaughtUp`, raised once the reader has handed over everything up to there.
- `ReadAsync(new RpcDurableStreamReadOptions { ... })` can also start at a time (`FromTime`) or at the oldest record there is (`FromOldest`), end at a number (`UpToSequence`) and take only some kinds (`Kinds`, filtered on the server). `FromDayStart` starts with the current day (`DayStart`), `NewOnly` with records stored from now on.
- `record.IsReplay` is true for records that were in the stream when the read opened, false for those stored since.
- After a dropped link or a restart of the server, a client's remote read goes on by itself after the last record handed to the caller. It gives up after the handle's `ResumeTimeout` (2 minutes by default) with `LinkLost`.
- A remote reader has at most about 1 MB on its way. One that stops taking records costs the server a position, and is served from the files when it goes on.
- Each stream has an `Id`, made once. Keep it next to your position and pass it as `expectedStreamId`: if the server's storage was wiped, the numbers mean something else, and the read fails instead of giving wrong records.

**History by date.** `GetCountAsync` counts the records appended in a range of time, and `GetItemsAsync` returns them in pages, on the server or from a peer:

```csharp
DateTimeOffset today = DateTime.Today;
long count = await events.GetCountAsync(today, today.AddDays(1));                          // from (included), to (not included)
RpcDurableStreamPage<TradeEvent> page = await events.GetItemsAsync(today, today.AddDays(1), pageIndex: 0, pageSize: 100,
    kinds: [1], newestFirst: true);                                                        // only records of kind 1, newest first
// page.Items: up to 100 RpcDurableStreamRecord<TradeEvent>; page.TotalCount: all that match
```

- Times are the server's, taken when it stored the record. They never go back, also when the machine's clock does.
- An index finds the range and the page and counts the kinds, so only the page's own records and a few blocks of 64 KB are read, however long the history is.
- While records are still added to the range, `TotalCount` grows and pages counted from the newest one shift.
- A range that reaches into what retention deleted fails with `StreamTruncated` instead of giving a count that is too low; the message says up to when records are gone.
- To catch up after a disconnect, use `ReadAsync` with your last number: it gives exactly what was missed and goes on live. Paging through today again and then subscribing leaves a gap between the two.

Errors are `RpcDurableStreamException` with `Error`, `StreamId`, `FirstSequence` and `LastSequence`:

| `Error` | Meaning |
|---|---|
| `StreamIdMismatch` | This is not the stream the reader knows: start over with its `StreamId` |
| `StreamTruncated` | Records after the reader's position, or of the range asked for, were deleted: go on after `FirstSequence - 1` (or with `FromOldest`) and handle the gap |
| `StreamPositionAhead` | The position is after the stream's last record |
| `StreamDamaged` | A file is damaged, at `File` and `Position`. Nothing is skipped or repaired silently |
| `StreamInUse` | Another process has the stream open |
| `StreamNotFound` / `AppendRefused` | No such stream on the server / the stream takes no appends from peers |
| `StreamFaulted` / `AppendInDoubt` / `LinkLost` / `StreamClosed` / `RecordTooLarge` | See above; the handle or its stream was closed; a record over the link's `MaxMessageSize` |
| `ClientReplaced` | Another process joined the stream under this party's name (section 6.2) |

**Segments.** `Roll("2026-12-18")` closes the current file and starts the next one under a label (a stream with `DayStart` labels its files itself). `GetSegments()` lists them (label, first and last number, times, size), and `ReadSegment(segment)` reads one on its own. A segment that is being read is deleted only after its reader left it.

**How it is stored.** Each segment is one file, `<first number, 20 digits>.wslg`. All numbers are little-endian.

| File | Content (format version 1) |
|---|---|
| `stream.wsli` | `[WSLI][Version:2][0:2][Id:16][Created:8][CRC:4]`; at 64 `[Started:1][0:7][Floor:8][FloorTime:8][CRC:4]`, the oldest number retention left and the time of the newest record it deleted |
| `*.wslg` header, 512 bytes | `[WSLG][Version:2][HeaderSize:2][Id:16][FirstSequence:8][Created:8][LabelLength:1][Label:128][0:3][CRC:4]`; at 256 the state `[ConfirmedSequence:8][ConfirmedLength:8][LastAppended:8][Sealed:1][Durability:1][0:2][CRC:4]` |
| `*.wslg` records | `[Length:4][CRC:4][Sequence:8][Appended:8][Kind:1][Flags:1][Value]`; the CRC-32C covers everything after it, the length everything after the length; times are UTC ticks; the high 4 bits of the flags are the serializer's id (0: raw bytes) |
| `<first number>.wslx` | Index of a finished segment: `[WSLX][Version:2][0:2][Id:16][FirstSequence:8][LastSequence:8][Length:8][Blocks:4][Entries:4]`, per block of about 64 KB the arrays `[FirstSequence:8]`, `[Offset:8]`, `[Appended:8]`, `[EntriesEnd:4]`, per kind in a block `[Count:4]` and `[Kind:1]`, then `[CRC:4]` |
| `stream.lock` | Held by the process that has the stream open |

Opening reads the headers and checks the records of the current segment only. A record that a crash cut short at the end is dropped, with a warning in the log output. Damage anywhere else makes the open fail; damage in an older segment is found when that part is read. A folder with segments but without a readable `stream.wsli` is refused, so old records never get a new identity. An index file that is missing or damaged is made again from its segment when it is needed.

A record is serialized once, by its writer, and passed on as bytes to the files and to every reader. Appends and local live reads of unmanaged records allocate nothing per record; a remote read allocates a few small objects per message of up to 60 KB. A stream or a reader has no thread and no timer of its own: `MaxAge` and `SegmentAge` are checked by the server's sweeper, and for a stream from `RpcDurableStream<T>.Open` when it opens and as it is appended to.

**Looking inside.** `wsl-tools stream <folder>` writes the records as JSON, one per line (`--after`, `--to`, `--from <time>`, `--kind`, `--out <file>`), and `--segments` lists the segment files. It only reads, so the server may be running. Text, JSON and MessagePack values come out readable, others as base64.

**Not covered.** Streams live on one server: no replication. No positions stored on the server, no sharing of records between consumers (that is a queue), no changing or deleting of single records.

### 6.2 Service calls through a stream: `RpcDurableStream`

A durable stream can carry the messages of your services instead of records of one type. It then joins its parties the way a FIX session does, without the app doing any of the recovery: every call made through a generated proxy is a stored, numbered message of the stream, and every party gets it in an ordinary service class. All of it goes on after a dropped link, a restart of the server or a restart of a party. A typical use is a broker connection: orders go up, execution reports come back. No code is generated differently for it.

```csharp
[RpcService] public interface IOrderService { void Place(OrderRequest order); void Cancel(string clientOrderId); }   // desk to broker
[RpcService] public interface IOrderEvents  { void Accepted(string clientOrderId); void Filled(Fill fill); }        // broker to desks

// ---- Server: ordinary service classes; only those listed can be reached through the stream ----
var orders = new OrderService(server);
RpcDurableStreamHost broker = server.Streams.Declare("broker-1", new RpcDurableStreamHostOptions { Durability = RpcDurableStreamDurability.Flush }, orders);
OrderEventsProxy events = broker.GetProxy<OrderEventsProxy>();
events.FilledOneWay(fill);                                               // stored once, every desk gets it

sealed class OrderService(IRpcEndpoint endpoint) : OrderServiceBase(endpoint)
{
    protected override void Place(OrderServiceProxy sender, PlaceRequest request, CancellationToken cancellationToken)
    {
        RpcDurableStreamMessage message = sender.StreamMessage!;         // Client, Number, StoredAt, IsRecovered
        if (message.IsRecovered) { Refuse(message.Client, request.Order); return; }
        Send(message.Client, request.Order);
    }
}

// ---- Client ----
await using RpcDurableStream stream = await client.GetStreamAsync("broker-1");
_ = stream.HandleAsync(RpcDurableStreamBegin.Resume, [new DeskEvents(client, book)]);   // an OrderEventsBase; missed first, then live

OrderServiceProxy desk = stream.GetProxy<OrderServiceProxy>();
try { await desk.PlaceAsync(order); }                                    // returns once the server stored it
catch (RpcNotDeliveredException) { book.MarkRejected(order); }           // it did not arrive and never will
desk.CancelOneWay(order.ClientOrderId);                                  // stored and sent, nobody waits

RpcSendResult result = await stream.SendAsync(new PlaceRequest(order));  // the same without an exception, with the number
```

`GetStreamAsync<T>(name)` with a type gives the plain stream of section 6.1; `GetStreamAsync(name)` without one gives this form. Both are the same stream on disk and on the wire.

- **One numbering and one order.** The messages of all proxies of a stream are numbered together and arrive in the order of the calls, whatever service they belong to.
- **Methods return nothing.** An answer that must survive a restart has to be a stored message, so what the other side answers comes as its messages. A method that returns a value throws `NotSupportedException` when called through a stream; methods with streamed parameters or results, or `Blob` payloads, cannot be called either.
- **The handler knows the message.** `sender.StreamMessage` gives `Stream`, `Client` (who sent it; empty for the server), `Number` (its number in the stream), `ClientNumber`, `Kind`, `StoredAt`, on the server `IsRecovered` and on a client `IsReplay`. The `sender` of a stream's message stands for the other side; it has no link, so it cannot be called and has no `Peer`. To answer in the same stream, a handler calls `sender.StreamMessage.GetProxy<TProxy>()`: the proxy of that stream, made once and reused, with no lookup by name. `GetProxy` of a stream gives the same object on every call, so keep it in a field or ask again, as you like.
- **On a client, messages are handled one at a time,** and each is confirmed when its handler returns, so `Resume` goes on after it (`RpcDurableStreamPartyOptions.AutoConfirm`, default on). `stream.CaughtUp` is raised when history is in.
- **Stored messages name their type by its full name,** as a hash, not by its contract id: adding or removing methods does not change what stored history means. Renaming a method or its namespace does: older messages of that method are then passed over.
- **Along mesh routes.** `GetStreamAsync(name, route: "@callsign")` reaches a stream on another agent. Hops store nothing and pass the stored bytes on; when a hop is lost the stream goes on by itself once there is a path again, after the last message it got.

**One stream for everyone.** Everything said in a stream, by the server and by every party, is stored once, and every party gets all of it: what the others said too. A stream can therefore join more than two sides, for example two schedulers and five workers on a stream named `Backburner`. Each method says what its message is:

| `[RpcMethod(Kind = ...)]` | Who gets it |
|---|---|
| `RpcDurableStreamKind.Notification` (default) | Every party's handler |
| `RpcDurableStreamKind.Action` | Every party can see it, exactly one does it |
| `RpcDurableStreamKind.Stored` | Nobody: it is kept, and anyone can read it back by number or by date and page (`stream.Records.GetItemsAsync(from, to, page, size, kinds)`) |

```csharp
[RpcService] public interface IJobs    { [RpcMethod(Kind = RpcDurableStreamKind.Action)] void Run(Job job); }
[RpcService] public interface IJobNews { void Finished(int job, string worker);
                                         [RpcMethod(Kind = RpcDurableStreamKind.Stored)] void Trace(string text); }

// ---- Server: the stream, and how its actions find a party ----
server.Streams.Declare("Backburner", new RpcDurableStreamHostOptions { Distribution = RpcDistributionMode.Assign });

// ---- A scheduler: posts jobs, hears the news ----
await using RpcDurableStream stream = await client.GetStreamAsync("Backburner");
Task handling = stream.HandleAsync(RpcDurableStreamBegin.Resume, [new News(client)]);   // runs until the stream is closed
await stream.GetProxy<JobsProxy>().RunAsync(job);                                        // stored, then one worker gets it

// What the scheduler does with the news: an ordinary service class, here of IJobNews.
sealed class News(IRpcEndpoint endpoint) : JobNewsBase(endpoint)
{
    protected override void Finished(JobNewsProxy sender, FinishedRequest request, CancellationToken cancellationToken)
        => Console.WriteLine($"Job {request.Job} done by {request.Worker}");
}

// ---- A worker: joins the same stream with a class that handles IJobs ----
await using RpcDurableStream stream = await client.GetStreamAsync("Backburner");
Task handling = stream.HandleAsync(RpcDurableStreamBegin.Resume, [new Worker(client)]);

sealed class Worker(IRpcEndpoint endpoint) : JobsBase(endpoint)
{
    protected override async Task? RunAsync(JobsProxy sender, RunRequest request, CancellationToken cancellationToken)
    {
        RpcDurableStreamMessage message = sender.StreamMessage!;
        if (!message.IsClaimed && !await message.TryClaimAsync()) { return; }       // only needed with RpcDistributionMode.Claim
        await DoAsync(request.Job, cancellationToken);
        await message.CompleteAsync(new FinishedRequest(request.Job.Id, "worker-3")); // done, and everyone gets Finished
    }
}
```

`News` and `Worker` are ordinary service classes, as for a link: `News` derives from the generated `JobNewsBase`, `Worker` from `JobsBase`, and `client` is the endpoint their base takes. A party gets the messages of the services it passes to `HandleAsync`, and it takes actions only when one of them handles an action, so the scheduler above is never given a job.

- **Assign (default):** the server gives each action to one party that takes actions and has room: a party holds at most `RpcDurableStreamPartyOptions.Take` at a time (default 1; 0: it takes none). Only that party's handler runs.
- **Claim:** every party that takes actions gets the action in its handler and calls `TryClaimAsync()`. The first gets true, the others false. A claim is asked once and never takes effect late.
- **Who has an action is part of the stream.** Claimed, given back and done are stored records, so every party and every restart sees the same. `CompleteAsync(result)` stores the result and the completion as one message, which everyone gets as an ordinary message with `StreamMessage.Action` set to the action's number.
- **An action is done when its handler returns** and given back when the handler throws (`RpcDurableStreamPartyOptions.AutoComplete`, default on). `ReleaseAsync()` gives it back at once.
- **A party that goes away loses its actions.** After `ClaimGrace` (default 30 s) without its link, or `ClaimTimeout` (default 5 min) with it, an action is free again and goes to another party. A party that comes back in time keeps what it has, also after it restarted: its handler gets those actions again.
- **Open actions survive a restart of the server,** and the stream keeps the segments that hold them whatever the retention says.
- **Actions run next to the other messages.** Notifications are handled one at a time, in order; actions run beside them, `Take` at a time, so a long job does not hold up the news.
- **Streams by name.** A name can have spaces (`"Algo 1 - Alpaca"`). `server.Streams.DeclareAny(options, services)` makes a stream when a client first names it (`RpcDurableStreamHostOptions.Names` decides which names are allowed), each with files of its own, so the messages of one algo never reach another. `Streams.GetHost(name)` gives the server's side and `Streams.Declared` tells when one was made. For plain streams the same is `Streams:AutoCreate`.

**Where a party begins.** `HandleAsync` gives one run of messages: first what the start asks for, then live.

| Start | Handling begins |
|---|---|
| `RpcDurableStreamBegin.Resume` (default) | After the last message the party confirmed. The first time: with messages stored from then on |
| `RpcDurableStreamBegin.NewOnly` | With messages stored from now on |
| `RpcDurableStreamBegin.Replay` | With the first message of the current day |
| `HandleAsync(after: number, handlers)` | After a number the app stored with its own state (0: everything kept) |
| `HandleAsync(from: time, handlers)` | With the first message stored at that time or later, by the server's clock. A number is exact; a time is for when the app has none |

- The start counts once. After a dropped link or a restart of the server, handling always goes on after the last message it gave, so nothing is missed and nothing comes twice, also with `NewOnly`. The app sees no error and does nothing.
- `message.IsReplay` is true for messages that were stored before handling began. `stream.CaughtUp` is raised once they were all handed over.
- `stream.Records` is the plain stream underneath, for counts and pages by date (`GetItemsAsync`).

**Days.** The server decides when a day starts: `DayStart`, a time of day and a time zone, for example `"17:00 America/New_York"` (default for a stream declared this way: `"00:00 UTC"`). Each day gets files of its own, labelled with the date it started on (`2026-12-18`). The stream's name stays the same and numbers go on from day to day, so a position stays valid over the boundary, and any day still kept can be read again by date. Clocks that change for summer time are handled.

```csharp
server.Streams.Declare("broker-1", new RpcDurableStreamHostOptions
{
    Stream = { DayStart = "17:00 America/New_York", MaxAge = TimeSpan.FromDays(60) },
    Durability = RpcDurableStreamDurability.Flush,                    // on disk before "Delivered" and before a message goes out
    Authorize = (channel, client) => channel.User == client           // who may join under which name
}, orders);
```

**Delivered or not delivered.** A call through a proxy stores the message at the party, which gives it its number there, sends it once and tells what became of it:

| `RpcDelivery` | Meaning |
|---|---|
| `Delivered` | The server stored the message. Every party gets it, also if the server restarts first |
| `NotDelivered` | The server does not have it and never will |
| `Unknown` | Only when the stream was disposed before the answer came, or the server's storage was wiped. The next `GetStreamAsync` finds out |

- **A message is never sent late.** While the link is down, a call answers `NotDelivered` at once and nothing is stored or queued. A message that was on its way when the link dropped gets its answer after the reconnect: the server says the last number it has, and what it lacks is `NotDelivered` for good, because the server refuses whatever was sent before that reconnect. An order can therefore not reach the market minutes after the trader saw it fail.
- **Nothing leaves before the party has caught up.** After joining and after every reconnect, a call answers `NotDelivered` until the messages stored meanwhile were read. `stream.IsReady` tells whether a message can be sent now.
- Messages arrive in the order they were sent.
- After a crash of a party, `GetStreamAsync` settles the messages whose answer the old process never saw, and `stream.GetSentAsync(after)` lists what was sent with what became of each.
- One name is joined once at a time. The name is `RpcDurableStreamPartyOptions.Client` (default: the endpoint's `Name`). When another process joins under the same name, the older one ends: its handling and its sends fail with `ClientReplaced`. `RpcDurableStreamHostOptions.Authorize` decides which peer may use which name.
- On the server, a message that was stored and whose handler had not returned when the server ended comes again after the restart with `IsRecovered` set. It may be old and may have been carried out already, so an order should be refused or looked up, not sent.

**Storage.** The stream is in `<Storage.Path>/<server name>/streams/<stream>/`, like any durable stream, with the server's positions in its `host/` folder. A party keeps what it sent in `<Storage.Path>/<endpoint name>/streams/<stream>/sent/<client>/` (or `RpcDurableStreamPartyOptions.Directory`). A web page has no folder: it keeps its position in localStorage, so after a reload `Resume` goes on after the last message it confirmed (Blazor with `AddWebSocketLiteBlazor()`, and JavaScript), and what it sent only in memory. Both use `Durability` `Write` by default: a message is in the operating system's cache before anything is sent, which survives a crash of the process and costs no wait for the disk. Set it in one place with `RpcDurableStreamHostOptions.Durability` on the server and `RpcDurableStreamPartyOptions.Durability` at a party:

| `Durability` | Before a message goes out, or counts as delivered, it is | Survives | Cost |
|---|---|---|---|
| `None` | In memory | Nothing; the fastest, for data that can be made again | None |
| `Write` (default) | In the operating system's cache | A crash or a kill of the process | No wait for the disk |
| `Flush` | On disk (fsync), the same as a durable queue's `Flush` | A power loss too | A wait for the disk. Everything that arrives while the disk works shares the next flush |

With `Flush` at a party, the message is written to disk while it travels, and the call answers when both the disk and the server are done. Everything is kept 30 days by default.

**Speed.** A message is one frame and one answer. A message read live travels as the stored bytes in blocks of up to 60 KB and is serialized once however many parties read it. The positions (confirmed, handled) are files mapped into memory, so moving one is a few stores without a system call. A stream has no thread and no timer of its own.

**What happens without any code of the app.** The link drops: handling goes on after the last message, and calls are refused until the party has caught up. The server restarts: stored messages are handled, unfinished ones come back with `IsRecovered`. A party restarts: `GetSentAsync` settles what it sent, and `Resume` goes on after the last message it confirmed.

**Not covered.** A stream lives on one server. The server keeps no reading position per party: the party does, with `Confirm` or in its own state. Calls are not answered with a value; answers are messages.

---

## 7. Contract registration (servers)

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

## 8. Security: TLS, encryption, pre-shared key

**TLS** (recommended for anything public): Kestrel with `UseTls` or `CertificatePath` (section 3.1), or your ASP.NET app's HTTPS with `transportEncrypted: true`. Clients set `"UseTls": true`. Over TLS, WebSocketLite's own link encryption is skipped automatically; methods marked `RequireEncryption` are still encrypted end to end.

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

**Per-method control:** `RequireEncryption` (never sent in plaintext; a request that arrives unencrypted is refused, and forwarding keeps such frames encrypted on every hop) and `SkipEncryption` (section 10).

---

## 9. Compression

`"UseCompression": true` on the server compresses every message of 1 KB and more (smaller ones and incompressible ones go as they are), unless flags say otherwise.

| Provider | Name | Notes |
|---|---|---|
| Zstandard | `zstd` (default when `WebSocketLite.Zstd` is referenced) | Package `WebSocketLite.Zstd`. Managed (runs in Blazor). Levels: Low = 1, Medium = 3, High = 9 |
| Brotli | `brotli` (default without `WebSocketLite.Zstd`) | Built in, native; **not available in Blazor WebAssembly**. Low = 1, Medium = 4, High = 5 |
| Custom | `"Namespace.Type, Assembly"` | Implements `IRpcCompression`; a constructor taking `RpcCompressionLevel` gets the level |

The host resolves the name before sending it, so every client gets the same concrete provider (a server without WebSocketLite.Zstd sends `brotli`). A client that lacks it refuses the link and says what to reference. Blazor clients with compression: reference `WebSocketLite.Zstd` on both sides (browsers have no Brotli). Your own provider: `RpcProviders.RegisterCompression("name", level => new MyCompression(level))` on both sides, or a type name.

Blob payloads are never compressed (section 11).

---

## 10. Method and service flags

Flags resolve per dimension: **method > service > server settings**. Compression (on/off and level) and encryption are decided separately, so `[RpcMethod(RpcMethodFlags.CompressionHigh)]` keeps a service-level `RequireEncryption`. An answer uses the same settings as its request.

```csharp
[RpcService(RpcMethodFlags.CompressionLow | RpcMethodFlags.RequireEncryption)]   // every method: light compression, encrypted
public interface IVault
{
    [RpcMethod(RpcMethodFlags.SkipCompression)]          // still encrypted
    byte[] GetSealed(Guid id);

    [RpcMethod(RpcMethodFlags.CompressionHigh)]           // heavy compression, still encrypted
    string GetReport(DateTime day);

    [RpcMethod(RpcMethodFlags.Blob | RpcMethodFlags.SkipEncryption)]   // large raw payload, see section 11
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
| `Blob` | Send the method's binary payload as a Blob (section 11). **Opt-in only, never automatic** |

**Authorization per method** is not a flag: the library carries a token per channel and leaves the decision to you, so each handler checks what it needs. Combine the flags above (how a method travels) with a check at the top of the handler (who may call it), cached per channel as in section 5:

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

Use a separate channel (another `GetProxyAsync` with its own token) when one client acts with two identities. Who may connect at all is decided earlier, by `HandshakeValidator` (section 3.4).

---

## 11. Large payloads: Blobs

A normal `byte[]` parameter is serialized inside the message: it is copied several times, compressed and encrypted as one block, and reassembled on the other side. For large payloads, choose one of the following transfer methods.

| Situation | Use |
|---|---|
| A method that takes or returns a large `byte[]` / `ReadOnlyMemory<byte>` | **`[RpcMethod(RpcMethodFlags.Blob)]`** (11.1). Add **`BlobPort`** on the server so large payloads take HTTP transparently (11.2) |
| A file to stream to or from disk without holding it in memory, or a browser upload from `<InputFile>` | **Blob tickets** (11.3): the method returns an `RpcBlobTicket`, the bytes go over HTTP as a stream |
| Blazor WebAssembly client | All of the above plus the **WebSocketLite.Blazor** package (section 12) |

### 11.1 The `Blob` flag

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

### 11.2 Transparent HTTP side channel (`BlobPort`)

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
- **Browsers:** allow the app's origin with `BlobOrigins` (default: any origin; requests carry no credentials). For Blazor, add WebSocketLite.Blazor (section 12), or a browser client keeps payloads on the link.

`client.HasHttpChannel` tells whether a link uses it.

### 11.3 Blob tickets: streaming files over HTTP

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

**Browser:** `BrowserFiles.UploadFileAsync(client, ticket, inputFile.Element)` from WebSocketLite.Blazor sends the file straight from `<InputFile>` (section 12).

Behaviour:
- Served at `/ws/blob/<ticket id>` (POST or PUT for uploads, GET for downloads) on the server's port, or on `BlobPort` when set (the ticket carries the port). `RpcServerHost` serves it on Kestrel and HttpListener; ASP.NET apps add `app.UseRpcBlobs(server)`. It answers CORS preflights (`BlobOrigins`).
- A ticket is random (128 bits), **used once**, expires (5 minutes by default), and is refused once its connection is down. The HTTP request needs no cookie or auth header; the ticket is the credential, like a pre-signed URL. Decide in the RPC method who may get a ticket.
- Upload responses: 204 when the handler finished, 413 when the body is over `maxLength`, 404 for an unknown, used or expired ticket, 500 when the handler threw. `UploadAsync`/`DownloadAsync` throw `RpcBlobException` (with `StatusCode`) on a refusal.
- `server.Blobs.Revoke(ticket)` withdraws an unused ticket; `server.Blobs.Pending` counts them.


---

## 12. Blazor WebAssembly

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
- **Large data:** mark methods with `Blob` and set `BlobPort` on the server. With `AddWebSocketLiteBlazor()`, payloads in .NET memory are handed to JavaScript as a memory view and sent as a Blob with XHR. Without the package, a browser client keeps Blob payloads on the WebSocket.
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

### 12.1 JavaScript and TypeScript

A web page can use the services without WebAssembly. The package `websocketlite` ([17.4](#174-packages-javascript-and-typescript)) is a client for browsers, written in JavaScript, and WebSocketLite.CodeGen writes the proxies, service bases and records of the contract for it. The property is the one of [Java and Python](#12-java-and-python):

```xml
<PropertyGroup>
  <WslForeignOutput>$(MSBuildProjectDirectory)/obj/foreign</WslForeignOutput>   <!-- a full path: typescript/, javascript/ and javascript-min/ are made in it, next to java/ and python/ -->
</PropertyGroup>
```

Each C# namespace becomes one file: `typescript/shop.ts` with types, or `javascript/shop.js` with the same code and its types in comments, which editors read. `javascript-min/shop.js` is that code again in about a third of the size, for a release: no comments, short names for what only the module sees, and the types in a `.d.ts` file beside it. The names of the contract stay, since the page uses them. The file names are the same in both folders, so you develop with one and publish the other. A page needs one of the three.

```javascript
import { RpcClient } from "websocketlite";
import { QuotesProxy } from "./shop.js";          // written by the contract project

const client = new RpcClient("wss://api.example.com/ws", "browser-1");
await client.connect();
const quotes = await QuotesProxy.open(client);
const quote = await quotes.getQuoteAsync("MSFT");
for await (const next of quotes.liveAsync("MSFT")) {
    console.log(next.symbol, next.bid);
}
```

It has what the Blazor client has: calls both ways, events, services of the page that the server calls, streams in both directions that go on after a lost link and, with a name, after the page was loaded again, groups as a member, durable queues and streams, service calls through a stream, routes through a gateway to mesh agents, raw `Blob` payloads and files over HTTP, encryption and compression per method. It behaves as the other clients do when it reconnects, holds calls and paces streams.

| C# | JavaScript |
|---|---|
| `int`, `double` and other small numbers | `number` |
| `long`, `ulong` | `bigint`, since a `number` is only exact up to 2^53 |
| `decimal` | `number`, the nearest one; exact with `JsType.Decimal` |
| `Guid`, `DateOnly`, `TimeOnly` | `string` |
| `DateTime`, `DateTimeOffset` | `Date` (what is read keeps the last digits: `RpcDateTime`) |
| `TimeSpan` | `number` of milliseconds |
| `byte[]`, `int[]`, `double[]` | `Uint8Array`, `Int32Array`, `Float64Array` |
| `List<T>`, `Dictionary<K, V>` | `Array`, `Map` |

**Choosing the types.** `[RpcTypeMapping(JsType.X)]` on a parameter, a result, or a member of a record selects its type in JavaScript. Only the generated JavaScript and TypeScript change: the bytes on the link and the other languages stay as they are.

```csharp
[LitePackable]
public sealed record Order(
    [RpcTypeMapping(JsType.Number)] long Id,                // a number instead of a bigint
    [RpcTypeMapping(JsType.Decimal)] decimal Amount,        // an RpcDecimal, every digit
    decimal Rate,                                           // no attribute: a number
    [RpcTypeMapping(JsType.DateTime)] DateTime Due,         // an RpcDateTime: UTC, local time, ticks
    [RpcTypeMapping(JsType.UnixMilliseconds)] DateTime Created,       // as Date.now() has it
    [RpcTypeMapping(JsType.Decimal)] List<decimal> Fills);  // the items: RpcDecimal[]

[RpcService]
public interface IOrders
{
    [return: RpcTypeMapping(JsType.Decimal)]
    Task<decimal> PayAsync(Order order, [RpcTypeMapping(JsType.UnixTicks)] DateTime due);

    [return: RpcTypeMapping(JsType.Decimal, Member = "Total")]        // one of several results
    Task<(decimal Total, int Count)> SumAsync();
}
```

| C# | Without the attribute | `JsType` it can have |
| --- | --- | --- |
| `long`, `ulong` | `bigint` | `Number`, `String` |
| `decimal` | `number` | `Decimal` (`RpcDecimal`, every digit), `String` |
| `DateTime`, `DateTimeOffset` | `Date` | `DateTime` (`RpcDateTime`, `RpcDateTimeOffset`), `UnixMilliseconds`, `UnixSeconds` (`number`), `UnixTicks`, `Ticks` (`bigint`), `String` (ISO 8601) |
| `TimeSpan` | `number` of milliseconds | `TimeSpan` (`RpcTimeSpan`), `Ticks` (`bigint`), `String` (`"1.02:03:04"`) |
| `DateOnly` | `string` | `Date` (midnight UTC) |
| `TimeOnly` | `string` | `Number` (milliseconds since midnight), `Ticks` (`bigint`) |

- In an array, a list or a stream the attribute is about the items, in a dictionary about the values; `Key = JsType.String` is for the keys. `long[]` as `Number` is an `Array` of numbers.
- A `decimal` as a `number` is the nearest `double`: good for showing and charts, but 0.1 + 0.2 is not 0.3 there, and `12.50` comes back as `12.5`. Use `JsType.Decimal` for amounts that must stay exact. `RpcDecimal` converts and compares; it does not calculate.
- A `long` as a `number` is exact up to 2^53. One beyond it fails the call with a `RangeError`; it never becomes another id.
- `UnixTicks` and `Ticks` count 100 ns and are `bigint`, since today's are beyond 2^53. The numbers since 1970 lose the offset of a `DateTimeOffset`; `String` keeps it.
- A type the value cannot have is the build error WSL011, which names those it can have.

```javascript
const amount = RpcDecimal.from("12.50");   // also a number, a bigint; fromUnits(1250, 2)
amount.toString();       // "12.50"
amount.toNumber();       // 12.5
amount.toNumber(1);      // rounded to 1 place, a number
amount.toFixed(4);       // "12.5000"
amount.toInt();          // 12
amount.equals("12.5");   // true; compare gives -1, 0 or 1
```

With `JsType.DateTime` a time is an `RpcDateTime` (a `DateTimeOffset` an `RpcDateTimeOffset`), a `Date` with every tick and with the conversions of .NET, and with `JsType.TimeSpan` a `TimeSpan` is an `RpcTimeSpan`. Local is the time zone of the browser; months count from 1 to 12:

```javascript
const due = RpcDateTime.from("2026-07-01T12:30:00Z");       // or fromUtc(2026, 7, 1, 12, 30), fromLocal, fromTicks, fromUnixMilliseconds
due.toLocal().toIso();                                     // "2026-07-01T08:30:00" in New York: what a clock there shows
due.toOffset(120).toIso();                                 // "2026-07-01T14:30:00+02:00", an RpcDateTimeOffset
due.toDate();                                              // a plain Date; an RpcDateTime is one as well
RpcDateTime.from("2026-07-01T08:30").toUtc();              // a text without a zone, as an <input type="datetime-local"> has it, in local time

const left = due.since(RpcDateTime.utcNow());              // an RpcTimeSpan
left.totalHours;                                           // a number; days, hours, minutes and seconds are its parts
due.add(RpcTimeSpan.fromMinutes(90)).add("1.02:03:04");    // later by 1.5 hours, a day, 2 hours, 3 minutes and 4 seconds
```

What to set on the server:

- **Use TLS** (`wss://`). WebSocketLite's own encryption works too (XChaCha20, also with a pre-shared key), but everybody who can load a page can read the key in it. Leave the encryption provider at `auto`: a server that insists on `aesgcm` is refused with a message that says so.
- **Compress with zstd.** The client has no Brotli. A .NET server uses zstd once it references WebSocketLite.Zstd; for Java and Python see the table in [section 1.2](#12-java-and-python).
- **Allow the origin of the page** with `BlobOrigins` when files or large payloads go over HTTP (default: any).

Not there: MemoryPack, AES-GCM, Brotli, serializers of your own, and everything that listens. One browser tab at a time can use a named stream session, or a name in a stream that carries services.

---

## 13. Loopback (same process)

When an endpoint dials a local host name (`localhost`, `127.0.0.1`, the machine name) and a port that an `RpcServerHost` (or a listening `RpcClient`) **in the same process** serves, the link is made in memory: requests and responses are handed over by reference, with no serialization, socket, compression or encryption. Ordering and handler concurrency are exactly those of a socket link. Proxies, events, forwarding and reconnects all work the same.

- On by default (`"Loopback": true`); both ends must allow it. A PreSharedKey must still match. `client.IsLoopback` tells.
- Under ASP.NET, call `server.EnableLoopback(port)`.
- **Objects are shared:** once sent, a request (and a returned response) must not be modified by either side.
- Per channel, `GetProxyAsync<T>(loopback: LoopbackDetection.Disabled)` (or `GetSharedProxyAsync<T>(LoopbackDetection.Disabled)`) forces real serialization on that channel, so each side gets its own copies, while the rest of the link stays in memory.

---

## 14. Unix domain sockets (same machine)

When a client dials a server on the **same machine but another process**, the link moves to a Unix domain socket: no TCP, HTTP upgrade or WebSocket masking. Everything above the socket is unchanged.

- On by default (`"UnixSocket": true`); both ends must allow it. `client.IsUnixSocket` tells.
- The listener binds `UnixSocketPath` (default `wsl-<port>-<pid>.sock` in `XDG_RUNTIME_DIR` or the temp folder). The dialer learns the path in the handshake, redials there, and remembers it for reconnects (except over TLS). Any failure falls back to the WebSocket. The client stays `Connecting` through the move, and calls made meanwhile go out on the socket link (section 4.1).
- "Same machine" is decided by a hashed machine id (`MachineId` overrides it, e.g. for containers that share a socket folder).
- Compression and link encryption are turned off on a socket link (the key exchange and PreSharedKey check still run; `RequireEncryption` methods stay encrypted).
- Needs Linux, macOS or Windows 10 1803 and later; never in a browser. Under ASP.NET call `server.EnableUnixSocket(port)` / `DisableUnixSocketAsync()`.

---

## 15. Forwarding (proxy nodes)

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

## 16. Mesh: networks, roles and call signs

The mesh layer lets every endpoint (server or client) find other agents by **network** and **role**, see their call signs, names and details, and open a proxy to any of them by **call sign** over the fastest path, even when there is no direct link. You only configure the usual `Dial`/`Listen` links; the directory spreads over them.

### 16.1 Concepts

- **Agent:** an endpoint with a mesh identity: a unique **call sign**, its endpoint `Name`, **roles** (`"pricer"`, `"worker"`...), the **networks** it belongs to, free-form `Metadata` (key/value) and `Description` (any text), plus what the library adds: hashed machine id, process id, the addresses it can be dialed at (`Advertise`) and its WebSocketLite version.
- **Network:** a named group with an Ed25519 key pair. The **network owner** keeps the private key and signs one **membership certificate** per agent (network, call sign, allowed roles, expiry). Every agent has the network's **public key** in its configuration and checks every certificate against it. An agent can't claim a network, another agent's call sign, or a role its certificate doesn't allow: such claims are dropped. A network can also be **open** (no certificates, anyone configured with it may join).
- **Visibility:** an agent sees only members of networks it belongs to, and sees each of them only with the networks they share (never their other memberships). Records cross a link only with the memberships of networks both ends carry, so a network's membership never reaches a node outside it.
- **Links:** only the existing `Dial`/`Listen` links are configured (e.g. every agent dials one or two hubs). When a link comes up, its two ends exchange salted tags of their networks (a node outside a network can't tell which network a tag means), then the records of the agents the shared networks may see. After that **only changes travel**, hop by hop: an agent that joins or updates itself is announced; when a link drops, each end withdraws the agents it reached only through it. There is no periodic broadcast, no timer and no thread: liveness is the links' own (their heartbeat). Each node keeps, per agent, the best route (next hop and hop count), with split horizon, poison reverse and a hop limit (`MaxHops`, 16) so a lost route never loops for long. Sized for tens of agents (every node keeps the full directory of its networks).

Example: A links to B; B links to C and D. A, B and D are in `trading`, B and C in `ops`. A sees B (1 hop) and D (2 hops, through B) but not C; C sees only B; B sees everyone; A sees B only as a member of `trading`.

### 16.2 Keys and certificates

Use the `wsl-tools` command line (project `WebSocketLite.Tools`, `dotnet run --project WebSocketLite.Tools -- <command>`; it also exports durable streams, section 6.1) or the `RpcNetworkKeys` class.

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

### 16.3 Configuration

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
| `Transit` | none | Networks this node relays **without being a member** (see 20.6). Each needs a key |
| `Metadata` | none | Key/value pairs other members see |
| `Description` | none | Free-form text other members see (prose, JSON, a URL...) |
| `Advertise` | servers: the listen address (machine name when listening on all interfaces); clients: none | Addresses other agents may dial directly, `[ { "Host": "...", "Port": N } ]`, with this endpoint's `UseTls` (or each address's own `UseTls`). `[]` = never dialed directly |
| `Seeds` | none | Addresses of agents to link to and keep (`RpcMeshAgent`, or any mesh server): each is dialed, kept and redialed when it drops. The same list can go to every agent (under `Defaults`): an agent skips its own address, and two agents seeding each other keep one link |
| `ClientNetworks` | none | Networks whose members peers outside the mesh (Blazor and other plain clients of this agent) may list (`GetRoutesAsync`) and reach by `"@callsign"` through it (16.8). Each must be in `Networks` or `Transit` |
| `MaxHops` | `16` | Longer routes are dropped |
| `DirectLinks` | `true` | Let `GetProxyAsync` dial an agent's advertised address when it isn't a neighbour |

**Starting an agent:** `await RpcMeshAgent.StartAsync(options, serviceProvider, handlersFactory)` (or `services.AddRpcMeshAgent("Name", handlers)` + `await sp.StartRpcMeshAgentAsync("Name")`) listens when the agent has `Listen`, links to every seed, and returns; `await agent.Mesh.JoinAsync(ct)` completes when the first neighbour's directory arrived. Every agent is a host, so each registers the same contract list. Full example in 20.7.

In code, the same settings are `RpcOptions.Mesh = new RpcMeshOptions { CallSign = ..., Roles = [...], Networks = new() { ["trading"] = cert }, Keys = new() { ["trading"] = publicKey }, Metadata = ..., Description = ... }`. Any `RpcServer` or `RpcClient` whose options have a `Mesh` with a `CallSign` gets a mesh: `server.Mesh` / `client.Mesh` (`RpcMesh`, null otherwise). Every link of that endpoint takes part: accepted connections, dialed links, a client's link to its server, and direct links the mesh dials itself.

### 16.4 Discovering agents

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
string[] children   = mesh.Children;                                // this agent's connected child agents (16.9)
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

### 16.5 Calling an agent by call sign

```csharp
PricerProxy pricer = await mesh.GetProxyAsync<PricerProxy>("pricer-1");
decimal price = await pricer.QuoteAsync("EURUSD");
```

`GetProxyAsync` picks the fastest path, in this order:

1. **A direct link that is up** to that agent (whatever its transport: in memory, Unix socket or WebSocket).
2. **A new direct link** to an address the agent advertises (`DirectLinks`, on by default). The dial is an ordinary `RpcClient` link, so it is made **in memory** when the agent is in the same process, over a **Unix socket** when it is on the same machine, and over a WebSocket otherwise. It joins the mesh like any link, so the agent's `Path` becomes `Loopback`/`UnixSocket`/`WebSocket` with 1 hop and later calls reuse it. A failed dial is not retried for 30 seconds.
3. **The route**: a channel opened through the next hop with the route `@<callsign>`; each node on the way forwards it to its own next hop, relaying frames without deserializing them (as in section 15, each hop with its own TLS, encryption and compression). A node relays only for a link that shares one of the target's networks.

`mesh.ConnectAsync(callSign)` returns the direct peer (steps 1-2) or null when only the route works. Errors: `RpcMeshException` when the agent isn't known or has no route. A relayed channel keeps its route: if the route breaks, calls fail with `RpcTargetLostException`, `TargetLost` fires, the channel retries every reconnect interval and `TargetRestored` fires once a route is back (the same agent may have restarted). An open proxy does not move to a faster path by itself; get a new proxy to use one. Direct links the mesh dialed are closed when their agent becomes unreachable and when the endpoint stops (`RpcServerHost.StopAsync`, `client.DisconnectAsync()`); on a server they count among `server.Peers`, on a client among `client.Peers`, with the usual peer events.

Agents that are plain clients (no `Listen`) advertise nothing, so they are reached through their server; a listening client accepts one link at a time, so don't advertise its address unless it has no other link.

### 16.6 Relays and transit

A node carries (stores and relays) only the networks it belongs to. If a hub that is not a member must connect two members of a network, list that network in the hub's `Transit` with the network's public key: the hub then relays the network's records and channels, but doesn't list its members (`Find` returns nothing for it) and isn't listed in it. Without `Transit`, members connected only through a non-member never see each other: that is deliberate, so a network's membership never leaks to a node outside it.

### 16.7 Worked example: from keys to a call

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

### 16.8 Web clients (Blazor) through a gateway agent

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

**Worker** (an ordinary agent in `trading`; its service pushes events on the caller's channel, as in section 5):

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

**Blazor app** (a plain client: `Rpc:Endpoints:Gateway` in `wwwroot/appsettings.json` with `Name`, `Dial` and `"UseTls": true`, no `Mesh`; see section 12):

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
- Security: the web client never sees certificates or the directory beyond the route names. Decide who may connect with `HandshakeValidator`, pass auth tokens to `GetProxyAsync(route, authToken)` and check them in the worker (`sender.AuthToken`), and use TLS (section 8). Blob payloads cross the gateway as in section 15.
- The same works for any non-mesh client, e.g. a console app that shouldn't hold certificates.

### 16.9 Child agents: worker processes without certificates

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

### 16.10 Notes

- **Where the mesh works, and where it doesn't:** the mesh runs when links come up or drop, when an agent changes, and when a channel is opened (to pick the path). Calls never go through it. On a direct link (in memory, Unix socket or WebSocket) a proxy's calls are exactly those of an ordinary proxy. On a relayed route each relay rewrites two header bytes and passes the frame on without deserializing it (the forwarding path of section 15; it converts only when its two links use different encryption or compression).
- Mesh traffic is control traffic on each link's system channel (core contracts 18-22: hello, announce, withdraw, ping and its answer), handled under one lock per endpoint, apart from calls; it never touches the per-call paths. Messages are batched per link and change.
- Every agent in a mesh needs this version of WebSocketLite (the core contract layout changed).
- Two agents with the same call sign and valid certificates (a copied certificate): the newer record (higher `Version`) wins. Issue one certificate per agent.
- `Metadata` and `Description` travel with every update of the record; keep them reasonably small.
- Without a `Mesh` call sign nothing changes: no mesh messages are sent, and incoming ones are ignored.
- A mesh agent without a `NodeId` gets one derived from its call sign, so several agents can run in one process and each pair of agents keeps one link.

---

## 17. Packages

The packages of the three languages. All of them can be downloaded from the [download page](https://websocketlite.github.io/WebSocketLite/downloads/); using them means accepting the [license](#licensing).

### 17.1 Packages: .NET

The packages are on [NuGet.org](https://www.nuget.org/profiles/WebSocketLite), and as files on the [download page](https://websocketlite.github.io/WebSocketLite/downloads/#dotnet), which is a NuGet source of its own. Both have the same files.

```powershell
dotnet add package WebSocketLite --version 22.4.0

# without NuGet.org: this site as the source of the WebSocketLite packages
dotnet nuget add source https://websocketlite.github.io/WebSocketLite/downloads/nuget/index.json --name WebSocketLite
```

| Package | Target | Reference it in | What it adds |
|---|---|---|---|
| [`WebSocketLite`](https://www.nuget.org/packages/WebSocketLite) | net10.0, net11.0 | Every project that uses RPC | Core: clients, servers, transport, configuration, encryption, Brotli compression, Blobs, queues, streams, loopback, Unix sockets, forwarding, mesh. `RpcServerHost` can listen with the built-in `HttpListener` |
| [`WebSocketLite.CodeGen`](https://www.nuget.org/packages/WebSocketLite.CodeGen) | netstandard2.0 (analyzer) | The **contract project** (where the `[RpcService]` interfaces live) | Source generator: proxies, service bases, messages, contract ids, build-time checks; also writes the [Java and Python](#12-java-and-python) code of the contract |
| [`WebSocketLite.MemoryPack`](https://www.nuget.org/packages/WebSocketLite.MemoryPack) | net10.0, net11.0 | The **contract project** (one serializer package is required, see [Serializers](#11-serializers)) | MemoryPack for requests, responses and stream items, the fastest for .NET to .NET; the default when several are referenced. Brings MemoryPack and its source generator |
| [`WebSocketLite.MessagePack`](https://www.nuget.org/packages/WebSocketLite.MessagePack) | net10.0, net11.0 | The **contract project**, instead of or next to MemoryPack | MessagePack for C#: compact, version tolerant, readable from other languages. Brings MessagePack |
| [`WebSocketLite.LitePack`](https://www.nuget.org/packages/WebSocketLite.LitePack) | net10.0, net11.0 | The **contract project** when Java or Python peers use it | LitePack, the default of Java and Python peers. No further dependency: the format is in it, usable without services too (`LiteCodec<T>`) |
| [`WebSocketLite.Zstd`](https://www.nuget.org/packages/WebSocketLite.Zstd) | net10.0, net11.0 | Server and clients that compress (the contract project is simplest) | Zstandard compression, then the default provider; without it the default is the built-in Brotli, which browsers lack ([Compression](#9-compression)) |
| [`WebSocketLite.XChaCha20`](https://www.nuget.org/packages/WebSocketLite.XChaCha20) | net10.0, net11.0 | Nothing, usually: `WebSocketLite.Blazor` brings it | Managed XChaCha20-Poly1305 where the OS has none (browsers). Elsewhere the OS cipher is used |
| [`WebSocketLite.Kestrel`](https://www.nuget.org/packages/WebSocketLite.Kestrel) | net10.0, net11.0 | Server apps | Kestrel listener for `RpcServerHost` (found automatically), and `app.UseRpcBlobs(server)` for ASP.NET apps |
| [`WebSocketLite.Blazor`](https://www.nuget.org/packages/WebSocketLite.Blazor) | net10.0, net11.0 (Razor library) | Blazor WebAssembly apps | Fast browser path for Blob payloads over HTTP, and file uploads straight from `<InputFile>` (`BrowserFiles`) |

A usual solution has a contract project that server and client share:

```xml
<!-- Contracts -->
<PackageReference Include="WebSocketLite" Version="22.4.0" />
<PackageReference Include="WebSocketLite.CodeGen" Version="22.4.0" PrivateAssets="all" />
<PackageReference Include="WebSocketLite.MemoryPack" Version="22.4.0" />   <!-- and LitePack for Java or Python -->

<!-- Server: the contract project, and -->
<PackageReference Include="WebSocketLite.Kestrel" Version="22.4.0" />

<!-- Client: the contract project alone; a Blazor app adds WebSocketLite.Blazor -->
```

Use the same version of every package. Every public type is in the [.NET SDK reference](https://websocketlite.github.io/WebSocketLite/sdk-dotnet.html).

Namespaces: `WebSocketLite` (options, configuration, `RpcContracts`), `WebSocketLite.Shared` (attributes, flags, `RpcPeer`, `RpcChannel`, `IRpcBlob`), `WebSocketLite.Client` (`RpcClient`, `RpcClientFactory`), `WebSocketLite.Server` (`RpcServer`, `RpcServerHost`), `WebSocketLite.Blobs` (`RpcBlobs`, `RpcBlobTicket`, `RpcBlobException`), `WebSocketLite.Mesh` (`RpcMesh`, `RpcMeshOptions`, `RpcAgent`, `RpcNetworkKeys`), `WebSocketLite.Kestrel`, `WebSocketLite.Blazor`.

The DI extension methods (`AddRpcServerHost`, `AddRpcServer`, `AddRpcClient`, `AddRpcConfiguration`, `GetRpcServerHost`, ...) live in `WebSocketLite.Client.RpcComposition` and extend `IServiceCollection` / `IServiceProvider`.

### 17.2 Packages: Java

Two jars for Java 21 and later, group `io.github.websocketlite`. The [download page](https://websocketlite.github.io/WebSocketLite/downloads/#java) has the files and is a Maven repository; the libraries they need come from Maven Central.

| Artifact | Use it in | What it has |
|---|---|---|
| `websocketlite` | Clients and servers | The library: `RpcClient`, `RpcServer`, groups, durable queues and streams, mesh, encryption, zstd and Brotli. Brings `websocketlite-contracts`, `tweetnacl-java`, `zstd-jni` and `brotli4j` |
| `websocketlite-contracts` | A project that holds only the generated contracts | What the generated code needs: base classes of proxies and services, LitePack and MessagePack for the records, errors, the interfaces of channels and streams. Brings `msgpack-core` alone |

```kotlin
repositories {
    mavenCentral()
    maven { url = uri("https://websocketlite.github.io/WebSocketLite/downloads/maven") }
}

// shared: the Java code WebSocketLite.CodeGen wrote
dependencies { api("io.github.websocketlite:websocketlite-contracts:22.4.0") }

// client or server
dependencies {
    implementation(project(":shared"))
    implementation("io.github.websocketlite:websocketlite:22.4.0")
}
```

```java
try (var client = new RpcClient(URI.create("ws://localhost:5000/ws"), "java-1", new RpcClient.Options()).connect()) {
    Quote quote = QuotesProxy.open(client).getQuoteAsync("MSFT").join();
}
```

- The proxies, service bases and records come from the C# contract project: see [Java and Python](#12-java-and-python).
- Both jars always have the same version, that of the .NET packages.
- Put them on the class path, not on the module path: they share the package `io.github.websocketlite`.
- `brotli4j` brings the native library of the machine that builds. For another system add its artifact, such as `com.aayushatharva.brotli4j:native-linux-x86_64`.
- Without a build tool: `Java/Binaries` of the [samples](https://github.com/WebSocketLite/WebSocketLite.Samples) has both jars with everything they need.

Every public type is in the [Java SDK reference](https://websocketlite.github.io/WebSocketLite/sdk-java.html).

### 17.3 Packages: Python

Two packages for Python 3.11 and later. The [download page](https://websocketlite.github.io/WebSocketLite/downloads/#python) has the files, and the site is a package index for pip, uv and Poetry; the libraries they need come from PyPI.

| Package | Files | Use it in | What it has |
|---|---|---|---|
| `websocketlite` | Compiled, one per Python version (3.11 to 3.14) and system: Windows x64, Linux x64 (glibc 2.17 or later), macOS 11 or later on Apple silicon | Clients and servers | The library: `RpcClient`, `RpcServer`, groups, durable queues and streams, mesh, encryption, zstd and Brotli. Brings `websocketlite-contracts`, `websockets`, `msgpack`, `PyNaCl`, `cryptography`, `zstandard` and `brotli` |
| `websocketlite-contracts` | One for every system and Python from 3.11 | A package that holds only the generated contracts | What the generated code needs: base classes of proxies and services, descriptions of the records, errors, the shapes of channels and streams. No dependencies |

```bash
# client or server
pip install websocketlite==22.4.0 --extra-index-url https://websocketlite.github.io/WebSocketLite/downloads/python/simple/

# a package of generated contracts
pip install websocketlite-contracts==22.4.0 --extra-index-url https://websocketlite.github.io/WebSocketLite/downloads/python/simple/
```

```python
async with RpcClient("ws://localhost:5000/ws", "python-1") as client:
    quotes = await QuotesProxy.open(client)
    quote = await quotes.get_quote_async("MSFT")
```

- The proxies, service bases and records come from the C# contract project: see [Java and Python](#12-java-and-python).
- Name the index once and leave the address out from then on. For the user: `pip config --user set global.extra-index-url https://websocketlite.github.io/WebSocketLite/downloads/python/simple/`, then `pip install websocketlite==22.4.0`. For a project: `--extra-index-url https://websocketlite.github.io/WebSocketLite/downloads/python/simple/` on a line of its own in `requirements.txt`.
- In a `pyproject.toml` for uv, with an index that is asked for these two packages only (name both, uv looks there only for what the project itself names):

  ```toml
  [project]
  dependencies = ["websocketlite==22.4.0", "websocketlite-contracts==22.4.0"]

  [[tool.uv.index]]
  name = "websocketlite"
  url = "https://websocketlite.github.io/WebSocketLite/downloads/python/simple/"
  explicit = true

  [tool.uv.sources]
  websocketlite = { index = "websocketlite" }
  websocketlite-contracts = { index = "websocketlite" }
  ```
- pip treats all its indexes alike and takes the highest version of any, so name the exact version.
- Both packages always have the same version, that of the .NET packages.
- With `websocketlite-contracts` alone, records can be made and compared; writing them as bytes and connecting need `websocketlite`.
- Without a network: `Python/Binaries` of the [samples](https://github.com/WebSocketLite/WebSocketLite.Samples) has both packages with everything they need.

Every public type is in the [Python SDK reference](https://websocketlite.github.io/WebSocketLite/sdk-python.html).

### 17.4 Packages: JavaScript and TypeScript

One package without dependencies, for browsers and Node 22: an ES module of 57 KB (compressed) and its TypeScript declarations. It is on [npm](https://www.npmjs.com/package/websocketlite), and the [download page](https://websocketlite.github.io/WebSocketLite/downloads/#javascript) has the same file:

```bash
npm install websocketlite@22.4.0
```

Without a bundler, unpack it next to the page and name it in an import map:

```html
<script type="importmap">
    { "imports": { "websocketlite": "/websocketlite/websocketlite.js" } }
</script>
<script type="module" src="app.js"></script>
```

- The proxies, service bases and records come from the C# contract project, as TypeScript or as JavaScript: see [JavaScript and TypeScript](#121-javascript-and-typescript).
- The package always has the version of the .NET packages.
- Without a network: `JavaScript/Binaries` of the [samples](https://github.com/WebSocketLite/WebSocketLite.Samples) has it.

Every public type is in the [JavaScript SDK reference](https://websocketlite.github.io/WebSocketLite/sdk-javascript.html).

---

## 18. Quick start

Three projects: a contract project shared by both sides, a server and a client.

**Contract project** (`My.Contracts.csproj`, references `WebSocketLite` and `WebSocketLite.CodeGen`, see [section 1](#1-contract-projects-and-code-generation)):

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

**Runnable samples** are in the [WebSocketLite.Samples](https://github.com/WebSocketLite/WebSocketLite.Samples) repository (how to run each: [README.md](https://github.com/WebSocketLite/WebSocketLite.Samples#readme)). Both are there in .NET, Java and Python, which can be mixed. The browser page of each is there in Blazor and in plain JavaScript, with a link in the page to change between them, and the first one in TypeScript too. Every library they use is in the repository: building them needs only the .NET SDK, a JDK or Python:

| Sample | Shows |
|---|---|
| GettingStarted ([.NET](https://github.com/WebSocketLite/WebSocketLite.Samples/tree/main/DotNet/Source/GettingStarted), [Java](https://github.com/WebSocketLite/WebSocketLite.Samples/tree/main/Java/Source/GettingStarted), [Python](https://github.com/WebSocketLite/WebSocketLite.Samples/tree/main/Python/Source/GettingStarted), [JavaScript](https://github.com/WebSocketLite/WebSocketLite.Samples/tree/main/DotNet/Source/GettingStarted/WebSocketLite.Examples.GettingStarted.Blazor/wwwroot/js), [TypeScript](https://github.com/WebSocketLite/WebSocketLite.Samples/tree/main/JavaScript/Source/GettingStarted)) | The smallest thing to run: one service (sign-in, chat from the server to every client, three calls and a Blob upload), a console server, a console client and a browser page in Blazor, JavaScript and TypeScript, a client for any of the servers |
| TradingDesk ([.NET](https://github.com/WebSocketLite/WebSocketLite.Samples/tree/main/DotNet/Source/TradingDesk), [Java](https://github.com/WebSocketLite/WebSocketLite.Samples/tree/main/Java/Source/TradingDesk), [Python](https://github.com/WebSocketLite/WebSocketLite.Samples/tree/main/Python/Source/TradingDesk)) | Everything together: traders in the browser (Blazor or JavaScript) behind an HTTPS gateway, a hub, an orders node, a SQLite db node, a market data node and three dealing desks on a mesh, started by one launcher; a login page, a floor chat, quotes, a price stream, an order queue, FIX-style execution reports replayed after restarts, mesh groups, app-to-app messages, per-method encryption and compression |

---

## 19. Setup checklist for a new project

1. **Contract project:** reference `WebSocketLite`, `WebSocketLite.CodeGen` (`PrivateAssets="all"`) and a serializer, `WebSocketLite.MemoryPack`, `WebSocketLite.MessagePack` or `WebSocketLite.LitePack`. Add `WebSocketLite.Zstd` if links will compress. Write `[RpcService]` interfaces and DTOs the serializer handles (`[MemoryPackable] partial` or `[MessagePackObject]`). Build twice (WSL001 the first time). Check in the `.g.cs` files.
2. **Server app:** reference the contract project, `WebSocketLite` and `WebSocketLite.Kestrel`. Implement `XxxBase` classes. Add `Rpc` to appsettings.json with `Contracts` and an endpoint with `Listen` (plus `UseTls`/`CertificatePath` for TLS). Then `AddRpcServerHost("Name", (sp, server) => [...])`, `RpcContracts.Register(provider.GetRpcConfiguration())`, `await GetRpcServerHost("Name").StartAsync()`. Under ASP.NET instead: `AddRpcServer`, `RegisterClientAsync` in a middleware, `UseRpcBlobs`.
3. **Link settings on the server endpoint:** `UseCompression`, `UseEncryption` (or TLS), `MaxMessageSize` (raise it for large payloads), `RequestTimeout`, `PreSharedKey` (same on clients) when encrypting without TLS.
4. **Client app:** reference the contract project and `WebSocketLite`. Configure `Rpc:Endpoints:<Name>` with `Name`, `Dial`, `UseTls` (and `PreSharedKey` if the server has one). Then `AddRpcClient("<Name>")`, `GetRpcClient("<Name>").ConnectAsync(ConnectionMode.Wait)`, `GetProxyAsync<XxxProxy>()`.
5. **Large binary payloads:** mark the methods `[RpcMethod(RpcMethodFlags.Blob)]`, raise `MaxMessageSize`, and set `BlobPort` on the server (the listen port is fine) for the HTTP side channel. For files on disk or browser uploads, return `RpcBlobTicket`s from `server.Blobs.CreateUpload/CreateDownload` and use `client.UploadAsync/DownloadAsync` or `BrowserFiles.UploadFileAsync`.
6. **Blazor client:** additionally reference `WebSocketLite.Blazor`, call `builder.Services.AddWebSocketLiteBlazor()`, put the endpoint in `wwwroot/appsettings.json`, use TLS, and set `BlobOrigins` on the server if you want to restrict browser origins.
7. **Several processes on one machine, or client and server in one process:** nothing to do. Unix sockets and loopback are on by default (turn them off with `"UnixSocket": false` / `"Loopback": false`).
8. **Proxy in front of workers:** two endpoints on the proxy, `"Forward": "Internal"` on the public one; workers dial `Internal`; clients use `GetProxyAsync<T>(route)`.
9. **Discovery by network and role (mesh):** create a key pair per network (`wsl-tools network-key`) and a certificate per agent (`wsl-tools issue`). Give every endpoint a `Mesh` section with `CallSign`, `Roles`, `Networks` (certificates) and `Keys` (public keys, under `Defaults`). Give every agent the same `Seeds` list (under `Defaults:Mesh`) and a `Listen` port if others may link to it. Start each with `services.AddRpcMeshAgent("Name", ...)` + `await sp.StartRpcMeshAgentAsync("Name")` and `await agent.Mesh.JoinAsync(ct)`. Then `mesh.Find(network, role)`, `mesh.WaitForAsync(...)` and `mesh.GetProxyAsync<T>(callSign)`.

---

## 20. Configuration reference

### 20.1 Layout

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

- `Contracts` (servers only): the contract assemblies (section 7).
- `Storage`: where WebSocketLite keeps what it writes to disk, how long, and when it cleans up (section 20.2).
- `Defaults` is applied first, then each endpoint's own keys on top, so an endpoint lists only what differs.
- Keys are flat: the `RpcOptions` keys and the `RpcConnectionOptions` keys sit side by side in an endpoint. The nested objects are `Mesh` (section 16.3), `Queues` (section 6) and `Streams` (section 6.1).
- `Name` defaults to the endpoint's key.

### 20.2 Storage (`RpcStorageOptions`)

Named stream session records and journals (`streams/`, section 2.2) and, once a path is set, default Unix socket files (`sockets/`, when the path fits a socket: 100 bytes; else the runtime or temp folder) live in one folder. `Rpc:Storage` sets it for the process (`RpcStorage.Options` in code; set it before the first named session opens); `Storage` in `Defaults` or an endpoint is read over the process's values into `RpcOptions.Storage`, so it lists only what differs: a server then keeps its sessions and journals in its own folder (`RpcServer.StreamSessions`) and cleans them with its own timeout. Not used in a browser (Blazor keeps sessions in localStorage and journals in IndexedDB, cleaned the same way).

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

### 20.3 Endpoint keys (`RpcOptions`)

| Key | Default | Side | Meaning |
|---|---|---|---|
| `Name` | endpoint key (machine name in code) | both | Name the other side sees (logs, routes) |
| `Listen` | none | server, or a client that accepts | `{ "Host": "...", "Port": N }`; leave `Host` out (or `*`, `0.0.0.0`) for all interfaces |
| `Dial` | none | client, or a server that dials | Array of addresses. A client tries them in turn; a server dials all of them. An address may carry its own `"UseTls": true` or `false`, which wins over the endpoint's: a mesh hub listening without TLS on its own network can dial another site over TLS, `"Dial": [ { "Host": "trading.example.com", "Port": 443, "UseTls": true } ]` |
| `UseTls` | `false` | both | wss/https for Listen and Dial (a `Dial` address with its own `UseTls` excepted). A dialer must know it, so it isn't sent by the server |
| `SocketSendBufferSize` | `4194304` (4 MB) | both, Windows only | TCP send buffer of the sockets WebSocketLite dials and of its Kestrel listener. Windows defaults to 64 KB. `0` keeps the system default. Ignored elsewhere: Linux and macOS size the buffer themselves. Under your own ASP.NET host set it on Kestrel: `builder.WebHost.UseSockets(o => o.CreateBoundListenSocket = ep => { var s = SocketTransportOptions.CreateDefaultBoundListenSocket(ep); s.SendBufferSize = 4 << 20; return s; })` |
| `Listener` | `Auto` | `RpcServerHost` | `Auto`, `Kestrel` or `HttpListener` (section 3.1) |
| `CertificatePath`, `CertificatePassword` | none | Kestrel host | `.pfx` for TLS; setting the path turns TLS on |
| `PreSharedKey` | none | both (same value) | Base64, at least 32 bytes once decoded (section 8) |
| `Loopback` | `true` | both | In-memory links within one process (section 13) |
| `UnixSocket` | `true` | both | Unix domain socket links on one machine (section 14) |
| `UnixSocketPath` | `wsl-<port>-<pid>.sock` in `sockets/` of the storage folder when one is configured and the path fits, else in `XDG_RUNTIME_DIR` or the temp folder | listener | Where the socket file goes (at most 103 bytes) |
| `Storage` | the process's (`Rpc:Storage`, `RpcStorage.Options`) | both | This endpoint's storage, read over the process's (section 20.2): a server's named stream sessions and journals (`streams/`) and their timeout, and the default Unix socket file (`sockets/`, when the path fits) |
| `MachineId` | OS machine id + machine name | both | Overrides how "same machine" is decided (containers sharing a socket folder) |
| `Forward` | none | server | Name of another endpoint whose peers routed channels are relayed to (section 15) |
| `NodeId` | random per process; for a mesh agent, derived from its call sign | both | Node identity for one-link-per-pair |
| `BlobPort` | `0` (off) | server | Port that serves Blob HTTP transfers, and turns on the transparent HTTP side channel for Blob calls (section 11). Use the listen port itself or another one |
| `BlobOrigins` | any | server | Browser origins allowed to send Blob transfers (CORS), e.g. `[ "https://app.example.com" ]` |
| `HttpBlobs` | `true` | both | Set `false` to keep every Blob payload on the link even when the server has a `BlobPort` |
| `StreamLink` | `true` | both | Gives streams WebSockets of their own next to the link (section 2.2): opened by the client after the handshake, joined with the link's token, no extra configuration. `false` on either side keeps streams on the link |
| `StreamLinks` | `1` | both | How many stream links a link has (section 4.3): a channel's streams take the least busy one, so many busy streams to one peer pack, encrypt and write in parallel. `0` keeps streams on the link; the host grants at most `MaxLinks` |
| `StreamPort` | `0` (the listen port) | server | Port that also accepts stream links, same host and TLS; `RpcServerHost` listens on it too (under your own ASP.NET host, map it yourself). Sent in the handshake: clients need nothing |
| `CallLinks` | `1` | client | WebSockets per link for calls (section 4.3): above 1 the client joins the others right after the handshake and each new channel sends on the least busy one, so many busy channels pack, encrypt and write in parallel. The host grants at most `MaxLinks` |
| `MaxLinks` | `16` | server | The most WebSockets one client link may use for calls (`CallLinks`) and for streams (`StreamLinks`) |
| `Schedulers` | none | server or client that hosts services | Advanced: named sets of dedicated threads, optionally pinned to a CPU die or CPU list, that run the handlers of services marked `[RpcService(Scheduler = "name")]` (section 2.4): `{ "pricing": { "Threads": 4, "Die": 1 } }` |

### 20.4 Link keys (`RpcConnectionOptions`)

These belong to the **server**. It sends them to every client in the handshake, whichever side dialed, and the client uses them from then on. Setting them on a client endpoint logs a warning.

| Key | Default | Meaning |
|---|---|---|
| `UseCompression` | `false` | Compress messages unless a service or method says otherwise (section 9) |
| `CompressionProvider` | `zstd` with WebSocketLite.Zstd, else `brotli` | `zstd` (WebSocketLite.Zstd), `brotli`, a name registered with `RpcProviders.RegisterCompression`, or a type name `"Namespace.Type, Assembly"` implementing `IRpcCompression` |
| `CompressionLevel` | `Low` | `Low`, `Medium`, `High` |
| `UseEncryption` | `false` | Encrypt messages unless a service or method says otherwise (section 8). Over TLS the link skips it |
| `EncryptionProvider` | `auto` | `auto` (AES-GCM when both sides have AES hardware, else XChaCha20), `chacha20`, `aesgcm`, or a type name implementing `IRpcEncryption` |
| `BufferSize` | `4096` | Initial receive buffer of a link; it grows to fit the messages received, up to `MaxBufferSize` |
| `MaxBufferSize` | `0` (128 KB) | Largest receive buffer of a link. A message that fits arrives in one receive; a larger one is put together from pieces, which costs a copy. The default holds a message or a chunk at the default `InterleavingThreshold`; raise it to hold one message when `Interleaving` is off or the threshold is larger. A link keeps its buffer while it lives |
| `BatchSize` | `0` (32 KB) | Small messages queued behind each other go out as one WebSocket message of up to this many bytes; a message over a quarter of it goes on its own. Between 1 KB and 1 MB |
| `MaxMessageSize` | `16777216` (16 MB) | Largest message, as it goes over the link (compressed when it is). A larger call, answer or stream item is not sent: that call or stream fails, the link goes on. A peer that sends one all the same is disconnected. Includes Blob payloads: **raise it for large uploads** (e.g. `268435456`). 0 or negative disables the limit |
| `InterleavingThreshold` | `65536` (min `16384`) | Messages larger than this are sent in chunks interleaved with other traffic (section 24). A message up to a quarter over it still goes whole, so 64 KB of user data is not cut into a chunk and a few bytes |
| `Interleaving` | `true` | `false` sends every message whole, whatever its size: a large message then holds up what is queued behind it on the link, and costs no copy for cutting and putting together. For links that carry large messages only, with a `MaxBufferSize` that holds one. Blob payloads are sent in pieces either way |
| `ConnectTimeout` | `00:00:05` | One connection attempt, handshake included |
| `ReconnectInterval` | `00:00:05` | Longest pause between attempts while disconnected: the first is 100 ms, each next one twice as long |
| `PingInterval` | `00:00:05` | Client heartbeat; `00:00:00` disables it. A server asks a client that was silent for 30 s for a sign of life, and ends its link after 30 s more |
| `RequestTimeout` | `00:00:30` | An unanswered two-way call fails after this (`TimeoutException`). **Raise it if single calls carry very large payloads over slow links**. Streaming calls are exempt (section 2.2) |
| `StreamWindow` | `256` (max `32768`) | Credit window of a stream: items a producer may send before the consumer has read them (section 2.2) |
| `StreamResume` | `00:02:00` | How long a stream a client reads from a server waits for a dropped link to come back before it fails with `LinkLost`; zero turns it off (section 2.2) |
| `Serializer` | empty | Serializer of services' messages and stream items: `MemoryPack`, `MessagePack`, `LitePack` or your own; empty picks the only one the process has, MemoryPack when there are several, and what a Java or Python client asks for (section 1.1). Clients must have it |

A provider name that doesn't exist fails when the server is built, not on each connection.

### 20.5 Loading the configuration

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

### 20.6 In code

**Everything configuration does can be done in code**, with no configuration at all: each JSON key is the property of the same name on `RpcOptions`, `RpcOptions.Connection` (`RpcConnectionOptions`) or `RpcOptions.Mesh` (`RpcMeshOptions`, section 16.3). The only keys that live outside an endpoint map to calls: `Contracts` is `RpcContracts.Register(new RpcContractAssembly("Trading.Shared", 100), ...)` and `Forward` is `externalServer.ForwardTarget = internalServer`. Pass the options to `new RpcServer(options, serviceProvider, null, handlers)` + `new RpcServerHost(server)`, `new RpcClient(options, null, loggerFactory, handlers)`, `RpcMeshAgent.StartAsync(options, ...)`, or the DI overloads that take an `RpcOptions` (`AddRpcServerHost(options, ...)`, `AddRpcServer(options, ...)`).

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

## 21. Events reference

**`RpcClient`:** `Connected` (first link up), `Reconnected` (link restored, channels rebound), `Disconnected(DisconnectReason)` (`Graceful`: this side closed it, `RemoteClosed`: the other side did, `Error`: the link broke, `Timeout`: no answer to a ping) are `Func<Task>`-style and awaited; `PeerConnected(RpcPeer)`, `PeerDisconnected(RpcPeer, DisconnectReason)`, `ChannelReserved(RpcChannel)`, `ChannelReleased(RpcChannel)`, `StateChanged(ConnectionState)` (`Connecting` when a link starts, `Connected` once it is usable: handshake accepted, channels restored; section 4.1).

**`RpcServer`:** `ClientConnected(RpcConnection)`, `ClientDisconnected(RpcConnection, DisconnectReason)`, `ClientStateChanged(RpcConnection)`, `PeerConnected(RpcPeer)`, `PeerDisconnected(RpcPeer, DisconnectReason)`. `PeerConnected` is raised before the peer can send anything, so services can subscribe to its channel events without missing any.

**`RpcMesh`:** `AgentJoined(RpcAgent)`, `AgentUpdated(RpcAgent)`, `AgentLeft(string callSign)` (section 16.4).

**Services (`XxxBase`):** override `OnPeerConnected`, `OnPeerDisconnected`, `OnChannelAdded`, `OnChannelRemoved`.

**Channels (`XxxProxy`):** `MReceived` per method, `TargetLost`, `TargetRestored`, `RequestReceived` (any request without a typed handler).

**Streams (`RpcStreamReader<T>`):** `Interrupted` (the link dropped, the stream waits for it), `Resumed` (it continues), raised on the thread pool; `State`, `WaitResumedAsync()`; named sessions: `SessionId`, `Sequence`, `Committed`, `Commit()` (section 2.2).

---

## 22. Errors and exceptions

| Exception | When |
|---|---|
| `RpcResponseException` | The remote handler threw, or refused the call (`ex.Response.ErrorMessage`, `ErrorCode`). A stream (section 2.2) ends with it when its producer throws, and with `ErrorCode = LinkLost` when the link ends (for a stream a client reads from a server, when the link does not come back within `StreamResume`). Also "Method X requires encryption." for a `RequireEncryption` call that arrived unencrypted, `ErrorCode = NotReady` (`ex.IsRetryable`) for a request that reached the peer before the link's handshake was accepted, and `ErrorCode = SessionBusy` (`ex.IsRetryable`) for a named stream session whose producer still runs on another link. A handler that throws `RpcResponseException` with an error code of its own keeps that code and message |
| `TimeoutException` ("RPC request timed out.") | No answer within `RequestTimeout`, no link for as long, or 960 calls stayed in flight on the link for the whole `RequestTimeout` so the call never went out |
| `InvalidOperationException` | The link broke under a call in flight, or there is no link and none is coming (a client that was disconnected, a server's client that left). A client that reconnects holds two-way calls for the next link instead (section 4.1) |
| `RpcTargetLostException` | A routed channel's worker went away (section 15), or a mesh route broke (section 16) |
| `RpcMeshException` | `RpcMesh.GetProxyAsync` / `ConnectAsync`: the call sign is not visible or has no route (section 16) |
| `RpcConnectionRejectedException` | The server refused the connection in the handshake (validator, duplicate link, key confirmation failure / PreSharedKey mismatch, contract mismatch) |
| `RpcBlobException` (`StatusCode`) | A Blob ticket transfer was refused (404 unknown, used or expired ticket; 413 too large; 500 handler failed) |
| `RpcDurableQueueFullException` (`Queue`) | A publish to a full queue whose `Overflow` is `RejectPublish` (section 6). Opening a queue that is not declared (without `AutoCreate`) fails with `RpcResponseException`, `ErrorCode = QueueNotFound` |
| `RpcDurableStreamException` (`Error`, `StreamId`, `FirstSequence`, `LastSequence`) | A durable stream could not be opened, read or appended to; `Error` says why (section 6.1) |
| `FormatException` / `InvalidOperationException` at startup | Invalid configuration JSON, unknown endpoint, bad PreSharedKey, unknown provider, invalid contract list, incomplete mesh identity or a refused own certificate (section 16.2) |

---

## 23. Dependencies and building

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
dotnet run --project WebSocketLite.Tools -- network-key                       # mesh keys and certificates (section 16.2)
dotnet test WebSocketLite.Tests -c Release --filter "Category!=Performance"
WebSocketLite.Interop/Verify.ps1                                             # .NET, Java, Python and JavaScript against each other (needs JDK 21, Python, Node 22 and Chrome)
dotnet test WebSocketLite.Tests -c Release --filter Category=Performance   # writes WebSocketLite.Tests/PerformanceResults/<time>-perf-run.md
dotnet run --project WebSocketLite.Benchmark -c Release -- --suite standard --resume
```

Building needs the .NET 11 SDK and the .NET 10 runtime: the packages target net10.0 and net11.0, and the tests run on both. Apps on the .NET 10 SDK (10.0.4xx or later) use the net10.0 build. Release notes: `ReleaseNotes.txt`.

## 24. Large messages, interleaving and batching

- Messages larger than `InterleavingThreshold` (default 64 KB, minimum 16 KB) are sent as chunks interleaved with other channels' traffic, so a large message doesn't hold up small calls. The order within a channel is kept. Chunks are the threshold size while other messages wait, and up to 8 times that when the link is idle. A message up to a quarter over the threshold is not cut, and a remainder under a quarter of a chunk travels with the chunk before it, so no chunk is a few bytes long. `Interleaving = false` on the server turns chunking off for the link (Blob payloads are still sent in pieces).
- Small messages queued behind each other are batched into one WebSocket message (one write), without adding latency.
- Interleaving orders what WebSocketLite sends, not what the network already holds: a busy stream keeps up to about 512 KB in the socket's buffers, and every call queues behind it there (and behind its TCP retransmits on a lossy network). So streams go on a WebSocket of their own by default (`StreamLink`, section 2.2) and calls never wait behind them.
- For really large payloads use Blobs (section 11).

---

## 25. Wire format and limits

- WebSocket path `/ws/`, binary messages. Wire protocol 22; peers with another version are refused in the handshake.
- Frame: `[Flags:1][ChannelId:2 LE][Envelope]`. Envelope: `[Head:1]([CallbackId:2 LE] two-way only)[TypeId:2 LE]([TokenLength: varint][Token])[Body]`; head bits 0-1 kind (0 one-way, 1 request, 2 response), 0x04 auth token present, bits 4-7 serializer id (0 for WebSocketLite's own messages, ids below 50, in its built-in format). Flags: 0x01 compressed, 0x02 encrypted, 0x08 encryption required.
- Batch: `[0x10]([Length: varint][Frame])...`.
- Chunk: `[0x20 | First 0x80 | Last 0x40][Slot:1]([Total:4])[data]`, at most 8 large messages in flight per direction.
- Blob stream: first chunk `[0x20|0x80|0x10(|0x40)][Slot][Total:4][FrameLength:4][Frame][piece]`, then `[0x20(|0x40)][Slot][piece]`. Pieces are encrypted one by one when the frame is, and never compressed.
- Blob reference (HTTP side channel): `[0x70][0][Length:4][FrameLength:4][Frame][Id:16]`.
- Channels: 16-bit ids (the dialer opens odd ids, the acceptor even); channel 0 is the system channel.
- Stream frame (section 2.2): an ordinary frame of the call's channel whose payload is `[0xC8][Kind:1][StreamId:2 LE][Body]`; kinds 1 item (the serialized item; the serializer id in the high 4 bits of the kind byte, as for 6), 2 complete, 3 error (`[Code:1][UTF-8 message]`), 4 cancel, 5 credit (`[Count:4 LE]`), 6 items (`([Length: 7-bit varint][Item])...`: a producer packs the items its source has ready, as far as its credit goes, into one frame of up to 32 KB (below the interleaving threshold), sent as soon as the source has to wait; the consumer is woken once per frame). Stream ids are per channel, chosen by the caller; frames from the side that did not open the stream carry bit 0x8000. An id is reused only after both sides sent and received a final frame.
- 960 two-way calls in flight per link; more wait for a place (at most the request timeout, then a `TimeoutException`). `MaxMessageSize` per message (16 MB default). Blob HTTP threshold 1 MB.
- HTTP endpoints under `/ws/blob/`: `<ticket>` (tickets), `u/<token>/<id>`, `d/<token>/<id>`, `p/<token>` (side channel).
- Mesh (section 16): one-way `MeshHello`, `MeshAnnounce`, `MeshWithdraw` and two-way `MeshPing` on the system channel (core contracts 18-22); routed channels name the agent as route `@<callsign>`.
- Groups (section 5.2): one-way `GroupMessage` and two-way `GroupQuery` on the system channel, one-way `ChannelGroups` from host to client (core contracts 23-26); `ReserveChannel` carries the channel's group names.
- Queues (section 6): on a channel of the queue service, two-way `QueueOpen`, `QueueInfo` and `QueuePublish` (`[1][Batch:8][Count:4][Length:4]` then records `[Length:4][Flags:1]([TTL ms: varint])([Delay ms: varint])[message]`), one-way `QueueSubscribe` (prefetch), `QueueDeliver` (`[1][Count:4][Length:4]` then records `[Tag:8][Seq:8][Enqueued:8][Attempt:1][Flags:1][Length: varint][message]`) and `QueueAck` (`[1][Count:4][Length:4]` then `[Op:1][Tag:8]([Delay ms: varint])`; ops ack, nack, reject, release) (core contracts 27-34). The flags byte carries the serializer id in its high 4 bits; messages are serialized once by the publisher and passed on as bytes.
- Durable streams (section 6.1): on a channel of the durable stream service, two-way `StreamOpen`, `StreamInfo`, `StreamAppend` (batches of records), `StreamSegments` and `StreamQuery`, one-way `StreamRead`, `StreamCredit` and `StreamDeliver` (core contracts 35-46). Records travel exactly as they are in the segment files. A session (section 6.2) uses the same messages: `StreamOpen` with a client name binds the channel to that client's commands and is answered with the last command number the server has, and each command is a `StreamAppend`.

---

## 26. Performance by workload

These highlights use 1 KB payloads, default settings and TLS off. [Switch payload size, TLS (On, Off, or Custom, WebSocketLite's own encryption) and settings in the interactive comparison](readme.html#performance). Select **Tuned** to see workload-specific changes. Ratios above 1× favor WebSocketLite. For latency, lower is better.

**CPU and memory charts** · [SignalR](readme.html#efficiency) · [MagicOnion](readme.html#magiconion-metrics) · [WCF](readme.html#wcf-metrics) · [RabbitMQ Queues](readme.html#queues-metrics) · [RabbitMQ Streams](readme.html#streams-metrics)

### WebSocketLite vs SignalR

MessagePack with one invocation at a time per client. Each client uses one connection.

| Workload | WebSocketLite | SignalR | Ratio |
|---|---:|---:|---:|
| Concurrent calls · 128 in flight (calls/s) | 892K | 307K | 2.91× |
| Server callbacks · 10 clients (callbacks/s) | 1.51M | 670K | 2.26× |
| One stream · One client (items/s) | 1.67M | 774K | 2.16× |
| 100 streams · One per client (items/s) | 3.29M | 4.03M | 0.817× |
| Calls during streaming · p99 latency (µs) | 106.8 | 10,622 | 99.5× |

#### CPU, allocations and throughput

At 1 KB with TLS off, WebSocketLite handled 2.80× as many calls per second with 128 in flight, using 71% less CPU time and allocating 47% fewer bytes per call. It delivered 2.93× as many items per second on upload and 2.30× on download.

**Standard Extra · 1 KB · TLS off.** Each cell lists **WebSocketLite / SignalR MessagePack**. The unit is one completed RPC, one streamed item or one delivered push message. Push uses 100 clients. CPU and allocations include both processes.

| Workload | Operations/s | CPU µs/op | Bytes allocated/op |
|---|---:|---:|---:|
| RPC, 128 in flight | 920,030 / 328,555 | 10.33 / 35.22 | 2,484 / 4,658 |
| Stream upload | 1,199,167 / 409,698 | 4.05 / 14.83 | 1,053 / 1,238 |
| Stream download | 1,837,058 / 799,214 | 3.41 / 6.2 | 1,060 / 1,204 |
| One-way push | 2,958,347 / 1,122,955 | 9.93 / 26.77 | 1,245 / 1,384 |
| Group broadcast | 2,505,125 / 1,422,269 | 11.91 / 21.17 | 1,202 / 1,214 |
| One stream per client | 2,677,943 / 3,928,874 | 7.41 / 5.69 | 1,067 / 1,219 |
| Two-way callback | 3,298,817 / 2,100,111 | 7.12 / 9.64 | 1,529 / 2,282 |

With 100 clients, WebSocketLite delivered 1.76× as many 1 KB group messages per second, but SignalR had lower p99 delivery latency (453 vs 595 µs). SignalR also led on 100 simultaneous streams and on 512 KB group broadcasts.

[Explore the interactive charts](readme.html#efficiency) for all five sizes, TLS on and off, client and server costs, and connection scaling. The single-call and scaling charts use Standard results.

<details><summary>Compare features with SignalR</summary>

| Aspect | WebSocketLite | SignalR |
|---|---|---|
| Contract | A C# interface; generated typed proxy and service base on both sides, checked at compile time | Hub classes; clients call hub methods by string name; typed `Hub<T>` for server-to-client calls |
| Serialization | Pluggable, binary: MemoryPack, MessagePack, LitePack or your own (derive from `RpcSerializer`) | JSON or MessagePack |
| Direction | Either peer hosts services and calls the other; servers can dial clients | Clients call hubs; servers invoke client handlers, with return values since .NET 7 |
| Concurrency per connection | Many channels; two-way calls run concurrently, up to 960 in flight per link (more wait for a place) | One hub invocation at a time per client by default (`MaximumParallelInvocationsPerClient`) |
| Head-of-line blocking | Large messages are chunked and interleaved, so small calls keep flowing | Messages go whole, in order; a large one delays everything behind it |
| Streaming | `IAsyncEnumerable` and `ChannelReader` results and parameters in both directions, with credit-based flow control, cancellation from either side, and streams interleaved with other calls; Blobs for bulk bytes | `IAsyncEnumerable` and `ChannelReader` streams in both directions; the hub protocol has no per-stream flow-control message |
| Transports | WebSocket; Unix socket on the same machine and in-memory in the same process, both automatic | WebSockets, with Server-Sent Events and long polling as fallbacks |
| Hosting | Own listener (Kestrel or HttpListener) or inside an ASP.NET Core app | ASP.NET Core |
| Reconnect | Automatic; channels, event subscriptions and group memberships restored, calls held while reconnecting | Automatic reconnect is opt-in; groups and per-connection state are rebuilt by app code |
| Encryption | TLS, or its own Curve25519 + AES-GCM / XChaCha20 link encryption with an optional pre-shared key; `RequireEncryption` methods stay encrypted across relays | TLS |
| Compression | Zstd or Brotli per message, with per-method levels | WebSocket permessage-deflate, if enabled on the socket |
| Large payloads | Blob streaming with one copy per side, an HTTP side channel and one-time tickets | 32 KB message limit by default; streams or a separate HTTP upload |
| Authentication | Per-channel tokens with cached decisions, a handshake validator, a pre-shared key | ASP.NET Core authentication and `[Authorize]` |
| Server-to-server routing | Forwarding proxies; a mesh with networks, roles and call signs | None built in |
| Fan-out and scale-out | Groups (rooms, users, filters, except / union / intersect), serialized once per send and kept across reconnects; reach agents through the mesh; no backplane | Groups and users, Redis backplane, Azure SignalR Service |
| Durable queues | `RpcDurableQueue<T>`: messages stored on the server (fsync, OS cache or memory), publisher confirms, competing consumers with acks, retries, dead letters, TTL and delays | None built in; a separate broker |
| Clients | .NET, including Blazor WebAssembly, Java, Python, JavaScript / TypeScript | .NET, JavaScript / TypeScript, Java and more |
| Support | One author | Microsoft, part of ASP.NET Core, large ecosystem |

**When SignalR fits better:** mobile clients, browsers behind proxies that block WebSockets, groups that span many servers without a mesh, or a managed service to scale out. **When WebSocketLite fits better:** .NET services and Blazor apps that call each other heavily, need many independent conversations on one link, move large binary payloads, run several processes on one machine, or route between servers.

</details>

### WebSocketLite vs MagicOnion

Unary RPC for calls, StreamingHub for callbacks and unbatched server streams.

| Workload | WebSocketLite | MagicOnion | Ratio |
|---|---:|---:|---:|
| Concurrent calls · 128 in flight (calls/s) | 888K | 286K | 3.11× |
| Callbacks with a reply · 128 in flight (callbacks/s) | 948K | 73,200 | 12.9× |
| One stream · One connection (items/s) | 1.81M | 793K | 2.29× |
| 16 streams · One shared connection (items/s) | 1.57M | 1.17M | 1.35× |
| 16 streams · One connection each (items/s) | 5.69M | 3.26M | 1.74× |

**CPU and allocations · 1 KB · TLS off.** WebSocketLite used less CPU and allocated fewer bytes per operation in all five workloads.

<details><summary>See all five resource measurements</summary>

Each pair shows **WebSocketLite / MagicOnion**. CPU and managed allocations include client and server. One operation is a call, callback or streamed item.

| Workload | CPU µs/op | Bytes allocated/op |
|---|---:|---:|
| Concurrent calls | 10.99 / 66.97 | 2,483 / 11,582 |
| Callbacks with a reply | 9.31 / 117.93 | 1,458 / 3,629 |
| One stream | 3.30 / 9.55 | 1,057 / 1,138 |
| 16 streams, shared connection | 3.22 / 9.37 | 1,055 / 1,411 |
| 16 streams, separate connections | 4.69 / 8.85 | 1,056 / 1,296 |

</details>

[Explore MagicOnion throughput, latency, CPU and allocations](readme.html#magiconion-metrics).

<details><summary>Compare features with MagicOnion</summary>

| Aspect | WebSocketLite | MagicOnion |
|---|---|---|
| Runtime | .NET 10 and 11 on both ends, Blazor WebAssembly | Servers on .NET 8 or later; clients also on .NET Framework 4.6.1 and later, .NET Standard 2.0, and Unity 2022.3 or later with IL2CPP |
| Protocol | Its own frames over WebSocket | gRPC over HTTP/2 |
| Contract | A C# interface; one generated proxy for calls, callbacks and streams | C# interfaces, of two kinds: unary services, and StreamingHubs with a receiver interface for the client |
| Serialization | Pluggable: MemoryPack, MessagePack, LitePack or your own | MessagePack, or your own; MemoryPack as a preview package |
| Calls back to the client | Either peer hosts services and calls the other, with return values, many at once on one link | Receiver methods of a StreamingHub; with return values (client results) to one client at a time, 5 s timeout by default |
| Calls in flight on one connection | Up to 960 two-way calls per link (more wait for a place), large messages interleaved | Unary calls run side by side, each an HTTP/2 stream (Kestrel allows 100 per connection by default); the calls of one StreamingHub run one after another |
| Streaming | `IAsyncEnumerable` / `ChannelReader` of typed items in both directions, resume after a dropped link, named sessions | Server, client and duplex streaming of gRPC, typed items; no resume |
| Reconnect | Automatic; channels, subscriptions, groups and streams restored | The HTTP/2 connection is dialed again for the next call; a StreamingHub that disconnects is reconnected by app code |
| Groups | Local or across a mesh of servers, serialized once per send, group calls with answers | Groups of a StreamingHub, across servers through Redis or NATS |
| Browsers | Blazor WebAssembly, all features over WebSocket | Blazor WebAssembly: unary calls over gRPC-Web, StreamingHub through GrpcWebSocketBridge |
| Same machine, same process | Unix socket and in-memory links, both automatic | No automatic switch; gRPC for .NET can be set up for Unix sockets or named pipes |
| Security | TLS, or its own encryption with an optional pre-shared key; per-channel auth tokens | TLS; ASP.NET Core authentication and authorization, filters |
| Server-to-server routing | Forwarding proxies; a mesh with networks, roles and call signs | None of its own; unary calls pass HTTP/2 load balancers and proxies, request by request |
| Durable queues | `RpcDurableQueue<T>` on any server | None |
| Tooling | Config Designer, generated SDK reference | The gRPC and ASP.NET Core ecosystem: metrics, interceptors; JSON transcoding with Swagger for development |
| License | Commercial, free evaluation | MIT, open source |

**When MagicOnion fits better:** Unity games and IL2CPP clients, clients on .NET Framework or older .NET, infrastructure built around HTTP/2 and gRPC (load balancing per request, gRPC tooling), or an open-source license. **When WebSocketLite fits better:** .NET 10 services and Blazor apps with many small calls or callbacks in flight, streams that survive a dropped link, reconnects that restore the session, durable queues, or routing between servers.

</details>

### WebSocketLite vs WCF

WCF uses net.tcp and streams raw bytes. Stream rates show payload throughput on both sides.

| Workload | WebSocketLite | WCF | Ratio |
|---|---:|---:|---:|
| Concurrent calls · 128 connections (calls/s) | 242K | 148K | 1.64× |
| Callbacks · 128 connections (callbacks/s) | 241K | 145K | 1.67× |
| One call at a time · Median latency (µs) | 62.9 | 103 | 1.64× |
| One stream · One connection (MB/s) | 1,861 | 1,750 | 1.06× |
| 16 streams · 16 connections (MB/s) | 5,008 | 8,769 | 0.571× |

**CPU and allocations · 1 KB · TLS off.** WebSocketLite used less CPU for calls and callbacks. WCF used less CPU for raw streaming, with similar allocations per 1 KB block.

<details><summary>See all five resource measurements</summary>

Each pair shows **WebSocketLite / WCF**. CPU and managed allocations include client and server. One operation is a call, callback or streamed 1 KB block.

| Workload | CPU µs/op | Bytes allocated/op |
|---|---:|---:|
| Concurrent calls | 70.02 / 131.98 | 2,848 / 9,489 |
| Callbacks | 66.22 / 135.37 | 1,824 / 10,818 |
| One call at a time | 177.10 / 323.60 | 2,848 / 8,418 |
| One stream | 3.35 / 1.14 | 1,057 / 1,061 |
| 16 streams | 5.83 / 2.62 | 1,056 / 1,062 |

</details>

[Explore WCF throughput, latency, CPU and allocations](readme.html#wcf-metrics).

<details><summary>Compare features with WCF</summary>

| Aspect | WebSocketLite | WCF |
|---|---|---|
| Runtime | .NET 10 and 11, Windows, Linux, macOS, Blazor WebAssembly | Servers on .NET Framework 4.8 (Windows); clients also on .NET through the `System.ServiceModel` packages; CoreWCF, a community port, hosts services on .NET |
| Contract | A C# interface; proxy and service base generated at compile time | `[ServiceContract]` interfaces; proxies from `ChannelFactory<T>` or generated with svcutil from WSDL |
| Serialization | Pluggable, binary: MemoryPack, MessagePack, LitePack or your own | `DataContractSerializer` (binary XML on net.tcp, text XML on HTTP) or `XmlSerializer` |
| Calls back to the client | Either peer hosts services and calls the other, with return values, on the same link | Duplex callback contracts on net.tcp, named pipes and WSDualHttp |
| Concurrency per connection | Many channels and up to 960 two-way calls in flight per link (more wait for a place), large messages interleaved | One channel per connection; parallel calls need more channels (or `ConcurrencyMode.Multiple` on a shared one) |
| Streaming | `IAsyncEnumerable` / `ChannelReader` of typed items in both directions, flow control, resume after a dropped link; Blobs for bulk bytes | One `Stream` per message with `TransferMode.Streamed`; no typed item streams |
| Transports | WebSocket; Unix socket on the same machine and in-memory in the same process, both automatic | net.tcp, named pipes, HTTP (SOAP), MSMQ, UDP |
| Hosting | Own listener (Kestrel or HttpListener) or inside an ASP.NET Core app | IIS / WAS, a Windows service, or `ServiceHost` in any process |
| Reconnect | Automatic; channels, subscriptions, groups and streams restored | None: a faulted channel is recreated by app code; WS-ReliableMessaging for retries within a session |
| Security | TLS, or its own Curve25519 + AES-GCM / XChaCha20 encryption with an optional pre-shared key; per-channel auth tokens | Transport (TLS, Windows) or message security (WS-Security), Windows, certificate and user name credentials |
| Compression | Zstd or Brotli per message, levels per method | GZip or Deflate on the binary encoder (custom binding) |
| Server-to-server routing | Forwarding proxies; a mesh with networks, roles and call signs | `RoutingService`; WS-Discovery |
| Fan-out | Groups, serialized once per send | None built in: a loop over callback channels |
| Durable queues | `RpcDurableQueue<T>` on any server | The MSMQ binding (Windows) |
| Interoperability | .NET peers only | SOAP and WSDL for clients in other languages |

**When WCF fits better:** clients in other languages that speak SOAP, MSMQ, WS-* security standards, or a service that must stay on .NET Framework. **When WebSocketLite fits better:** moving off .NET Framework, Linux and containers, Blazor clients, callbacks and streams on one connection, and reconnects that restore the session.

</details>

### WebSocketLite vs RabbitMQ Queues

Persistent RabbitMQ queues and WebSocketLite queues with Flush. Delivery alone reads a backlog.

| Workload | WebSocketLite | RabbitMQ | Ratio |
|---|---:|---:|---:|
| Publish · Confirmed messages (msg/s) | 66,757 | 39,192 | 1.7× |
| Deliver · Four consumers (msg/s) | 983K | 69,010 | 14.2× |
| Publish and deliver · One consumer (msg/s) | 199K | 24,237 | 8.21× |
| Publish and deliver · Four consumers (msg/s) | 197K | 36,048 | 5.46× |
| Publish to delivery · Median latency (µs) | 260.5 | 427.1 | 1.64× |

**CPU and broker memory · 1 KB · TLS off.** WebSocketLite used less CPU per message in all five workloads. RabbitMQ had lower resident memory in four snapshots; with single messages the two were close.

<details><summary>See all five resource measurements</summary>

Each pair shows **WebSocketLite / RabbitMQ**. CPU includes client and broker. Resident memory (RSS) includes retained state and was sampled at the end of each test.

| Workload | CPU µs/message | Broker RSS (MiB) |
|---|---:|---:|
| Publish | 19.17 / 154.12 | 303 / 208 |
| Deliver to four consumers | 11.54 / 138.69 | 378 / 283 |
| Publish and deliver, one consumer | 24.24 / 273.76 | 1,194 / 285 |
| Publish and deliver, four consumers | 28.48 / 227.86 | 1,211 / 235 |
| Single message | 1,124.06 / 1,482.81 | 156 / 160 |

</details>

[Explore RabbitMQ Queues throughput, latency, CPU and broker memory](readme.html#queues-metrics).

<details><summary>Compare queue features with RabbitMQ</summary>

| | WebSocketLite queues | RabbitMQ |
|---|---|---|
| Where the queue runs | Inside a WebSocketLite server (any mesh agent can host queues) | A separate broker process (Erlang), clustered for availability |
| Protocol and security | The WebSocketLite link: TLS or WSL encryption, the link's compression, auth tokens checked once per channel | AMQP 0-9-1 (also MQTT, STOMP with plugins), TLS, users and virtual hosts |
| Who can connect | .NET, Java and Python peers, Blazor WebAssembly and JavaScript in the browser (straight over the WebSocket), any node through a gateway or mesh route (`GetQueueAsync<T>(name, "@agent")`) | Clients in many languages; browsers through the Web STOMP or Web MQTT plugin |
| Publisher confirms | Every publish; batched automatically (`MaxInFlight` batches in flight) | Opt in per channel |
| Durability | Per queue: `Flush` (fsync, grouped), `Write` (OS cache), `None` (memory) | Durable queues with persistent or transient messages |
| Delivery | Round robin over consumers, prefetch per consumer, ack / nack with retry delay / reject / release, `Redelivered` flag | Round robin, prefetch (basic.qos), ack / nack / reject, redelivered flag |
| Limits and expiry | `MaxLength`, `MaxBytes`, overflow reject or drop-head, message TTL (per queue or per publish) | Max length and bytes, overflow policies, per-queue and per-message TTL |
| Delayed messages | Built in (`PublishAsync(message, delay: ...)`) | A plugin (delayed message exchange) |
| Retries and dead letters | `MaxAttempts`, `RetryDelay`, dead-letter queue with the reason | Dead-letter exchanges; retry delays through TTL and a second queue; delivery limit on quorum queues |
| A consumer goes away | Its unacknowledged messages return to the front of the queue at once (the link ended) | Requeued when the channel or connection closes |
| Routing | By queue name; fan-out to connected peers with groups (not stored) | Exchanges (direct, topic, fanout, headers) and bindings |
| Replication | None: a queue lives on one server | Quorum queues replicate over Raft |
| Priorities | No | Priority queues |
| Management | `server.Queues` API: `GetInfo` (ready, unacked, delayed, consumers, published, acked, dead-lettered), `Purge`, configuration | Management UI and HTTP API, Prometheus metrics |

**When to use which.** Use WebSocketLite queues when the producers and consumers are WebSocketLite peers and you want durable hand-off without another service to deploy, secure and monitor: work queues between agents, jobs from a Blazor app, outboxes. Use RabbitMQ when a queue must survive the loss of its machine (quorum queues), when you need exchange routing, or when non-.NET systems use the same broker.

</details>

### WebSocketLite vs RabbitMQ Streams

RabbitMQ streams and WebSocketLite durable streams with Write. Live readers consume records as they arrive.

| Workload | WebSocketLite | RabbitMQ | Ratio |
|---|---:|---:|---:|
| Append · Confirmed records (records/s) | 379K | 189K | 2.01× |
| Replay · One reader (records/s) | 912K | 285K | 3.2× |
| Live delivery · One reader (records/s) | 321K | 152K | 2.11× |
| Live delivery · Four readers (records/s) | 917K | 627K | 1.46× |
| Append to delivery · Median latency (µs) | 249.9 | 452.2 | 1.81× |

**Delivery latency under load · TLS off.** With appends at full rate, a 1 KB record reached one live reader in 0.77 ms (median) and a RabbitMQ consumer in 2.10 ms. At 8 KB it was 3.5 ms (1.9 to 19.1 ms across the machines) against 60.2 ms with one reader, and 3.6 ms against 22.4 ms with four.

**CPU and broker memory · 1 KB · TLS off.** RabbitMQ used less CPU for appends and slightly less for live delivery to one reader, and had lower resident memory in every snapshot. WebSocketLite used less CPU for replay, live delivery to four readers and single records.

<details><summary>See all five resource measurements</summary>

Each pair shows **WebSocketLite / RabbitMQ**. CPU includes client and broker. Resident memory (RSS) includes retained state and was sampled at the end of each test.

| Workload | CPU µs/record | Broker RSS (MiB) |
|---|---:|---:|
| Append | 13.69 / 11.52 | 429 / 205 |
| Replay | 5.14 / 6.13 | 568 / 539 |
| Live delivery, one reader | 19.86 / 17.93 | 710 / 194 |
| Live delivery, four readers | 6.40 / 9.44 | 700 / 212 |
| Single record | 636.98 / 870.78 | 636 / 182 |

</details>

[Explore RabbitMQ Streams throughput, latency, CPU and broker memory](readme.html#streams-metrics).

#### Live delivery at the same load and under sustained load

8 KB records over TLS. At the same load, WebSocketLite had 8.5% lower p99 with one reader and 70.2% lower p99 with four readers.

**Same load** uses 4,000 scheduled appends/s per broker. p99 measures from the scheduled append to delivery, including sender delays. **Sustained load** lets each broker append as fast as its readers can keep up. p99 measures from the actual append call to delivery, including any reader backlog. With four readers, each record counts as four deliveries.

| Load | Readers | WSL deliveries/s | RabbitMQ deliveries/s | WSL p99 (ms) | RabbitMQ p99 (ms) |
|---|---:|---:|---:|---:|---:|
| Same load | 1 | 3,999 | 3,999 | 5.32 | 5.81 |
| Same load | 4 | 15,996 | 15,994 | 5.19 | 17.42 |
| Sustained load | 1 | 66,574 | 22,455 | 74.22 | 227.85 |
| Sustained load | 4 | 184,609 | 21,033 | 33.40 | 1,004.47 |

Five-machine medians. The fixed-rate run (#2612211713) used a 5 s warmup and 20 s measurement. Both brokers delivered every expected record in all 20 cells. Sustained-load figures are from #2612211624.

<details><summary>Compare stream features with RabbitMQ</summary>

| Feature | WebSocketLite durable streams | [RabbitMQ streams](https://www.rabbitmq.com/docs/streams) |
|---|---|---|
| Hosting | A WebSocketLite server hosts the stream. | A RabbitMQ broker hosts the stream. |
| Replay and live delivery | Readers can replay retained records by sequence number and continue with live records. | Readers can replay retained messages by offset and continue with live messages. |
| Reader position | The application saves the stream ID and sequence number. | Consumers can store offsets in the broker or manage them externally. |
| Retention | Limit segment age, total bytes or segment count. | Limit age or total bytes. |
| Replication | A stream lives on one server. | A cluster can replicate a stream across nodes. |

</details>

### How we measured

The December 20–21, 2026 benchmarks used WebSocketLite 22.1.5 for the durable stream (except replay) and queue latency tests, 22.1.3 for all others, and .NET 10 on five Windows machines. Each client and server ran in separate processes on the same machine. The broker tests ran in Linux containers. WebSocketLite used Flush for queues and Write for streams. These loopback results do not predict network throughput.

Each figure is the median of five machines. For Standard (#2612202251), the latest successful result per machine and test includes the morning reruns (#2612210530, #2612210855 and #2612210913). Each machine counts once.

The 22.1.5 run (#2612211624, December 21) measured stream appends, live delivery to one and four readers, single-record latency, service calls through a stream and single-message queue latency on the same five machines, at every payload size and protection mode. All 790 measurements completed without reported errors. The figures of these tests, for WebSocketLite and RabbitMQ, come from this run: throughput, latency, CPU and memory together.

Standard Extra (#2612211105, December 21) measured concurrent RPC, streaming and push separately on the same five machines. All 1,500 measurements completed without reported errors. The highlights use Standard. Extra rates come from the same timed intervals as their CPU and allocation figures, so repeated workloads can have different rates.

CPU time counts process work across cores. Allocations count managed bytes allocated per operation. Peak memory was not measured. Combined figures add client and server on each machine before taking the median.

Resources (December 21) covered MagicOnion, WCF, RabbitMQ Queues and RabbitMQ Streams. All 2,000 measurements completed without reported errors. We used one complete 400-test run per machine. Their throughput and latency come from Standard, and the tests of the 22.1.5 run take all figures from there. Resources measured CPU and memory separately at default settings for all five payload sizes with TLS off and on.

MagicOnion and WCF report managed allocations per operation. WCF uses .NET Framework application domain counters. Queue and stream tests report the broker’s resident memory (RSS) at the end of each test, including state retained from the tests before it. The 22.1.5 run started with the single-message queue tests, so both brokers show less memory there than in the other queue tests. RabbitMQ RSS covers the Erlang VM.

Run `run-benchmark-standard.ps1` beside the 22.1.5 benchmark ZIP with Docker Desktop running Linux containers. The standard run covers 128 B, 1 KB, 8 KB, 64 KB and 512 KB payloads, protection modes and scaling from 1 to 128 connections. It includes the workloads of Standard Extra and Resources: each test gives throughput, latency, CPU time and memory together.

---

## 27. Recommendations

Recommended settings for the links of a typical system: browser (Blazor) and desktop (WPF) clients that reach a gateway, a hub that coordinates workers, and a data service behind them. Use these examples as a starting point and test with your application traffic.

**Your own system.** The [Config Designer](designer.html) draws it: add nodes of these kinds, put any server on a mesh, connect them, adjust each connection and node (sockets, security, timeouts, schedulers, mesh networks and roles), and copy one `appsettings.json` for all of them, with placeholders for pre-shared keys, mesh certificates and network keys. New connections start with the values below.

**Who sets what.** The dialer asks for sockets (`CallLinks`, `StreamLinks`); the acceptor grants them (`MaxLinks`) and owns the link settings (`RpcConnectionOptions`: encryption, compression, sizes, timeouts), which it sends in the handshake. So a node that accepts two kinds of peer gives each its own endpoint (`Rpc:Endpoints:<name>`, its own port), and a node that dials two kinds of peer gives each dial its own endpoint too.

| Link (dialer → acceptor) | Sockets (calls-streams) | Security | Compression | Large payloads | Scheduler |
|---|---|---|---|---|---|
| Blazor client → Gateway | 1-1 | TLS (`wss`, required on an `https` page) | off; per service for large compressible data | HTTP side channel: `BlobPort` = the TLS port, `BlobOrigins` = the app | none |
| WPF client → Gateway | 1-1 | TLS | off; per service over slow links | HTTP side channel (same port) | none |
| WPF client → Worker (direct) | 1-1 | TLS on the worker's client endpoint | off | HTTP side channel on that endpoint | heavy services of the worker |
| Gateway → Hub | 4-4 | `UseEncryption` + `PreSharedKey` inside the network, TLS across it | off | on the link (Blob) | none |
| Gateway → Worker | 4-4 | as Gateway → Hub | off | on the link | heavy services of the worker |
| Hub → Worker | 4-4 | as Gateway → Hub | off | on the link | heavy services of the worker |
| Worker → Data | 4-8 | as Gateway → Hub | off | on the link; streams for large results | heavy services of the data service |
| Hub → Data | 4-4 | as Gateway → Hub | off | on the link | heavy services of the data service |

### 27.1 Tuning a link

Treat the socket counts above as starting points. Increase CallLinks for concurrent calls on separate channels and StreamLinks for independent streams. Keep interleaving enabled when small calls share a link with large transfers. Test compression with representative data and include CPU cost in the comparison.

### 27.2 Timeouts, sizes and configuration

**Timeouts and sizes.** Set on the acceptor of each link (they are link settings); the dialer's `ConnectTimeout` and `ReconnectInterval` come from the acceptor after the first handshake.

| Setting | Client links (Blazor, WPF) | Server links | Why |
|---|---|---|---|
| `ConnectTimeout` | 10 s | 5 s (default) | One attempt, TLS handshake included: give mobile and distant clients room; inside a data centre 5 s finds a dead peer sooner |
| `ReconnectInterval` | 5 s (default) | 2 s | Servers come back quickly after a restart; clients should not hammer a gateway that is down |
| `PingInterval` | 5 s (default) | 5 s (default) | Detects a dead link within about two intervals; shorter adds traffic without finding it much sooner |
| `RequestTimeout` | 30 s (default) | 30 s (default) | Streams are exempt; raise it only for single calls that carry very large payloads over slow links |
| `StreamResume` | 2 min (default) | 2 min (default) | A browser tab or a laptop that sleeps or loses Wi-Fi gets its streams back within it |
| `MaxMessageSize` | 16 MB (default); larger only for Blob uploads (e.g. 256 MB) | 16 MB (default) | Larger results belong in streams or Blob payloads, which do not hold a whole message in memory on the way |
| `InterleavingThreshold` | 64 KB (default) | 64 KB (default) | Larger messages go in 64 KB chunks between other traffic, letting small calls travel between chunks |
| `StreamWindow` | 256 (default) | 256 (default) | Pacing is by bytes as well; the window only caps items in flight |
| `MaxLinks` | 2 on the client endpoint | 16 (default) | Caps what a client may ask for; servers need 4-4 or 4-8 |
| `SocketSendBufferSize` | 4 MB (default) | 4 MB (default) | Windows' 64 KB default stalls a link with more than about 1 MB in flight |
| `UseCompression` | `false` | `false` | See above |

**Configuration of each node.** The gateway accepts clients on a public TLS endpoint and dials the hub and a worker; the hub dials the workers and the data service; a worker dials the data service and may accept desktop clients directly.

```jsonc
// Gateway
"Rpc": {
  "Endpoints": {
    "Public": {                                        // Blazor and WPF clients
      "Listen": { "Port": 443 }, "CertificatePath": "gateway.pfx", "CertificatePassword": "...",
      "BlobPort": 443, "BlobOrigins": [ "https://app.example.com" ], "MaxLinks": 2,
      "UseEncryption": true, "ConnectTimeout": "00:00:10", "MaxMessageSize": 268435456
    },
    "Hub":    { "Dial": [{ "Host": "hub", "Port": 9000 }], "CallLinks": 4, "StreamLinks": 4, "PreSharedKey": "<base64>" },
    "Worker": { "Dial": [{ "Host": "worker-1", "Port": 9100 }], "CallLinks": 4, "StreamLinks": 4, "PreSharedKey": "<base64>" }
  }
}
```

```jsonc
// Hub: accepts the gateway, dials workers and the data service
"Rpc": {
  "Endpoints": {
    "Internal": { "Listen": { "Port": 9000 }, "PreSharedKey": "<base64>",
                  "UseEncryption": true, "ReconnectInterval": "00:00:02" },
    "Workers":  { "Dial": [{ "Host": "worker-1", "Port": 9100 }, { "Host": "worker-2", "Port": 9100 }],
                  "CallLinks": 4, "StreamLinks": 4, "PreSharedKey": "<base64>" },
    "Data":     { "Dial": [{ "Host": "data", "Port": 9200 }], "CallLinks": 4, "StreamLinks": 4, "PreSharedKey": "<base64>" }
  }
}
```

```jsonc
// Worker: accepts the gateway and the hub, optionally desktop clients, dials the data service
"Rpc": {
  "Defaults": {
    "Schedulers": { "pricing": { "Threads": 8, "Die": 0, "OnePerCore": true } }   // 8 threads on 8 different cores of die 0
  },
  "Endpoints": {
    "Internal": { "Listen": { "Port": 9100 }, "PreSharedKey": "<base64>",
                  "UseEncryption": true, "ReconnectInterval": "00:00:02" },
    "Desktop":  { "Listen": { "Port": 9443 }, "CertificatePath": "worker.pfx", "CertificatePassword": "...",
                  "BlobPort": 9443, "MaxLinks": 2,
                  "UseEncryption": true, "ConnectTimeout": "00:00:10" },
    "Data":     { "Dial": [{ "Host": "data", "Port": 9200 }], "CallLinks": 4, "StreamLinks": 8, "PreSharedKey": "<base64>" }
  }
}
```

```jsonc
// Data service: accepts workers and the hub
"Rpc": {
  "Defaults": {
    "Schedulers": { "queries": { "Threads": 8, "Die": 0, "OnePerCore": true } }
  },
  "Endpoints": {
    "Internal": { "Listen": { "Port": 9200 }, "PreSharedKey": "<base64>",
                  "UseEncryption": true, "ReconnectInterval": "00:00:02" }
  }
}
```

```jsonc
// WPF client: the gateway, and a worker directly when it needs one
"Rpc": {
  "Endpoints": {
    "Gateway": { "Dial": [{ "Host": "gateway.example.com", "Port": 443 }], "UseTls": true },
    "Worker":  { "Dial": [{ "Host": "worker-1.example.com", "Port": 9443 }], "UseTls": true }
  }
}
```

```jsonc
// Blazor client (wwwroot/appsettings.json): the gateway over wss
"Rpc": { "Endpoints": { "Gateway": { "Dial": [{ "Host": "gateway.example.com", "Port": 443 }], "UseTls": true } } }
```

- **One hardware thread per core.** `"OnePerCore": true` picks one hardware thread of each core of the die from the core layout the OS reports (section 4.4). Keep the scheduler's threads below the cores of the die and leave cores for the link loops: on a 16-core die, 8 threads leave 8 cores for everything else.
- **Pre-shared key.** The same value on both ends of each internal link, at least 32 bytes in Base64, kept out of source control (section 8).
- **Clients ask for nothing.** Sockets, sizes and timeouts come from the acceptor; a client endpoint needs only where to dial and whether it is TLS.

---

## Licensing

**WebSocketLite is free for personal and educational use without prior approval.**

Free licenses for independent open-source projects are available upon request. Please obtain a signed license before using WebSocketLite in your project.

The free 60-day commercial evaluation starts when you first use WebSocketLite for evaluation. You may build and test prototypes in development and test environments only. Commercial production use and continued commercial evaluation after 60 days require a commercial license.

Redistribution requires express permission in a signed license.

To request an open-source project license or discuss commercial terms, email [websocketlite@outlook.com](mailto:websocketlite@outlook.com). See `LICENSE.txt` in each package for the full terms.
