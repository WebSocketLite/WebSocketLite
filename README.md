**Interactive version:** [the full guide with diagrams and animations](https://websocketlite.github.io/WebSocketLite/) | **SDK reference:** [every public type and member](https://websocketlite.github.io/WebSocketLite/SDK.html) | **NuGet:** [all packages](https://www.nuget.org/profiles/WebSocketLite)

# WebSocketLite

**A unified, high-performance communication framework for distributed .NET applications.**

Strongly typed bidirectional RPC, real-time broadcasting, resumable streams, durable queues, transparent forwarding and secure mesh networking — all in one framework. Connect services across processes, machines and browsers using ordinary C# interfaces, with low latency, minimal resource consumption and built-in resilience.

`High Throughput` · `Low Latency` · `Low Allocation` · `Automatic Reconnection` · `Durable Messaging` · `Service Discovery` · `Blazor Native`

**[Quick start](#18-quick-start)** · [Performance at a glance](#performance-at-a-glance) · [SDK reference](https://websocketlite.github.io/WebSocketLite/SDK.html) · [GitHub](https://github.com/WebSocketLite/WebSocketLite) · [NuGet](https://www.nuget.org/profiles/WebSocketLite)

```powershell
dotnet add package WebSocketLite
dotnet add package WebSocketLite.CodeGen
```

**Author:** Kirill Prokopenko (websocketlite@outlook.com) | **GitHub:** [WebSocketLite/WebSocketLite](https://github.com/WebSocketLite/WebSocketLite) | **Version:** 22.0.0 | **Target:** .NET 10 and .NET 11 | **License:** [Free for personal and educational use · 60-day commercial evaluation](#licensing)

> **Upgrading.** Version 22 speaks wire protocol 22. A peer on another protocol version is refused in the handshake, so update servers and clients to 22 together.

This file is meant to be complete: it covers every feature, how to turn it on in code and in configuration, and how to use it. You should not need to read the source to set WebSocketLite up. For every public type and member, and what each is for, see the SDK reference: [SDK.md](https://github.com/WebSocketLite/WebSocketLite/blob/main/SDK.md) (also as a page with a searchable menu, [SDK.html](https://websocketlite.github.io/WebSocketLite/SDK.html)).

---

## Core capabilities

One programming model for service calls, events, streams and messaging, from local processes to distributed networks.

- **[Strongly typed RPC](#2-defining-services).** Define services as C# interfaces. A source generator writes typed proxies, service bases and binary messages for your serializer (MemoryPack or MessagePack) at build time; contract ids need no id file.
- **[Bidirectional channels](#5-calling-in-both-directions-events-auth-tokens).** Client and server are roles, not capabilities: both peers host and call services, and servers can dial clients. Many independent channels share one link; one-way calls and events keep their order per channel, two-way calls run concurrently.
- **[Built-in resilience](#52-mesh-groups-group-calls-failover-and-queries).** Automatic reconnection, restored channels and subscriptions, and groups that follow clients when they fail over to another mesh agent. [Streams](#22-streams-iasyncenumerablet-and-channelreadert) (`IAsyncEnumerable<T>` and `ChannelReader<T>` in both directions) resume after a dropped link or a restart, on a stream WebSocket of their own that keeps bulk traffic away from latency-sensitive calls.
- **[Durable queues](#6-durable-queues-rpcdurablequeuet).** Server-hosted queues with a journal that survives restarts: publisher confirms, competing consumers, acknowledgements, retries, delays and dead letters.
- **[Durable streams](#61-durable-streams-rpcdurablestreamt).** Append-only, numbered records that stay after they are read: any number of readers replay the history from any position and go on live, across dropped links and restarts. A stream can also [carry the messages of services](#62-service-calls-through-a-stream-rpcdurablestream) and join its parties like a FIX session: missed messages first and then live, and what a side sends is either delivered or reported as not delivered, never sent late.
- **[Real-time broadcasting](#51-groups-one-call-to-many-channels).** Send to groups, rooms or single users, serialized once per send. Memberships come back with their channels after a reconnect.
- **[Flexible transports](#13-loopback-same-process).** In the same process, messages pass in memory by reference; on the same machine they go over a [Unix domain socket](#14-unix-domain-sockets-same-machine); otherwise over a WebSocket, with or without TLS.
- **[Security and compression](#8-security-tls-encryption-pre-shared-key).** TLS, or Curve25519 + XChaCha20/AES-GCM link encryption with an optional pre-shared key; per-channel authentication; zstd, Brotli or LZ4; encryption and compression chosen per method.
- **[Large binary payloads](#11-large-payloads-blobs).** Blob methods stream raw bytes with one copy per side, interleaved with small calls, and can leave the link over a plain HTTP side channel.
- **[Transparent forwarding](#15-forwarding-proxy-nodes).** A proxy node relays channels to workers behind it by rewriting two header bytes, without deserializing anything.
- **[Distributed mesh](#16-mesh-networks-roles-and-call-signs).** Agents find each other by network and role, with Ed25519 membership certificates, and call each other by call sign over a direct link or relays.
- **[Blazor WebAssembly](#12-blazor-webassembly).** Browser apps use the same typed contracts as the back end, with a fast path for large uploads and downloads and file uploads straight from an input.

Zero-allocation hot paths: the send, receive and dispatch loops, framing and relaying. The architecture is in [How it works](#how-it-works).

---

## Performance at a glance

Selected results from the published two-process loopback benchmarks: client and server in separate processes on one machine; the median of five machines, their range in brackets.

|  | WebSocketLite | Competitor | Scenario |
|---|--:|--:|---|
| **Concurrent RPC throughput** | **3.39M calls/s** (2.55M-4.57M) | SignalR MessagePack: 938K calls/s (its peak) | 64-byte echo, 128 connections with 16 calls in flight each, Kestrel |
| **RPC latency during streaming** | **92 µs p99** (65-104) | SignalR MessagePack: 15,256 µs p99 | 64-byte echo calls alongside a 16 KB server-to-client stream, with the default stream link (a WebSocket of its own) |
| **Streaming throughput** | **1,707 MB/s** (1,500-3,314) | SignalR MessagePack: 467 MB/s | The same mixed workload: the stream's own throughput |
| **Durable queue delivery** | **1.19M messages/s** (0.89M-2.33M) | RabbitMQ persistent queue: 67K messages/s | 1 KB messages from a durable queue (`Flush`: on disk before it is confirmed) to 4 consumers; both brokers in Linux containers |
| **Durable stream delivery** | **538K messages/s** (311K-1.06M); replay 9.4M messages/s | RabbitMQ stream: 353K messages/s; replay 450K messages/s | 64-byte messages appended to a durable stream and read live by one reader (`Write`, RabbitMQ's own guarantee); replay is one reader reading a stored backlog; both in Linux containers |

Author-published measurements on five Windows machines (Ryzen 9 9950X, 7940HX and 7940HS), .NET 10, WebSocketLite 21.2.1 (the comparisons with RabbitMQ: 22.0.0), MemoryPack, TLS off unless a row says so. These are distinct benchmark scenarios, not physical-network throughput or independent measurements. Test setup and every result: [section 26](#26-performance); compared with [SignalR](#27-compared-with-signalr), [MagicOnion](#28-compared-with-magiconion), [WCF](#29-compared-with-wcf) and [RabbitMQ](#30-queues-and-streams-compared-with-rabbitmq).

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

Five ways to talk over WebSocketLite, shown on one mesh: two Blazor apps are clients of a gateway agent; the gateway links the queue server `orders-1` directly (an agent too, also linked to the hub) and a hub that links the agents `pricer-1` and `desk-1` (the hub is the internal relay agents dial; in a small system the gateway can be the hub). The same calls work on a single link between one client and one server; only the route changes. [README.html](https://websocketlite.github.io/WebSocketLite/#connect) plays each one as an animation.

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

Every link carries many channels at once, in both directions. The first five points below follow frames between two peers; the last three go beyond the pair. [README.html](https://websocketlite.github.io/WebSocketLite/) shows each one as an animation.

- **Three loops on every link.** A proxy puts its call in the send queue, and the send loop writes it to the socket as a frame. On the other side the receive loop reads the frame and the dispatch loop runs the handler of its channel. The answer comes back the same way, and the caller's dispatch loop completes the waiting call. These three loops serve every channel of the link: there are no threads per call or per channel.
- **Large messages do not hold up small calls.** A frame over the interleaving threshold (64 KB by default) is sent as chunks, and the send loop puts frames of other channels between them. A call on one channel does not wait for a large message on another channel to finish; the receiver joins the chunks back into one message. Frames of one channel always keep their order (section 24).
- **Small frames travel together.** When several frames wait in the send queue, the send loop packs them into one WebSocket message: one write and one read instead of one per frame. Requests and answers of any channel share a batch. A frame over 8 KB goes in a message of its own.
- **Streams have a link of their own.** With `StreamLink` on (the default), each client link gets a second WebSocket for streams, joined with a one-time token and no second login. Stream items then never queue in front of calls: calls on the main link keep their latency while a stream runs at full speed. Unix socket and in-memory links carry streams on their one link.
- **A link can spread over several sockets.** Each socket's loops run one send and one receive at a time, so one socket tops out at a few GB/s. A link can join more: `CallLinks` WebSockets for calls and `StreamLinks` stream links, all with the link's one-time token. A new channel takes the call socket with the least traffic at that moment and keeps it, so a channel's order holds; the streams of a channel take the least busy stream link. 1-1 (the default) fits apps and browsers; 4-4 or 4-8 fit busy pairs of servers (section 4.3).
- **Proxy nodes relay channels.** A client opens a channel to a worker through a proxy node. The node gives the channel a new id on its link to the worker and passes each frame on without deserializing it; answers come back the same way. Each hop keeps its own TLS, encryption and compression (section 15).
- **The mesh finds agents and paths.** When an agent joins, its record spreads hop by hop as announces, so other agents learn about it without a link to it. A call by call sign takes a direct link when there is one, dials one when the agent advertises an address, and otherwise goes as a route through a hub, which relays the frames as they are. When an agent leaves, a withdrawal spreads the same way (section 16).
- **Browsers reach any agent through a gateway.** A Blazor app is an ordinary client of a gateway agent. It opens a channel to a route such as `@agent1/algo-7`, and every agent on the way, down to the child process at the end, relays the frames without deserializing them. The call goes out once, and the worker's progress events come straight back to the browser, in order (sections 16.8 and 16.9).

---

## Case studies

### Trading desk

A foreign exchange dealing floor built from WebSocketLite alone: traders sign in from the browser, watch live prices, place orders that dealing desks fill in the back end, see their execution reports survive restarts, and talk to each other on a floor chat. It is the [TradingDesk](https://github.com/WebSocketLite/WebSocketLite.Samples/tree/main/TradingDesk) sample of the [WebSocketLite.Samples](https://github.com/WebSocketLite/WebSocketLite.Samples) repository, and it runs on one machine with one command:

```powershell
dotnet dev-certs https --trust
git clone https://github.com/WebSocketLite/WebSocketLite.Samples.git
cd WebSocketLite.Samples/TradingDesk/WebSocketLite.Examples.TradingDesk.Launcher; dotnet run
```

Open https://localhost:7443 in up to three browser windows and sign in as `alice` / `alice-demo`, `bob` / `bob-demo` or `carol` / `carol-demo`.

#### Architecture

![Trading desk: nodes, roles and links](images/tradingdesk/architecture.svg)

Three zones, two boundaries. Browsers are untrusted and reach only the gateway, over TLS. Behind the gateway, every node is a mesh agent on a trusted network, linked by plain WebSockets: no TLS, no link encryption and no compression on those hops, except for the methods that ask for them. Arrows point from the side that dials to the side that listens.

| Node | Process, port | Mesh role and networks | What it does |
|---|---|---|---|
| Trader app | Blazor WebAssembly, one per tab | Child agent `gateway/<account>` | Login, desk and account pages; the floor chat docked on every page. One `RpcClient` per tab, made at sign-in. Hosts `ITrader`, so other traders can send it private messages. |
| Gateway | ASP.NET, https 7443 | `gateway`; backend + market; `ClientNetworks: market`; DirectLinks off | Serves the app and takes its WebSocket (`RegisterClientAsync`). Hosts `DeskService` (sign-in, tokens, orders onto the queue, report streams) and `FloorService` (the mesh group `floor`, presence per trader, chat, notices). Checks each channel's token once. |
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

**Where the third-party stack is the better choice:** clients that are not .NET (JavaScript, mobile, other languages); a team that already runs RabbitMQ, Redis, PostgreSQL or Kubernetes and has the tooling and on-call knowledge for them; managed services (Azure SignalR Service, hosted RabbitMQ and PostgreSQL) instead of servers you run; very large history kept in a database with ad-hoc queries and reporting; independent scaling and replacement of each part by different teams. **Where WebSocketLite is the better choice:** .NET services and Blazor apps that call each other a lot, where one library, one set of contracts and one configuration file replace five products and there is far less to install and operate.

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
12. [Blazor WebAssembly](#12-blazor-webassembly)
13. [Loopback (same process)](#13-loopback-same-process)
14. [Unix domain sockets (same machine)](#14-unix-domain-sockets-same-machine)
15. [Forwarding (proxy nodes)](#15-forwarding-proxy-nodes)
16. [Mesh: networks, roles and call signs](#16-mesh-networks-roles-and-call-signs)
17. [Packages](#17-packages)
18. [Quick start](#18-quick-start)
19. [Setup checklist for a new project](#19-setup-checklist-for-a-new-project)
20. [Configuration reference](#20-configuration-reference)
21. [Events reference](#21-events-reference)
22. [Errors and exceptions](#22-errors-and-exceptions)
23. [Dependencies and building](#23-dependencies-and-building)
24. [Large messages, interleaving and batching](#24-large-messages-interleaving-and-batching)
25. [Wire format and limits](#25-wire-format-and-limits)
26. [Performance](#26-performance)
27. [Compared with SignalR](#27-compared-with-signalr)
28. [Compared with MagicOnion](#28-compared-with-magiconion)
29. [Compared with WCF](#29-compared-with-wcf)
30. [Queues and streams compared with RabbitMQ](#30-queues-and-streams-compared-with-rabbitmq)
31. [Other benchmarks](#31-other-benchmarks)
32. [Recommendations](#32-recommendations)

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
    <PackageReference Include="WebSocketLite" Version="22.0.0" />
    <PackageReference Include="WebSocketLite.CodeGen" Version="22.0.0" PrivateAssets="all" />
    <PackageReference Include="WebSocketLite.MemoryPack" Version="22.0.0" />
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
- DTOs used as parameters or results must be serializable by the chosen serializer: `[MemoryPackable] partial` for MemoryPack, `[MessagePackObject]` with `[Key(n)]` for MessagePack (both on one type is fine), or types the serializer handles natively (primitives, strings, arrays, lists, dictionaries, `DateTime`, `Guid`, `decimal`, tuples...).

### 1.1 Serializers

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
| Stream link | Streams get a WebSocket of their own next to the link (`StreamLink`, on by default, section 20.3): the client opens it right after the handshake when either side hosts a streaming service, to the same host and port (or the server's `StreamPort`), and joins it to the link with a one-time token and a proof of the link key, so there is no second login, key exchange or client in `server.Clients`. Stream items, credit and the calls that carry stream parameters go there; everything else stays on the link, so a busy stream never sits in front of small calls (not in WebSocketLite's queues, not in the socket buffers, not behind a TCP retransmit); on the same machine 4 small callers next to a 16 KB stream went from 12.5k to 56k calls/s (p99 9.5 ms -> 0.27 ms), and on a 20 ms link with 1% loss calls stay at their own 31 ms instead of 450 ms. A call with a stream result stays on the link in order with the channel's other calls; a call with stream parameters goes on the stream link ahead of its items, so it may overtake calls sent before it on the same channel. If the stream link drops, the link is closed too and its streams resume on the next one like after any link loss; if it can't be opened, streams stay on the link. Not used on loopback, Unix socket or forwarded channels (a relay passes their items on its own links). `StreamLinks` gives a link more than one stream link (section 4.3) |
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

Prefer Kestrel: HttpListener is much slower for messages of 16 KB and up, and on Windows listening on all interfaces needs a URL reservation (`netsh http add urlacl url=http://+:8080/ws/ user=Everyone`) and its TLS needs a certificate bound with `netsh http add sslcert`.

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
| `Monitor` | One attempt now (returns `true`/`false`, never throws), then keeps retrying in the background every `ReconnectInterval`; `Connected` fires when a link comes up |
| `Wait` | Doesn't return until a link is up (dialed by this client, or dialed in by its server when the client also `Listen`s); retries every `ReconnectInterval` |

After the first link, the client **reconnects by itself** after any drop. Channels it opened are restored on the new link, event subscriptions included, and the same proxy objects stay valid. Calls in flight when the link drops fail (`InvalidOperationException` "transport disconnected", or a timeout). `DisconnectAsync()` closes the link and stops reconnecting; `DisposeAsync()` too.

**Connecting, then Connected.** A link is `ConnectionState.Connecting` from the moment its socket opens until its handshake was accepted and the client's channels were restored; only then is it `Connected` (`StateChanged(Connected)`, before `Connected` / `Reconnected`). So `Connected` always means usable. Calls, one-way requests and `GetProxyAsync` made while a link is `Connecting` are held, in the order they were made, and go out once it is usable, behind the handshake and the restored channels. That includes a link the server moves to its Unix socket (section 14): what was held goes out on the socket link. If the link fails before it is usable, the held calls fail with `InvalidOperationException` and can be retried. A server accepts nothing but the handshake on a link it has not accepted yet: any other request gets `RpcResponseException` with `ErrorCode = NotReady` (`ex.IsRetryable`) and is not acted on. On the server, an accepted link is `Connected` once its handshake is accepted.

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

A link is one connection between two peers: one handshake, one key exchange, one set of channels. Underneath, it can use more than one WebSocket. Each socket has its own send, receive and dispatch loops, and those loops bound what one socket carries: on a fast desktop about 1.5 GB/s of payload each way in 16 KB calls, less with encryption, and less still when many large calls queue behind each other. Clients and apps never come near that; a pair of servers that trade many large calls or several busy streams can. For them the link joins more sockets, and the channels and streams spread over them.

**Why several sockets.** On one socket WebSocketLite already leads SignalR, which also runs each client on one connection, and it leads WCF with small and medium messages and with one large message at a time (sections 27 and 29.1). WCF runs one call at a time per channel, so it scales by opening a connection for every call, callback or stream in flight. With 16 or 128 large (16 KB) calls in flight that is 16 or 128 connections against one WebSocketLite socket, and WCF catches up or leads (0.76-1.14x). With 16 or more streams it moves 3-17 times the bytes (2-8 with TLS). That measures one socket against many, not the two libraries. To compare like for like, and to give server-to-server traffic the same room, a WebSocketLite link can run on several sockets. With 4 call sockets and 8 stream links ("WSL scaled", section 29.2), 16 KB calls lead WCF on every machine (1.31-2.72x), and with TLS streams move 1.2-1.3x WCF's bytes (median). It is still one link with one handshake, where WCF needs one connection per call in flight.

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
- **How many.** More sockets than the CPU has cores to run their loops cost more than they bring. On the five machines of section 31.4, 4 call sockets gave large calls 2-6.7x one socket (from 16 KB up, medians), and small calls gained the most with 2 to 4; 4 to 8 stream links gave the most for streams (1.9-5.4x); 16 of either added at most 8% over 8, and small calls ran slower on 16 sockets than on 4.

Measured with the benchmark's `--suite links` on five machines (client and server in two processes, 64 calls or streams in flight, each on its own channel): calls or items per second on one socket, then the gain over one socket, both the median of the five machines (every cell with its range in section 31.4):

| Pattern | Size | 1 socket | 2 | 4 | 8 | 16 |
|---|---|--:|--:|--:|--:|--:|
| Calls, plain | 64 B | 579,720 | 1.37x | 1.29x | 1.34x | 1.12x |
| Calls, plain | 16 KB | 66,417 | 1.72x | 2.06x | 2.52x | 2.62x |
| Calls, plain | 64 KB | 6,346 | 3.78x | 6.46x | 7.25x | 5.94x |
| Calls, TLS | 16 KB | 32,861 | 1.76x | 2.65x | 3.08x | 3.31x |
| Streams, plain | 1 KB | 1,521,497 | 1.92x | 3.15x | 4.05x | 3.06x |
| Streams, plain | 16 KB | 92,769 | 1.87x | 3.21x | 3.28x | 3.51x |
| Streams, WSL encryption | 1 KB | 1,293,707 | 2.06x | 3.59x | 4.55x | 3.53x |
| Streams, TLS | 16 KB | 84,650 | 1.86x | 3.05x | 3.53x | 3.43x |

Against WCF, which opens one connection per call or stream in flight, 4 call sockets turn the 16 KB calls WCF leads on one socket into a lead of 1.3-2.7x, and bring 16 KB callbacks to 2.2-5.5x, on all five machines; with TLS and 8 stream links, 16 or 128 streams of 1 KB and 16 KB items move 1.2-1.3x WCF's bytes (median, section 29.2).

**Recommended between servers: 4-4.** From the links suite and WSL scaled on the five machines:

| Setting | Value | Why |
|---|--:|---|
| `CallLinks` | 4 | 16 KB calls gain 2.1-2.7x over one socket, 64 KB calls 3.7-6.7x and small calls 1.3-2.0x (medians). 8 adds 12-29% for most 16 KB and 64 KB calls and next to nothing for small ones; 16 makes small calls slower. On 4 call sockets 16 KB calls beat WCF's connection per call on every machine |
| `StreamLinks` | 4 | Streams 2.5-3.9x one stream link (medians). 8 pays for many concurrent streams of small items (64 B and 1 KB: 4.1-5.4x), adds up to 16% at 16 KB and gives the same or less from 64 KB up |
| `MaxLinks` (host) | 16 (default) | Grants 4-4 and 4-8 and caps what a peer can ask for |
| Clients, Blazor | 1-1 (default) | One socket is not their limit, and WebAssembly runs on one thread |

```jsonc
// appsettings.json of a server that dials another server
"Rpc": { "Endpoints": { "Orders": { "Dial": [{ "Host": "orders", "Port": 9000 }], "CallLinks": 4, "StreamLinks": 4 } } }
```

Queue consumers that drain a backlog side by side on one shared 4-4 link get about 0.8x of what they get on a connection each for messages of 1 KB and more (section 30.2): give a consumer that must drain fast a link of its own.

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
| `OnePerCore` | `false` | Keeps one hardware thread of each physical core among the CPUs of `Die` or `Cpus` (every CPU when neither is set), from the core layout the OS reports, so no two scheduler threads share a core. The recommended setting for heavy handlers (section 31.5). Set `Threads` at most to the cores it leaves; more threads share cores (logged) |

How it runs:

- The dispatch loop decodes the request as always, then queues the handler to one of the scheduler's threads and goes on with the next frame. Answers go out through the send loop as always.
- Each thread is the `SynchronizationContext` of what it runs: after an `await` a handler continues on the same thread (unless it uses `ConfigureAwait(false)`).
- Two-way calls go to one queue the threads share and whichever thread is free takes the next one, so they run concurrently, up to `Threads` at once, and a call never waits behind a busy thread while another is free (a thread first runs the continuations of its own calls and its one-way requests).
- One-way requests (and events) of a channel always go to the same thread and start in the order they were sent; while an asynchronous one runs, the next one waits, as on the dispatch loop.
- A scheduler belongs to the process: the first endpoint that defines a name creates its threads, later endpoints with the same name share them. The threads sleep while idle; there is no timer.
- A service that names a scheduler the endpoint does not define runs as usual, with a warning in the log.
- Pinning works on Windows (one processor group) and Linux; elsewhere the threads run unpinned, with a warning. Dies are read from the OS (Windows `GetLogicalProcessorInformationEx`, Linux `/sys/devices/system/cpu`).

What it costs: one queue hand-off per call to the scheduler's thread. One-way requests to a scheduler are not held back by it: when the handlers are slower than the sender for a long time, the scheduler's queue grows. Use a scheduler for heavy services; leave light ones on the default.

In short, from the measurements in [31.5 Handler schedulers](#315-handler-schedulers): a scheduler of N threads performs like the thread pool limited to N calls at once with a `SemaphoreSlim`, and either keeps light calls fast while a heavy service is busy. Pinning to one hardware thread of each core runs medium and heavy work 10-25% faster; pinning to both hardware threads of fewer cores is the worst choice; a die alone gains nothing.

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

The files live in `<Storage.Path>/<server name>/streams/<stream>/`.

**Appending.** `Append` is local and synchronous: it returns the record's number once the record is stored at the stream's durability, so it can serve as a write-ahead stream. `AppendAsync` does the same without holding the thread, and is the way to append from a peer. Appends are thread-safe, numbers follow the order in the file, and no reader can hold an append up. `kind` is a free byte per record that readers see, and can filter on, without deserializing. `RpcDurableStream<byte[]>` stores the bytes as they are.

- Numbers start at 1, rise by 1 and never start over, whatever is restarted or deleted.
- An append that fails because the disk is full throws and uses no number. When a flush fails, nobody knows what the disk holds: the stream refuses appends (`StreamFaulted`) until it is opened again; on a server, `server.Streams.Close(name)` and then `Declare`.
- A peer's appends travel in batches and keep their order. A batch in flight when the link dropped is sent again and stored once. Only when the server process itself ended in between can the peer not know: the append then fails with `AppendInDoubt`, and the record may or may not be in the stream.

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
_ = stream.HandleAsync(RpcDurableStreamBegin.Resume, [new News(client)]);          // a JobNewsBase
await stream.GetProxy<JobsProxy>().RunAsync(job);

// ---- A worker ----
sealed class Worker(IRpcEndpoint endpoint) : JobsBase(endpoint)
{
    protected override async Task? RunAsync(JobsProxy sender, RunRequest request, CancellationToken cancellationToken)
    {
        RpcDurableStreamMessage message = sender.StreamMessage!;
        if (!message.IsClaimed && !await message.TryClaimAsync()) { return; }       // only needed with RpcDistributionMode.Claim
        Result result = await DoAsync(request.Job, cancellationToken);
        await message.CompleteAsync(new FinishedRequest(request.Job.Id, "worker-3")); // done, and everyone gets the result
    }
}
```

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

**Storage.** The stream is in `<Storage.Path>/<server name>/streams/<stream>/`, like any durable stream, with the server's positions in its `host/` folder. A party keeps what it sent in `<Storage.Path>/<endpoint name>/streams/<stream>/sent/<client>/` (or `RpcDurableStreamPartyOptions.Directory`). Both use `Durability` `Write` by default: a message is in the operating system's cache before anything is sent, which survives a crash of the process and costs no wait for the disk. Set it in one place with `RpcDurableStreamHostOptions.Durability` on the server and `RpcDurableStreamPartyOptions.Durability` at a party:

| `Durability` | Before a message goes out, or counts as delivered, it is | Survives | Cost |
|---|---|---|---|
| `None` | In memory | Nothing; the fastest, for data that can be made again | None |
| `Write` (default) | In the operating system's cache | A crash or a kill of the process | No wait for the disk |
| `Flush` | On disk (fsync), the same as a durable queue's `Flush` | A power loss too | A wait for the disk. Everything that arrives while the disk works shares the next flush |

With `Flush` at a party, the message is written to disk while it travels, and the call answers when both the disk and the server are done. Everything is kept 30 days by default.

**Speed.** A message is one frame and one answer. A message read live travels as the stored bytes in blocks of up to 60 KB and is serialized once however many parties read it. The positions (confirmed, handled) are files mapped into memory, so moving one is a few stores without a system call. A stream has no thread and no timer of its own. Measurements: [31.6](#316-durable-streams).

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
| LZ4 | type name of `Lz4RpcCompression` | Needs the `K4os.Compression.LZ4` package |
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

A normal `byte[]` parameter is serialized inside the message: it is copied several times, compressed and encrypted as one block, and reassembled on the other side. That works, but a 100 MB call costs seconds. WebSocketLite has three faster ways. Pick by situation:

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
- **Browsers:** allow the app's origin with `BlobOrigins` (default: any origin; requests carry no credentials). For Blazor, add WebSocketLite.Blazor (section 12), or a browser client keeps payloads on the link (HttpClient in a browser is slower than the WebSocket).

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

### 11.4 Measured (100 MB, localhost)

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

The .NET rows from the 18.0.0 run, per transport, are in [31.2](#312-large-payloads).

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

## 13. Loopback (same process)

When an endpoint dials a local host name (`localhost`, `127.0.0.1`, the machine name) and a port that an `RpcServerHost` (or a listening `RpcClient`) **in the same process** serves, the link is made in memory: requests and responses are handed over by reference, with no serialization, socket, compression or encryption. Ordering and handler concurrency are exactly those of a socket link. Proxies, events, forwarding and reconnects all work the same.

- On by default (`"Loopback": true`); both ends must allow it. A PreSharedKey must still match. `client.IsLoopback` tells.
- Under ASP.NET, call `server.EnableLoopback(port)`.
- **Objects are shared:** once sent, a request (and a returned response) must not be modified by either side.
- Per channel, `GetProxyAsync<T>(loopback: LoopbackDetection.Disabled)` (or `GetSharedProxyAsync<T>(LoopbackDetection.Disabled)`) forces real serialization on that channel, so each side gets its own copies, while the rest of the link stays in memory.

---

## 14. Unix domain sockets (same machine)

When a client dials a server on the **same machine but another process**, the link moves to a Unix domain socket: no TCP, HTTP upgrade or WebSocket masking, and about 2x the throughput of a WebSocket. Everything above the socket is unchanged.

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

| Package | Target | Reference it in | What it adds |
|---|---|---|---|
| [`WebSocketLite`](https://www.nuget.org/packages/WebSocketLite) | net10.0, net11.0 | Every project that uses RPC | Core: clients, servers, transport, configuration, encryption, compression, Blobs, HTTP blob transfers, loopback, Unix sockets, forwarding, mesh (networks, roles, call signs). `RpcServerHost` can listen with the built-in `HttpListener` |
| [`WebSocketLite.CodeGen`](https://www.nuget.org/packages/WebSocketLite.CodeGen) | netstandard2.0 (analyzer) | The **contract project** (where the `[RpcService]` interfaces live) | Source generator: proxies, service bases, request/response types, contract ids |
| [`WebSocketLite.MemoryPack`](https://www.nuget.org/packages/WebSocketLite.MemoryPack) | net10.0, net11.0 | The **contract project** (one serializer package is required, see [section 1.1](#11-serializers)) | MemoryPack serializer for services' requests, responses and stream items (the fastest for .NET to .NET). Brings MemoryPack and its source generator |
| [`WebSocketLite.MessagePack`](https://www.nuget.org/packages/WebSocketLite.MessagePack) | net10.0, net11.0 | The **contract project**, instead of or next to MemoryPack | MessagePack for C# serializer (compact, version tolerant, readable from other languages). Brings MessagePack |
| [`WebSocketLite.Zstd`](https://www.nuget.org/packages/WebSocketLite.Zstd) | net10.0, net11.0 | Server and clients that compress (the contract project is simplest) | Zstandard compression (`zstd`), then the default provider; without it the default is the built-in Brotli ([section 9](#9-compression)) |
| [`WebSocketLite.XChaCha20`](https://www.nuget.org/packages/WebSocketLite.XChaCha20) | net10.0, net11.0 | Nothing, usually: `WebSocketLite.Blazor` brings it | Managed XChaCha20-Poly1305 for platforms whose OS has no ChaCha20-Poly1305 (browsers). Elsewhere the OS cipher is used |
| [`WebSocketLite.Kestrel`](https://www.nuget.org/packages/WebSocketLite.Kestrel) | net10.0, net11.0 | Server apps | Kestrel listener for `RpcServerHost` (picked up automatically when referenced), and `app.UseRpcBlobs(server)` for ASP.NET apps |
| [`WebSocketLite.Blazor`](https://www.nuget.org/packages/WebSocketLite.Blazor) | net10.0, net11.0 (Razor library) | Blazor WebAssembly apps | Fast browser path for Blob payloads over HTTP, and file uploads straight from `<InputFile>` (`BrowserFiles`) |

All packages are on NuGet.org: [nuget.org/profiles/WebSocketLite](https://www.nuget.org/profiles/WebSocketLite).

Namespaces: `WebSocketLite` (options, configuration, `RpcContracts`), `WebSocketLite.Shared` (attributes, flags, `RpcPeer`, `RpcChannel`, `IRpcBlob`), `WebSocketLite.Client` (`RpcClient`, `RpcClientFactory`), `WebSocketLite.Server` (`RpcServer`, `RpcServerHost`), `WebSocketLite.Blobs` (`RpcBlobs`, `RpcBlobTicket`, `RpcBlobException`), `WebSocketLite.Mesh` (`RpcMesh`, `RpcMeshOptions`, `RpcAgent`, `RpcNetworkKeys`), `WebSocketLite.Kestrel`, `WebSocketLite.Blazor`.

The DI extension methods (`AddRpcServerHost`, `AddRpcServer`, `AddRpcClient`, `AddRpcConfiguration`, `GetRpcServerHost`, ...) live in `WebSocketLite.Client.RpcComposition` and extend `IServiceCollection` / `IServiceProvider`.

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

**Runnable samples** are in the [WebSocketLite.Samples](https://github.com/WebSocketLite/WebSocketLite.Samples) repository (how to run each: [README.md](https://github.com/WebSocketLite/WebSocketLite.Samples#readme)); they use the NuGet packages, so they build with the .NET SDK alone:

| Folder | Shows |
|---|---|
| [GettingStarted](https://github.com/WebSocketLite/WebSocketLite.Samples/tree/main/GettingStarted) | The smallest thing to run: one service (sign-in, chat from the server to every client, three calls and a Blob upload), a console server, a console client and a Blazor client |
| [TradingDesk](https://github.com/WebSocketLite/WebSocketLite.Samples/tree/main/TradingDesk) | Everything together: Blazor traders behind an HTTPS gateway, a hub, an orders node, a SQLite db node, a market data node and three dealing desks on a mesh, started by one launcher; a login page, a floor chat, quotes, a price stream, an order queue, FIX-style execution reports replayed after restarts, mesh groups, app-to-app messages, per-method encryption and compression |

---

## 19. Setup checklist for a new project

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
| `SocketSendBufferSize` | `4194304` (4 MB) | both, Windows only | TCP send buffer of the sockets WebSocketLite dials and of its Kestrel listener. Windows defaults to 64 KB, which stalls a link with more than about 1 MB in flight (16 KB calls at 128 in flight: p99 21 ms instead of 2-4 ms). `0` keeps the system default. Ignored elsewhere: Linux and macOS size the buffer themselves. Under your own ASP.NET host set it on Kestrel: `builder.WebHost.UseSockets(o => o.CreateBoundListenSocket = ep => { var s = SocketTransportOptions.CreateDefaultBoundListenSocket(ep); s.SendBufferSize = 4 << 20; return s; })` |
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
| `BufferSize` | `4096` | Initial receive buffer of a link; it grows to fit the messages received, up to 64 KB |
| `MaxMessageSize` | `16777216` (16 MB) | Largest message accepted; a peer that sends more is disconnected. Includes Blob payloads: **raise it for large uploads** (e.g. `268435456`). 0 or negative disables the limit |
| `InterleavingThreshold` | `65536` (min `16384`) | Messages larger than this are sent in chunks interleaved with other traffic (section 24) |
| `ConnectTimeout` | `00:00:05` | One connection attempt, handshake included |
| `ReconnectInterval` | `00:00:05` | Delay between attempts while disconnected |
| `PingInterval` | `00:00:05` | Client heartbeat; `00:00:00` disables it |
| `RequestTimeout` | `00:00:30` | An unanswered two-way call fails after this (`TimeoutException`). **Raise it if single calls carry very large payloads over slow links**. Streaming calls are exempt (section 2.2) |
| `StreamWindow` | `256` (max `32768`) | Credit window of a stream: items a producer may send before the consumer has read them (section 2.2) |
| `StreamResume` | `00:02:00` | How long a stream a client reads from a server waits for a dropped link to come back before it fails with `LinkLost`; zero turns it off (section 2.2) |
| `Serializer` | empty | Serializer of services' messages and stream items: `MemoryPack`, `MessagePack` or your own; empty picks the only one the process has, MemoryPack when there are several (section 1.1). Clients must have it |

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

**`RpcClient`:** `Connected` (first link up), `Reconnected` (link restored, channels rebound), `Disconnected(DisconnectReason)` (`Graceful`, `Error`, `RemoteClosed`, `Timeout`) are `Func<Task>`-style and awaited; `PeerConnected(RpcPeer)`, `PeerDisconnected(RpcPeer, DisconnectReason)`, `ChannelReserved(RpcChannel)`, `ChannelReleased(RpcChannel)`, `StateChanged(ConnectionState)` (`Connecting` when a link starts, `Connected` once it is usable: handshake accepted, channels restored; section 4.1).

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
| `TimeoutException` ("RPC request timed out.") | No answer within `RequestTimeout`, or 960 calls stayed in flight on the link for the whole `RequestTimeout` so the call never went out |
| `InvalidOperationException` | The link is down (the call must be retried; the client reconnects by itself) |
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
dotnet test WebSocketLite.Tests -c Release --filter Category=Performance   # writes WebSocketLite.Tests/PerformanceResults/<time>-perf-run.md
dotnet run --project WebSocketLite.Benchmark -c Release -- --suite all         # two-process benchmark against SignalR, about 60 minutes (section 26.1)
```

Building needs the .NET 11 SDK and the .NET 10 runtime: the packages target net10.0 and net11.0, and the tests run on both. Apps on the .NET 10 SDK (10.0.4xx or later) use the net10.0 build. Release notes: `ReleaseNotes.txt`.

## 24. Large messages, interleaving and batching

- Messages larger than `InterleavingThreshold` (default 64 KB, minimum 16 KB) are sent as chunks interleaved with other channels' traffic, so a large message doesn't hold up small calls. The order within a channel is kept. Chunks are the threshold size while other messages wait, and up to 8 times that when the link is idle.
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

## 26. Performance

The two-process numbers below come from five Windows machines that ran the same self-contained `WebSocketLite.Benchmark --suite all` package (1 s warm-up and 3 s measured per cell) on the evening of 2026-12-17, with version 21.2.1, MemoryPack, .NET 10.0.16, Release and Server GC: every suite in one run, including durable queues against RabbitMQ (30.1), WCF (29.1, 29.2), several sockets per link (31.4) and handler schedulers (31.5). Each machine ran its own client and server; nothing crossed machines. Cells that looked off were run again the same evening with `--cells` and merged into the run folders; each folder's `reruns.md` lists what changed. $1 The comparisons with RabbitMQ (section 30: durable queues and durable streams) ran on the five machines in the evening of 2026-12-18 with version 22.0.0, every machine in Docker. E's screen was off for much of its run (last column), and Windows slows a laptop in that state.

| Machine | CPU | Logical CPUs | Dies (CCDs) | Memory | Memory speed | Power plan | Windows build | Notes |
|---|---|--:|--:|--:|--:|---|---|---|
| A (reference) | Ryzen 9 9950X | 32 | 2 | 64 GB | 5200 MT/s | High performance | 26300 | |
| B | Ryzen 9 9950X | 32 | 2 | 192 GB | 3600 MT/s | High performance | 26100 | |
| C | Ryzen 9 7940HX | 32 | 2 | 32 GB | 5200 MT/s | High performance | 26300 | |
| D | Ryzen 9 7940HS | 16 | 1 | 96 GB | 5600 MT/s | Balanced | 26300 | |
| E | Ryzen 9 7940HS (laptop) | 16 | 1 | 32 GB | 6400 MT/s (LPDDR5X) | Turbo | 26300 | The screen was off (Windows modern standby) for about two hours of the run: the matrix from about cell 241, compare, stream, parts of scale and push, WCF, links and the schedulers |

Three differences matter most in the results. A, B and C have two CPU dies, each with its own L3 cache, while D and E have one; code that hands work between threads pays more on two dies (section 27.5). B has the slowest memory and an older Windows build, and SignalR runs faster on B than on any other machine. While E's screen was off its WebSocketLite cells on Kestrel ran about 13% lower, so read a cell where only E stands out as the machine's state before reading it as the framework's.

**GC.** Both processes run Server GC with a fixed heap count (machine.json says "Server, fixed heaps"). The .NET default, a heap count that follows the load (DATAS), makes the runtime's allocation counter step back whenever it removes a heap, so allocation per call cannot be measured with it; `DOTNET_GCDynamicAdaptationMode=1` turns it back on for a comparison.

Tables and charts show the median of the five machines unless they name one, and ratios are the median of each machine's ratio; the cross-machine tables show each machine. Treat the numbers as relative: compare WebSocketLite with SignalR in the same cell rather than across tables, since repeated runs drift by 10-30% (E, a laptop, drifts most). SignalR runs with its defaults (one invocation at a time per connection; JSON sends `byte[]` as base64). Higher is better unless the column says otherwise.

**Like with like.** Every comparison with SignalR pairs the same work: WebSocketLite plain against SignalR plain, and WebSocketLite with TLS against SignalR with TLS (on a TLS link WebSocketLite skips its own encryption, so both encrypt once, in TLS). WebSocketLite's own encryption (`UseEncryption` without TLS) has no SignalR counterpart: rows and columns marked **WSL only** show what that feature costs against WebSocketLite plain, and no ratio or count against SignalR includes them. Compression is each framework's own (zstd for WebSocketLite, permessage-deflate for SignalR), so compressed cells compare two different codecs on the same payload, not identical work. Each machine's run is one folder with a CSV per suite, and every cell has a number (the `cell_no` column; `--cells` runs chosen cells again, section 26.1). Each folder of a 32-thread machine also holds `push-1die` and `push-2dies`, the push suite pinned to 16 logical CPUs on one die and spread over two (section 27.5). The stream blocks are JSON-like text, so zstd has work to do. The in-process numbers (test suite) are from the 16-thread laptop (machine E) in [WebSocketLite.Tests/PerformanceResults](https://github.com/WebSocketLite/WebSocketLite/tree/main/WebSocketLite.Tests/PerformanceResults) (`20261205-025738-*`). [README.html](https://websocketlite.github.io/WebSocketLite/) has an interactive table of every cell on every machine, and a tooltip on every outlier with the machine, its setup, how it differs from the others and a reading of the cause.

**Where WebSocketLite leads.** Every stream cell on every machine: 240 of 240 head-to-head cells (plain, TLS, compressed, TLS and compressed), 1.33-10.7x SignalR MessagePack (27.4). Small calls next to a running stream, where streams get a WebSocket of their own: 4.2-105x SignalR's calls per second with a p99 5-336 times lower, while the stream itself moves 2.1-5.6x the bytes (27.4). Calls without compression: 234 of 240 cells (27.2). Push to clients: 167 of 180 plain cells and 157 of 180 TLS cells (27.5). Against WCF on .NET Framework 4.8 over net.tcp, 64 B and 1 KB with 16 or 128 in flight on every machine: calls at 1.2-6.8x and callbacks at 1.5-8.1x, with TLS 1.6-9.2x and 2.0-9.6x; one stream of 1 KB or 16 KB items with TLS at 1.4-3.4x its bytes (29.1). Durable queues against RabbitMQ in Docker on all five machines: 13-19x its consumption and 7.5-9.9x with publishers and consumers at once for 64 B and 1 KB messages (medians), with fsync on both sides (30.1). Durable streams against RabbitMQ streams: 1.6-1.8x its appends and 2.9-22x its replay for 64 B and 1 KB messages (30.3). Between servers, with a link on several sockets (WSL scaled, 29.2), 16 KB calls run at 1.3-2.7x WCF and 16 KB callbacks at 2.2-5.5x on every machine.

Against MagicOnion 7.12 (gRPC) on one connection each: calls in 89 of 90 cells (1.05-5.66x) and callbacks in all 90 (1.04-15.0x), and one stream of 1 KB or 16 KB items at 1.17-3.86x its bytes on every machine (28.1).

**Open items.** Six results are behind where they should be:

1. **Push streams to many clients on two dies.** Streams to 10 or 100 clients on A, B and C run behind SignalR in 8 of 18 plain cells (0.52-0.98x) and 13 of 18 with TLS (0.58-0.99x), where D and E, with one die, run at 0.95-2.1x with 64 B and 1 KB items. Push in general costs several times the server CPU per message on two dies; pinned to one die, those machines are the fastest of the five. Section 27.5.
${1}On Windows (A, B and C in the run of 2026-12-17, which had no Docker), publishing and consuming 64-byte messages together with fsync per group commit ran at 2,500-38,000 messages/s, while publishing alone ran at 18,000-60,000 and the same cells with `Write` at 1.0-1.3 million. In Linux containers the same `Flush` cell runs at 270,000-542,000 on all five machines (2026-12-18), and the stall seen earlier with 64 KB messages on E did not come back. A consumer's acknowledgements and the publisher's flushes should share a group commit; my guess, to be checked with a profile, is that on NTFS they queue behind each other. On Windows the same cells ran 1.9-3.4x faster with the publisher and the consumer on one link, which points the same way. Section 30.1.
3. **Many large calls in flight against WCF.** 16 KB calls with 16 or 128 in flight run at 0.76-1.14x WCF net.tcp (0.66-1.14x with TLS): WCF spreads them over one connection each, WebSocketLite carries them on one connection, whose send and receive loops then bound it at about 1.5 GB/s of payload each way on A. One at a time, with small messages, and in plain 16 KB callbacks (1.03-2.08x) WebSocketLite leads on nearly every machine. On a link with 4 call sockets (section 4.3) 16 KB calls run at 1.31-2.72x WCF (TLS 1.31-2.36x) on all five machines, so between servers the gap closes by configuration; on the default single call socket it stays. Sections 29.1 and 29.2.
4. **Several streams on one link.** Streams to one client share its stream link: on A and B 16 streams of 1 KB items deliver about a quarter of what one stream does (A: 727 MB/s against 2,724), elsewhere at most about the same, while WCF, with one connection per stream, moves 2-17 times the bytes with 16 or 128 streams. With 8 stream links (section 4.3) the same streams move 1.5-9.8x what they move on one stream link: 1.2-1.3x WCF's bytes with TLS (median; under WCF on B) and about 0.6x plain (median), still short of WCF without TLS. Against MagicOnion on one connection it is the same story: 16 or 128 streams of 64-byte items run at 0.22-1.06x MagicOnion and 1 KB items on A and B at 0.30-0.59x without TLS, while 8 stream links lead it on every median (28.2). Sections 29.1, 29.2 and 30.1.
${1}6. **Large records in durable streams.** Appending 64 KB records to a durable stream over a link runs at 0.40x a RabbitMQ stream (12,700 against 29,400 a second, medians) and is no faster with durability `None`, so the cost is in the path of the bytes to the host, not in the disk. On E, the laptop, `Write` streams of 64 KB records stalled (318 appends a second, three cells without a delivery) and one cell of service calls failed with `RpcNotDeliveredException`. Section 30.3.



### 26.1 How it is measured

| Tool | What it runs | Output |
|---|---|---|
| Test suite, `Category=Performance` | In one process (client and server share the CPUs, both sides counted): part 1 echo against SignalR, part 2 forwarding cost, part 2b forwarding over each transport, part 3 transports (same/other process x WebSocket/Unix socket/loopback), part 4 100 MB serialized against Blob, part 5 streams against SignalR, then the loopback, codec, serializer and compression studies. 3 s per cell (`WSL_PERF_SECONDS`), about 45 minutes | `WebSocketLite.Tests/PerformanceResults/<time>-perf-run.md` plus one CSV per part; `WSL_PERF_RUN=<stamp>` adds parts to an existing report |
| `WebSocketLite.Benchmark` | Two processes on loopback TCP, a console client and a console server it starts, so each side's CPU and allocations are measured on their own. Suites: `matrix` (TLS x encryption x compression x interleaving x auth x size x calls in flight, plus small calls during a 1 MB transfer), `compare` (hosts and security), `stream`, `scale` (1-128 connections), `push` (server to client: one-way per connection, group, stream, two-way; 1-100 clients, 64 B-16 KB), `queue` (durable queues against RabbitMQ, section 30.1), `wcf` (against WCF on .NET Framework 4.8, Windows, sections 29.1 and 29.2), `magiconion` (against MagicOnion, section 28), `links` (calls and streams over 1 to 16 sockets per link, section 31.4), `scheduler` (handler schedulers, section 31.5) | `BenchmarkResults/benchmark-<time>-<suite>.md` and `.csv` |
| `WebSocketLite.Benchmark --suite all` | Every suite, each against its own server process (on 32 or more logical CPUs also the push suite on half of them, one die and then two, about 9 minutes more; queue first, so a stopped Docker shows at once): about 2 h 40 min to 2 h 50 min on the five machines (on Windows it ends with the WCF suite once more, clients and servers pinned to different halves of the CPUs); `--long` doubles the time per cell (2 s + 6 s); `--parts` picks suites, `--cores N` limits both processes to N logical CPUs, `--auth off` or `on` keeps one auth setting; every cell has a fixed number (matrix from 1, compare 1001, stream 2001, scale 3001, push 4001, queue 5001, wcf 6001, push-1die 7001, push-2dies 8001, links 9001, scheduler 10001, wcf-pinned 11001, magiconion 12001), shown in the console and in the `cell_no` column, and `--cells 12,381,4030-4035` runs only those cells | A folder `<machine>-<N>t-<time>` with `machine.json`, `summary.md`, `console.log` and each suite's md + csv |
| `WebSocketLite.Benchmark report <folder> <folder>...` | Puts complete runs from several machines (or core counts) side by side | `cross-<time>.md` |
| `WebSocketLite.Benchmark merge <run> <cells run>` | Puts the cells of a `--cells` run into the complete run of the same machine, replacing the rows with the same numbers | The run's CSVs, and `reruns.md` with the old and new rows |

To compare machines, `publish.ps1` builds a self-contained zip (no SDK needed on the target) with `run-full.cmd` / `run-full.sh` (it installs a trusted localhost certificate for the TLS cells first when needed) and `compare-runs.cmd`. Details: [WebSocketLite.Benchmark/README.md](https://github.com/WebSocketLite/WebSocketLite/blob/main/WebSocketLite.Benchmark/README.md).

---

## 27. Compared with SignalR

**Summary.** Each result is WebSocketLite's divided by SignalR's, the middle of five machines unless it says otherwise; above 1x WebSocketLite is ahead.

WebSocketLite leads in every row except **Streams to many clients**. One connection per client on both sides, SignalR with its faster MessagePack protocol.

| Scenario | Result | | Details |
|---|--:|---|---|
| **Small calls** | **1.8x** | SignalR's calls / second | 64 B, 128 in flight; 1.4x with TLS. 1 KB calls 2.6x, 16 KB calls 3.0x. Ahead in 234 of 240 cells without compression. |
| **Server calls client** | **3.0x** | SignalR's callbacks / second | 64 B, 10 clients; 2.1x with TLS. With 1 or 100 clients 1.8x. Ahead in 87 of 90 cells. |
| **One stream** | **3.0x** | SignalR's items / second | 1 KB items; 1.7x with TLS. 16 KB items 3.2x, with TLS 1.6x. Ahead in 240 of 240 cells, both directions. |
| **Streams to many clients** | **0.65x** | **SignalR leads** | One stream of 1 KB items to each of 100 clients; level with TLS. 16 KB items 0.94x. 64 B items 1.2x, with TLS 0.66x. Behind mostly on CPUs with two dies; with 10 clients 1.2-1.6x. |
| **Calls next to a stream** | **13x** | SignalR's calls / second | 64 B calls while a 16 KB stream runs on the same connection; 4.4x with TLS. The slowest 1% of calls (p99) take 92 µs against 15 ms. The stream itself moves 3.7x the bytes. |

ASP.NET Core SignalR is the default choice for real-time .NET, and the closest thing to WebSocketLite. Both keep a long-lived connection and let either side call the other. They make different trade-offs: SignalR aims at reach (any browser, any network, several client languages, managed scale-out); WebSocketLite aims at .NET-to-.NET systems that need typed contracts, many concurrent conversations per link and low overhead. Measured results are in section 26.

| Aspect | WebSocketLite | SignalR |
|---|---|---|
| Contract | A C# interface; generated typed proxy and service base on both sides, checked at compile time | Hub classes; clients call hub methods by string name; typed `Hub<T>` for server-to-client calls |
| Serialization | Pluggable, binary: MemoryPack, MessagePack or your own (derive from `RpcSerializer`) | JSON or MessagePack |
| Direction | Either peer hosts services and calls the other; servers can dial clients | Clients call hubs; servers invoke client handlers, with return values since .NET 7 |
| Concurrency per connection | Many channels; two-way calls run concurrently, up to 960 in flight per link (more wait for a place) | One hub invocation at a time per client by default (`MaximumParallelInvocationsPerClient`) |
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
| Durable queues | `RpcDurableQueue<T>`: messages stored on the server (fsync, OS cache or memory), publisher confirms, competing consumers with acks, retries, dead letters, TTL and delays | None built in; a separate broker |
| Clients | .NET, including Blazor WebAssembly | .NET, JavaScript / TypeScript, Java and more |
| Support | One author | Microsoft, part of ASP.NET Core, large ecosystem |

**When SignalR fits better:** plain JavaScript or mobile clients, browsers behind proxies that block WebSockets, groups that span many servers without a mesh, or a managed service to scale out. **When WebSocketLite fits better:** .NET services and Blazor apps that call each other heavily, need many independent conversations on one link, move large binary payloads, run several processes on one machine, or route between servers.

### 27.1 Calls against SignalR (two processes)

`--suite matrix`, one connection, a `byte[]` echo, TLS off, auth off, WebSocketLite in the same Kestrel server as SignalR. Median of the five machines:

| Payload | WSL calls/s, 128 in flight | SignalR MessagePack | SignalR JSON | vs MessagePack | WSL CPU µs/call | MessagePack CPU µs/call | JSON CPU µs/call |
|---|--:|--:|--:|--:|--:|--:|--:|
| 64 B | 1,061,505 | 548,912 | 449,578 | 1.84x | 7.4 | 27.1 | 30.7 |
| 1 KB | 883,711 | 344,970 | 196,287 | 2.61x | 10.9 | 35.9 | 53.5 |
| 16 KB | 67,998 | 22,379 | 41,960 | 2.99x | 117 | 341 | 158 |
| 256 KB | 2,433 | 1,175 | 368 | 1.95x | 1,607 | 4,779 | 2,591 |

CPU is client plus server per call. A 64-byte call one at a time allocates about 530 bytes on the client and 400 on the server, against 1,490 and 1,050 for SignalR MessagePack; at 128 in flight about 340 and 210 against 1,710 and 1,060. The figures are the same on every machine.

**The Windows send buffer.** Windows gives a TCP socket a 64 KB send buffer. With about 2 MB of 16 KB calls in flight, a link with that buffer stops and starts: every 10-30 ms all its calls finish in one burst, so p99 reaches 20-40 ms while p50 stays near 2 ms. WebSocketLite sets 4 MB on the sockets it dials and on its Kestrel listener (`SocketSendBufferSize`, Windows only). Plain 16 KB calls at 128 in flight run at 56,992-98,816 calls/s across the machines, with p99 from 1.9 ms (B) to 3.8 ms (E; A 2.0 ms, C 2.3 ms, D 3.2 ms). SignalR JSON's p99 for the same cell is 17-43 ms.

WebSocketLite against SignalR MessagePack on each machine, calls/s at 128 in flight:

| Machine | 64 B | 1 KB | 16 KB | 256 KB | 64 B, TLS | 1 KB, TLS | 16 KB, TLS | 256 KB, TLS |
|---|--:|--:|--:|--:|--:|--:|--:|--:|
| A: 9950X, 32 threads | 1.76x | 2.66x | 3.23x | 1.78x | 1.39x | 2.30x | 1.99x | 2.18x |
| B: 9950X, 32 threads | 2.52x | 2.61x | 2.38x | 1.80x | 1.80x | 1.79x | 1.69x | 2.09x |
| C: 7940HX, 32 threads | 1.64x | 2.56x | 3.04x | 2.07x | 1.23x | 2.15x | 1.96x | 2.33x |
| D: 7940HS, 16 threads | 1.84x | 2.54x | 2.83x | 2.38x | 1.35x | 2.27x | 1.88x | 2.73x |
| E: 7940HS, 16 threads | 2.13x | 2.61x | 2.99x | 1.95x | 1.61x | 2.47x | 2.14x | 2.47x |

Latency of one call at a time (p50, median of the five machines): 64 B 56 µs against 66 µs for SignalR MessagePack and 69 µs for JSON; 1 KB 56 / 69 / 73 µs; 16 KB 80 / 118 / 110 µs; 256 KB 460 / 1,070 / 764 µs. The 64-byte p50 on each machine: A 44 against 46 µs, B 39 against 45, C 61 against 66, D 65 against 70 (Balanced power plan: each call pays a core wake-up), E 56 against 70.

**SignalR with parallel invocations.** SignalR runs one hub invocation of a client at a time by default (`MaximumParallelInvocationsPerClient` 1), so calls in flight on one connection wait for each other on the server. The matrix and the compare and scale suites also run SignalR MessagePack on a hub with it raised to 128 ("SignalR MsgPack par"). It changes nothing measurable here: against the default hub, 0.92-1.14x per cell and 1.00x on the geometric mean of the 320 matrix cells with 16 or 128 in flight, so every ratio above holds against both. The echo hub method returns synchronously, so its invocations finish before the next one is read either way; a hub method that awaits I/O would gain more from the setting.

**Small calls during a large transfer:** 16 64-byte calls in flight on one channel while a 1 MB echo runs on another. Median small-call latency, median of the five machines: WebSocketLite 214 µs, SignalR MessagePack 3,856 µs, SignalR JSON 5,635 µs (18x and 26x); across the five machines WebSocketLite 203-304 µs against 2,114-4,213 µs for MessagePack. The 1 MB echo itself runs at 330 MB/s with interleaving (834 MB/s with interleaving off, when the small calls wait behind whole 1 MB frames: p50 1,273 µs) against 464 MB/s for SignalR MessagePack; bulk data belongs in [Blob methods](#11-large-payloads-blobs). A stream next to calls is a different case: section 27.4.

**In one process** (test suite part 1, machine E, 3 s cells, 32 in flight), WebSocketLite against SignalR MessagePack: 64 B 484,002 vs 374,969 (1.29x), 1 KB 301,428 vs 250,414 (1.20x), 16 KB 51,036 vs 19,412 (2.63x), 256 KB 1,748 vs 721 (2.42x). CPU per call at 1 KB: 17.3 µs, against 41.1 for MessagePack and 53.0 for JSON. With TLS: 64 B 396,578 vs 321,471 (1.23x), 16 KB 26,663 vs 15,741 (1.69x).

### 27.2 Security, compression and auth

The same matrix, every combination of TLS, WebSocketLite encryption (`UseEncryption`, AES-GCM here) and zstd (`UseCompression`, level Low), calls/s at 128 in flight, auth off, median of the five machines. The payload is text, so zstd has something to compress. SignalR has no encryption of its own; its compression is WebSocket permessage-deflate. Rows with WSL encryption on are WSL only (compare them with the same row with encryption off); the like-for-like rows are WSL encryption off against SignalR with the same TLS setting.

| TLS | WSL encryption | Compression | 64 B | 1 KB | 16 KB | 256 KB |
|---|---|---|--:|--:|--:|--:|
| off | off | off | 1,061,505 | 883,711 | 67,998 | 2,433 |
| off | off | zstd | 1,052,412 | 255,741 | 30,950 | 1,876 |
| off | on | off | 607,876 | 659,091 | 56,624 | 2,397 |
| off | on | zstd | 600,327 | 227,234 | 28,323 | 1,828 |
| on | off | off | 910,458 | 586,178 | 35,297 | 2,442 |
| on | off | zstd | 870,883 | 233,422 | 27,843 | 1,791 |
| on | on | off | 542,161 | 443,746 | 33,260 | 2,261 |
| on | on | zstd | 563,570 | 211,022 | 23,237 | 1,798 |
| WSL on HttpListener | off | off | 900,399 | 635,406 | 44,831 | 898 |
| SignalR MessagePack | | off | 548,912 | 344,970 | 22,379 | 1,175 |
| SignalR MessagePack | | deflate | 654,251 | 218,865 | 8,817 | 187 |
| SignalR MessagePack, TLS | | off | 630,916 | 259,953 | 17,401 | 1,010 |
| SignalR MessagePack, TLS | | deflate | 630,620 | 196,780 | 8,241 | 181 |
| SignalR JSON | | off | 449,578 | 196,287 | 41,960 | 368 |
| SignalR JSON, TLS | | deflate | 527,162 | 130,410 | 44,569 | 280 |

What to take from it:

- **Without compression and without its own encryption, WebSocketLite is ahead of SignalR MessagePack in 234 of 240 cells** across the five machines (TLS off and on, auth off and on, every size and 1, 16 or 128 in flight). The six exceptions are within 8%: four 1 KB calls with 16 in flight on B (0.92-0.96x) and one 64 B call at a time on A and D (0.96x and 0.97x); the fifth open item.
- **TLS or WSL encryption, not both.** The benchmark host registers sockets without `transportEncrypted`, so its "TLS on, encryption on" rows encrypt twice. A real host listening with TLS (`UseTls`, `CertificatePath`, or `RegisterClientAsync(..., transportEncrypted: true)`) skips WSL encryption on those links and lands on the "TLS on, encryption off" row. Without TLS, WSL encryption costs 35-44% of throughput on 64-byte calls at 128 in flight on A, C, D and E (an AES-GCM seal and open per message) and less as messages grow; at 16 in flight, 64-byte and 1 KB calls run at 0.88-1.09x SignalR MessagePack, which encrypts nothing, and 16 KB and 256 KB calls at 1.90-2.75x. B pays the most: 55% on 64-byte calls, against 36% on A with the same CPU, and 0.73-0.89x SignalR at 16 in flight; the data is in cache, so the platform (build, possibly memory integrity) is a likelier cause than its memory speed.
- **Compression costs CPU that loopback doesn't pay back.** zstd at level Low turns a 1 KB echo from 884,000 into 256,000 calls/s here (median of the five machines), because loopback moves bytes for free. On a real network the smaller messages win once the link, not the CPU, is the limit: the test suite's compression study (`*-perf-compression.csv`) ranks the algorithms and levels by link speed. Leave `UseCompression` off on fast LANs and on loopback; turn it on per service (`RequireCompression`) for large compressible data over slow links. Messages under 1 KB are never compressed (`MinCompressLength`), so the 64-byte rows match with and without zstd. Most of the cells where SignalR MessagePack is ahead are compressed ones (its permessage-deflate against zstd).
- **Latency of one call** moves less: 44.5 µs plain, 45.4 µs with WSL encryption (WSL only), 48.6 µs with TLS, 48.8 µs with both, against 46.0 µs (51.5 µs with TLS) for SignalR MessagePack at 64 B on machine A.

**Auth.** Every matrix cell ran twice back to back, auth off and then on. With auth on, WebSocketLite opens its channel with a token and the handler checks it the way section 10 ("Authorization per method") shows: compared once, then `RpcChannel.TryGetTrust` on every later call. SignalR connects with a bearer token (an authentication handler reads it) and calls a hub method with `[Authorize]`, which evaluates the policy on every invocation. Change from auth off to auth on, geometric mean over all cells of each framework on each machine:

| | Calls/s | p50 latency | CPU per call |
|---|--:|--:|--:|
| WebSocketLite, Kestrel | -0.5% to +0.0% | -0.3% to +1.1% | +0.2% to +1.0% |
| WebSocketLite, HttpListener | -4.8% to -1.4% | +0.9% to +3.4% | -1.0% to +3.6% |
| SignalR MessagePack | -6.5% to -3.2% | +2.3% to +6.7% | +4.0% to +6.7% |
| SignalR MessagePack, parallel invocations | -6.9% to -3.3% | +2.9% to +7.5% | +3.9% to +6.2% |
| SignalR JSON | -6.4% to -3.1% | +2.8% to +6.3% | +1.9% to +6.8% |

A trusted channel makes WebSocketLite's check nearly free; SignalR pays for the policy on each call.

The `compare` suite (hosts and security, in the same folders) repeats a subset of these cells.

### 27.3 Scaling with connections

`--suite scale`: N connections at once, 16 calls in flight each, both processes on the same machine. One connection is bound by its own three loops, so throughput grows with connections until the CPUs are shared out. Machine A:

| Scenario | 1 conn | 8 conns | 32 conns | 128 conns | Peak | Server CPU µs/call at peak |
|---|--:|--:|--:|--:|--:|--:|
| WSL Kestrel, 64 B | 284,333 | 1,290,828 | 2,437,411 | 3,389,400 | **3,389,400** (128) | 4.22 |
| WSL Kestrel + WSL encryption, 64 B | 250,543 | 1,087,756 | 2,443,316 | 3,040,432 | 3,040,432 (128) | 4.68 |
| WSL Kestrel + TLS, 64 B | 265,062 | 1,177,234 | 2,344,644 | 3,149,394 | 3,149,394 (128) | 4.61 |
| WSL HttpListener, 64 B | 267,274 | 921,444 | 2,127,535 | 2,241,501 | 2,640,390 (64) | 5.05 |
| SignalR MessagePack, 64 B | 256,691 | 838,059 | 517,322 | 391,673 | 976,392 (16) | 13.72 |
| SignalR MessagePack + TLS, 64 B | 207,544 | 766,303 | 480,374 | 384,932 | 851,532 (16) | 16.49 |
| SignalR MessagePack, parallel invocations, 64 B | 249,785 | 821,722 | 511,118 | 391,526 | 962,854 (16) | 14.03 |
| WSL Kestrel, 1 KB | 255,100 | 1,029,704 | 1,843,397 | 2,293,642 | 2,293,642 (128) | 6.83 |
| WSL Kestrel + TLS, 1 KB | 190,796 | 762,459 | 1,125,608 | 1,378,227 | 1,378,227 (128) | 8.82 |
| SignalR MessagePack, 1 KB | 199,870 | 541,607 | 466,193 | 377,721 | 625,365 (16) | 21.60 |

Peak 64-byte calls/s on each machine:

| Machine | WSL Kestrel | SignalR MessagePack | Ratio |
|---|--:|--:|--:|
| A: 9950X, 32 threads | 3,389,400 | 976,392 | 3.5x |
| B: 9950X, 32 threads | 4,565,418 | 1,954,060 | 2.3x |
| C: 7940HX, 32 threads | 3,490,224 | 937,656 | 3.7x |
| D: 7940HS, 16 threads | 2,896,018 (64) | 793,860 | 3.6x |
| E: 7940HS, 16 threads | 2,775,959 (64) | 744,096 | 3.7x |

SignalR peaks at 8-16 connections and falls back after on A, C, D and E (A: 392,000 calls/s at 128); on B (1.95 million calls/s; B is the one machine on Windows build 26100) it nearly holds its peak to 128 connections; with parallel invocations it peaks at the same counts. WebSocketLite keeps growing to 128 connections on A, B and C and peaks at 64 on D and E (16 threads), where 128 stays within 8% of the peak, at about 0.3 of SignalR's server CPU per call. Each two-way call takes its pending-call object from a lock-free slot per CPU core, so 2,048 calls in flight share no lock. At 128 connections the 64-byte p99 on machine A is 0.9 ms for WebSocketLite and 20.4 ms for SignalR MessagePack.

### 27.4 Streams

One stream at a time on one connection, whole streams back to back (per stream 100,000 ints, or blocks of JSON-like text: about 2 MB of them in two processes, 20,000 1 KB or 2,000 16 KB in one), default credit window (256 items, and about 512 KB for items over 2 KB). Server to client is an `IAsyncEnumerable` result (SignalR: a streaming hub method read with `StreamAsync`); client to server an `IAsyncEnumerable` parameter (SignalR: a client-to-server stream).

Two processes (`--suite stream`), items/s, median of the five machines. The ratio column (the median of each machine's ratio) pairs WSL plain with SignalR MessagePack and WSL TLS with MessagePack TLS; the two WSL only columns have no SignalR counterpart and compare with WSL plain:

| Direction | Item | WSL plain | WSL encryption (WSL only) | WSL zstd + encryption (WSL only) | WSL TLS | SignalR MessagePack | MessagePack TLS | SignalR JSON | WSL vs MessagePack (plain / TLS) |
|---|---|--:|--:|--:|--:|--:|--:|--:|--:|
| server -> client | int | 3,647,980 | 3,783,393 | 3,613,629 | 3,527,847 | 1,906,866 | 1,886,862 | 1,232,024 | 1.81x / 1.77x |
| server -> client | 1 KB | 1,851,472 | 1,654,809 | 1,310,826 | 1,455,959 | 629,402 | 821,806 | 366,379 | 2.96x / 1.74x |
| server -> client | 4 KB | 494,527 | 438,331 | 310,795 | 372,384 | 125,529 | 211,447 | 121,252 | 3.99x / 1.73x |
| server -> client | 8 KB | 225,908 | 193,889 | 119,165 | 186,618 | 75,117 | 103,328 | 78,467 | 3.14x / 1.68x |
| server -> client | 16 KB | 110,091 | 91,738 | 27,134 | 90,035 | 34,463 | 54,695 | 61,455 | 3.16x / 1.63x |
| server -> client | 32 KB | 53,664 | 42,949 | 16,148 | 47,903 | 17,043 | 26,419 | 25,596 | 2.68x / 1.74x |
| client -> server | int | 4,054,741 | 3,859,856 | 3,605,223 | 3,439,475 | 2,252,585 | 2,186,032 | 1,511,654 | 1.69x / 1.44x |
| client -> server | 1 KB | 1,299,502 | 1,362,236 | 1,284,267 | 885,861 | 369,087 | 316,862 | 197,400 | 3.04x / 2.66x |
| client -> server | 4 KB | 467,305 | 383,078 | 300,315 | 219,541 | 94,062 | 80,012 | 92,558 | 3.40x / 2.61x |
| client -> server | 8 KB | 189,424 | 175,487 | 115,376 | 100,201 | 47,317 | 40,221 | 82,548 | 3.74x / 2.38x |
| client -> server | 16 KB | 85,477 | 69,624 | 24,557 | 38,860 | 23,789 | 20,246 | 61,323 | 3.32x / 1.84x |
| client -> server | 32 KB | 60,162 | 51,694 | 14,777 | 23,457 | 12,057 | 10,190 | 16,272 | 4.20x / 2.30x |


Across the five machines WebSocketLite leads SignalR MessagePack in all 60 plain cells and all 60 TLS cells (1.65-6.13x plain, 1.41-2.89x with TLS), and in all 120 compressed cells, zstd against permessage-deflate (1.33-10.7x); per int item it uses 0.53-0.94 µs of CPU (both sides together) against 2.74-4.00 µs for SignalR MessagePack. Large items are paced by bytes: with items over 2 KB a stream keeps about 512 KB unacknowledged instead of 256 items, so a plain client-to-server stream of 32 KB items runs at 46,000-79,400 items/s on every machine (2.3-5.6x SignalR MessagePack) without filling the 4 MB socket send buffer.

WSL only: with zstd on, a stream of text blocks is bound by the codec, which runs in the link's send loop: 8 KB items at 98,000-152,000 per second, the same with or without WSL encryption on every machine (within 3%), so encryption adds nothing measurable on top of compression.

**Calls next to a stream.** Interleaving orders frames before they reach the socket, but a running stream keeps about 512 KB in the socket buffers, and a call queued behind those bytes waits for them; on a lossy network it also waits for the stream's retransmits. So a client link carries streams on a WebSocket of its own by default (`RpcOptions.StreamLink`, on the listen port unless `StreamPort` names another; see 4.2). `--suite stream` measures it: 4 callers make 64-byte echo calls back to back on their own channels while a stream of 16 KB blocks runs flat out on another channel of the same connection; SignalR runs both on its hub connection. Median of the five machines, TLS off:

| Stream direction | Setup | Calls/s | p50 µs | p99 µs | Stream MB/s |
|---|---|--:|--:|--:|--:|
| server -> client | WebSocketLite | 58,237 | 60 | 92 | 1,707 |
| server -> client | WebSocketLite, stream link off | 20,083 | 109 | 245 | 878 |
| server -> client | SignalR MessagePack | 4,811 | 240 | 15,256 | 467 |
| client -> server | WebSocketLite | 78,105 | 49 | 76 | 1,296 |
| client -> server | WebSocketLite, stream link off | 26,924 | 102 | 223 | 648 |
| client -> server | SignalR MessagePack | 2,286 | 1,475 | 17,185 | 326 |

On every machine and in every TLS and compression setting the calls run at 4.2-105x SignalR's rate (11-45x plain, the most with the stream going up) with a p99 5-336 times lower, while WebSocketLite's stream moves 2.1-5.6x SignalR's bytes. Against WebSocketLite with the stream on the calls' socket, the separate link gives the calls 2.2-3.8x the rate and a p99 2.2-8.4 times lower, and the stream runs faster too (1.0-2.4x). Calls per second with the stream link on, plain, down / up: A 80,481 / 101,876, B 99,735 / 103,004, C 58,237 / 78,105, D 56,078 / 74,644, E 54,834 / 73,770. The test suite's part 7 (`DedicatedStreamLinkPerformanceTests`) runs the same setup through a network emulator: with 1% loss on a WAN path a call's p50 drops from 450 ms to 31 ms, with 2% loss and 50 ms delay from 1.4 s to 62 ms. The raw cells are `stream-calls.csv` in each machine folder.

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

### 27.5 Server to client: one-way calls, groups, streams and two-way calls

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

**Two processes, against SignalR, three payload sizes.** `WebSocketLite.Benchmark --suite push` (part of `--suite all`) runs the same four methods with the clients in one process and the server in another: a `byte[]` of JSON-like text of 64 B, 1 KB or 16 KB to 1, 10 and 100 clients, for WebSocketLite plain, with zstd + its own encryption and with TLS, and SignalR MessagePack plain and with TLS (`Clients.Client(id).SendAsync` per connection, `Clients.All.SendAsync`, a `ChannelReader` hub stream, client results with `InvokeAsync`). Throughput rounds carry about 512 KB per client; latency is one message to every client, from the request that starts it until the last client has it. 1 s + 3 s per cell, TLS off, messages delivered per second, WebSocketLite / SignalR MessagePack, the median of the five machines; the ratio is the median of each machine's ratio, so it can differ from the quotient of the two medians (a cell where it is under 1 lists every machine):

| Clients | Size | One-way per channel | Group | Stream | Two-way |
|--:|--:|--:|--:|--:|--:|
| 1 | 64 B | 1.80M / 1.17M (1.52x) | 1.73M / 1.14M (1.52x) | 2.68M / 1.16M (2.48x) | 366k / 199k (1.83x) |
| 1 | 1 KB | 1.04M / 936k (1.10x) | 1.01M / 820k (1.25x) | 1.33M / 903k (1.48x) | 302k / 170k (1.69x) |
| 1 | 16 KB | 82k / 79k (1.10x) | 82k / 77k (1.13x) | 90k / 80k (1.18x) | 24k / 14k (1.43x) |
| 10 | 64 B | 1.56M / 1.06M (1.59x) | 1.32M / 1.13M (1.17x) | 2.38M / 2.67M (1.29x) | 2.34M / 823k (2.97x) |
| 10 | 1 KB | 3.35M / 921k (3.39x) | 1.24M / 993k (1.25x) | 3.76M / 2.44M (1.57x) | 1.73M / 830k (2.29x) |
| 10 | 16 KB | 411k / 228k (1.80x) | 395k / 227k (1.77x) | 333k / 264k (1.18x) | 230k / 155k (1.32x) |
| 100 | 64 B | 3.77M / 1.04M (3.05x) | 3.03M / 1.39M (1.56x) | 4.50M / 6.14M (1.24x) | 5.03M / 2.78M (1.77x) |
| 100 | 1 KB | 3.22M / 934k (2.05x) | 2.65M / 1.25M (1.43x) | 2.62M / 4.09M (0.65x) [A 0.52x, B 0.65x, C 0.53x, D 0.95x, E 1.00x] | 3.07M / 2.11M (1.39x) |
| 100 | 16 KB | 343k / 209k (1.54x) | 341k / 226k (1.43x) | 234k / 245k (0.94x) [A 0.89x, B 1.06x, C 0.90x, D 0.94x, E 0.94x] | 308k / 240k (1.25x) |


With TLS on both sides (WebSocketLite with TLS against SignalR MessagePack with TLS), msg/s ratio, the median of each machine's ratio:

| Clients | Size | One-way per channel | Group | Stream | Two-way |
|--:|--:|--:|--:|--:|--:|
| 1 | 64 B | 1.47x | 2.43x | 2.06x | 1.33x |
| 1 | 1 KB | 1.52x | 1.70x | 1.59x | 1.49x |
| 1 | 16 KB | 1.70x | 1.71x | 1.66x | 1.18x |
| 10 | 64 B | 4.92x | 2.07x | 0.95x | 2.10x |
| 10 | 1 KB | 4.27x | 3.07x | 1.23x | 1.98x |
| 10 | 16 KB | 1.77x | 1.80x | 1.24x | 1.30x |
| 100 | 64 B | 3.15x | 1.54x | 0.66x | 1.63x |
| 100 | 1 KB | 3.29x | 2.00x | 0.99x | 1.36x |
| 100 | 16 KB | 1.63x | 1.52x | 0.94x | 1.39x |


**Streams to one client** keep up with one-way calls on the same link: 16 KB items reach 79,000-139,000 items/s (1.1-1.8x SignalR, 1.6-1.7x with TLS) against 71,000-152,000 for one-way calls, and 1 KB items 1.4-1.8x SignalR on every machine. With 10 clients 16 KB streams run at 1.1-1.7x, with 100 clients at 0.89-1.06x.

**One die against two.** Push is where the machines differ most. The same cell, 64-byte one-way calls per channel to 10 clients, TLS off, in the full run (all logical CPUs) and in the two passes `--suite all` adds on machines with 32 or more logical CPUs, the push suite pinned to half of them: first on one die (the first 16 CPUs, `push-1die`), then 8 on each die (`push-2dies`). D and E have one die and 16 logical CPUs; their full runs are the comparison:

| Machine | Run | WebSocketLite msg/s | SignalR msg/s | WSL server CPU µs/msg | SignalR server CPU µs/msg |
|---|---|--:|--:|--:|--:|
| A: 9950X | all 32 CPUs, two dies | 1.47M | 1.06M | 9.64 | 16.07 |
| A: 9950X | 16 CPUs, one die | 9.13M | 2.57M | 1.01 | 4.47 |
| A: 9950X | 16 CPUs, two dies | 4.93M | 2.32M | 1.97 | 4.91 |
| B: 9950X | all 32 CPUs, two dies | 1.55M | 0.97M | 10.84 | 15.85 |
| B: 9950X | 16 CPUs, one die | 10.52M | 2.61M | 0.89 | 3.20 |
| B: 9950X | 16 CPUs, two dies | 3.93M | 1.55M | 2.60 | 5.52 |
| C: 7940HX | all 32 CPUs, two dies | 1.56M | 0.99M | 8.93 | 18.01 |
| C: 7940HX | 16 CPUs, one die | 8.01M | 2.35M | 1.04 | 4.75 |
| C: 7940HX | 16 CPUs, two dies | 4.75M | 1.91M | 2.17 | 5.89 |
| D: 7940HS | all 16 CPUs, one die | 6.97M | 2.07M | 1.19 | 5.44 |
| E: 7940HS | all 16 CPUs, one die | 6.88M | 2.01M | 1.19 | 5.35 |

On one die the 16-core desktops are the fastest machines of the five: A and B deliver 9.1-10.5 million messages per second at 0.9-1.0 µs of server CPU each, 1.3-1.5x D and E. The same 16 CPUs spread over two dies deliver 37-59% as much at 2-2.9x the CPU (A, B and C), and all 32 CPUs a fifth to a seventh as much at 9-12x the CPU. SignalR shows the same pattern, less steeply (2.57M on one die, 2.32M spread, 1.06M on all CPUs on A). The cost is cache lines moving between the dies and threads waking each other across them: the server's sender, each link's send loop and the client's receive loops hand messages along through shared queues, and with all 32 CPUs the thread pool runs the 10 links' loops on both dies. Two-way calls, which wait for each answer, lose less (A: 3.31M on one die, 1.20M on all CPUs). On a two-die server, an affinity mask that keeps the process on one die (Task Manager, `start /affinity`, or `DOTNET_PROCESSOR_COUNT` with an affinity mask) delivers the most for push-heavy work; it is the first open item.

Across the full runs SignalR MessagePack is ahead in 13 of 180 plain cells (WebSocketLite plain against SignalR plain) and 23 of 180 TLS cells, mostly streams to 10 and 100 clients on A, B and C (21 of the 36; the rest five streams on D and E, four group cells, three one-way and three two-way cells). With compression (zstd against permessage-deflate) it is ahead in 23 of 180 and, with TLS, 19 of 180 cells, mostly one 1 KB message to one client at a time, where zstd costs more CPU than deflate, and streams on the two-die machines. On D and E, 64-byte and 1 KB messages to 10 and 100 clients run at 2.1-3.6x SignalR for one-way calls, 1.4-1.9x for groups, 0.95-2.1x for streams, 1.3-2.3x for two-way calls.

Server CPU per delivered 64-byte message at 100 clients (TLS off), machine A against machine D:

| Method | WebSocketLite, A | SignalR, A | WebSocketLite, D | SignalR, D |
|---|--:|--:|--:|--:|
| One-way per channel | 15.98 µs | 23.49 µs | 1.09 µs | 4.19 µs |
| Group | 17.98 µs | 20.31 µs | 1.36 µs | 2.23 µs |
| Stream | 6.16 µs | 8.88 µs | 0.77 µs | 0.68 µs |
| Two-way | 3.25 µs | 6.10 µs | 1.79 µs | 3.46 µs |

With zstd + encryption a stream of 1 KB items to 100 clients carries 5.9M msg/s against 2.9M for one-way calls on the same link (machine A): compression and encryption run once per frame of packed items. Fan-out latency is close for both frameworks (medians of the five machines; one way, per channel, to a group or as a stream): for 64 B and 1 KB 57-65 µs to one client (SignalR 67-75 µs) and 250-330 µs to 100 (SignalR 240-300 µs); for 16 KB to 100 clients 0.47-0.54 ms (SignalR 0.49-0.62 ms).

What this means:
- **Streams carry the most with small items:** 1.2-1.6x one-way calls with ticks, 2.6-3x with compression and encryption. The sender packs the items that are ready into one frame, so one frame header, compression pass and encryption tag cover several items. Across processes a stream to one client now keeps up with one-way calls at every size; to 10 and 100 clients on two-die machines it can trail them (the first open item).
- **Groups and one-way calls are close in throughput:** per-link work dominates (envelope, compression, encryption, the socket, and the client's receive). A group still serializes once instead of once per member, allocates nothing per member on the server (150 against 205 B per delivered tick), and costs less CPU at 100 clients. The saving grows with the cost of serializing the message. A group is also the only one of the four that needs no loop over channels, follows clients across reconnects, and spans a mesh.
- **Two-way calls cost 2-8x** in throughput in one process and add an answer per message. Use them only when the server needs the answer. Against SignalR's client results WebSocketLite leads on every machine at 100 clients (1.3-1.9x for 64 B and 1 KB), and by 2.3-3.8x with 10 clients on the two-die machines.
- **Against SignalR** the largest lead is in one-way calls per connection (1.4-3.6x with 10 or 100 clients on machine A; 2.1-3.6x for 64 B and 1 KB on D and E): SignalR's `Clients.Client(id).SendAsync` costs more per call than its `Clients.All`, while WebSocketLite's per-channel call is as cheap as its group send.
- **Latency is the same** for one-way calls, groups and streams at a given load (tens of µs to one client or ten, about 250 µs to fan out to 100 clients from one process). Streams have the tightest p99.

So: push market data with groups (one serialization, membership kept across reconnects, mesh-wide). Use a stream per subscriber for per-client feeds that must not lose items or that need backpressure (execution reports with a sequence number, history, exports). Use two-way calls only when the server needs an answer.

---

## 28. Compared with MagicOnion

[MagicOnion](https://github.com/Cysharp/MagicOnion) is the closest relative of WebSocketLite among the .NET RPC frameworks: the contract is a C# interface, messages are binary, and the server can call the client. It builds on gRPC and HTTP/2 where WebSocketLite has its own frames over WebSocket. Both run on Kestrel and the same .NET, so this comparison is about the frameworks and their protocols, not about their runtimes.

**Summary.** Each result is WebSocketLite's divided by MagicOnion's, the middle of five machines unless it says otherwise; above 1x WebSocketLite is ahead.

WebSocketLite leads in every row except **Many tiny streams**. Where MagicOnion has two ways to do the same thing ([explained here](#28-compared-with-magiconion)), the faster one counts. Both sides use one connection; **Multi-link streams** shows what more sockets do.

| Scenario | Result | | Details |
|---|--:|---|---|
| **Small calls** | **3.1x** | MagicOnion's calls / second | 64 B, 128 in flight. One at a time 1.1x; 16 KB calls 1.2-1.4x. Ahead in 89 of 90 cells. |
| **Server calls client** | **12.6x** | MagicOnion's callbacks / second | 64 B, 128 in flight. One at a time 1.3x; 16 KB callbacks with 128 in flight 1.4x. Ahead in 90 of 90 cells. |
| **One stream** | **1.6x** | MagicOnion's MB / second | 1 KB items; 1.8x with TLS. 16 KB items 1.4x, with TLS 2.5x. 64 B items are level. 1 KB and 16 KB: ahead on all five machines. |
| **Many tiny streams** | **0.66x** | **MagicOnion leads** | 64 B items, 16 streams at once on both sides, each side on one connection. 0.56x with TLS. With 16 connections on each side: 1.1x. |
| **Multi-link streams** | **1.4x** | MagicOnion's items / second | The same 16 streams of 64 B items, WebSocketLite with [8 stream links](#43-several-sockets-per-link-calllinks-streamlinks) against MagicOnion on 16 connections. 1.2x with TLS; 128 streams against 128 connections 2.3x. 1 KB and 16 KB items: 1.02-1.34x. |

MagicOnion can do the same job in two ways. The comparison runs both and counts the faster one:

- **Calls: unary or StreamingHub.** A unary call is a gRPC request of its own, so many run side by side, but each carries the cost of an HTTP/2 request. A StreamingHub keeps one gRPC stream open and sends every call as a small message on it: less work per call, but the calls of one hub run one after another.
- **Streams: a flush per item or batched.** By default gRPC sends each item as soon as it is written. Batched, the server tells gRPC to hold items back and sends them every 32 KB: more items per second, but the app has to do this itself, and on a slow stream an item waits for the next flush.
- **Callbacks** with an answer have one way: a StreamingHub's client results.

![WebSocketLite against MagicOnion on one connection](images/magiconion.svg)

| Aspect | WebSocketLite | MagicOnion |
|---|---|---|
| Runtime | .NET 10 and 11 on both ends, Blazor WebAssembly | Servers on .NET 8 or later; clients also on .NET Framework 4.6.1 and later, .NET Standard 2.0, and Unity 2022.3 or later with IL2CPP |
| Protocol | Its own frames over WebSocket | gRPC over HTTP/2 |
| Contract | A C# interface; one generated proxy for calls, callbacks and streams | C# interfaces, of two kinds: unary services, and StreamingHubs with a receiver interface for the client |
| Serialization | Pluggable: MemoryPack, MessagePack or your own | MessagePack, or your own; MemoryPack as a preview package |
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

### 28.1 Measured on one connection

`--suite magiconion` (part of `--suite all`) ran on the five machines of section 26 in the night of 2026-12-18: WebSocketLite 21.2.1 against MagicOnion 7.12 on gRPC for .NET 2.85, 276 cells per machine, 1 s warm-up and 3 s measured, none failed. Client and server run in separate processes on one machine, with the same .NET and GC settings, and the frameworks of one setting run back to back. Three patterns: calls (client to server, a `byte[]` each way), callbacks (the server calls the client with a `byte[]` and waits for a number back) and streaming (server to client). MagicOnion runs in both of its ways and the faster one counts, chosen per machine and cell: for calls unary or a StreamingHub, for streams a flush per item (gRPC's default) or per 32 KB, the size WebSocketLite packs small items up to. Callbacks have one way, client results of a StreamingHub. Kestrel's limit of 100 HTTP/2 streams per connection is raised to 1,024, so 128 calls in flight do not wait for each other. Each framework uses its default serializer; a `byte[]` is copied as it is by both.

Calls or callbacks per second, streaming in MB/s; the median of the five machines (the ratios are the median of each machine's ratio):

| Pattern | Size | In flight | WSL | MagicOnion | WSL vs MagicOnion | WSL TLS | MagicOnion TLS | WSL vs MagicOnion, TLS |
|---|---|--:|--:|--:|--:|--:|--:|--:|
| Calls | 64 B | 1 | 19,968 | 16,988 | 1.11x | 17,481 | 14,091 | 1.24x |
| Calls | 64 B | 16 | 284,187 | 120,659 | 2.07x | 242,055 | 98,067 | 2.08x |
| Calls | 64 B | 128 | 965,846 | 311,483 | 3.12x | 842,693 | 270,154 | 3.29x |
| Calls | 1 KB | 1 | 20,325 | 17,008 | 1.21x | 16,509 | 13,476 | 1.23x |
| Calls | 1 KB | 16 | 221,786 | 110,926 | 1.80x | 172,477 | 89,028 | 1.69x |
| Calls | 1 KB | 128 | 808,897 | 293,034 | 2.94x | 586,681 | 223,411 | 2.71x |
| Calls | 16 KB | 1 | 14,368 | 12,735 | 1.17x | 11,404 | 9,408 | 1.21x |
| Calls | 16 KB | 16 | 72,641 | 52,794 | 1.38x | 42,694 | 32,525 | 1.27x |
| Calls | 16 KB | 128 | 79,170 | 54,760 | 1.25x | 41,863 | 27,628 | 1.38x |
| Callbacks | 64 B | 1 | 20,640 | 16,982 | 1.29x | 17,895 | 13,669 | 1.28x |
| Callbacks | 64 B | 16 | 280,057 | 79,277 | 2.94x | 243,923 | 71,446 | 3.01x |
| Callbacks | 64 B | 128 | 1,054,496 | 79,614 | 12.60x | 972,893 | 70,197 | 12.64x |
| Callbacks | 1 KB | 1 | 20,132 | 16,316 | 1.23x | 16,901 | 13,056 | 1.29x |
| Callbacks | 1 KB | 16 | 250,414 | 77,620 | 2.80x | 202,882 | 69,287 | 2.77x |
| Callbacks | 1 KB | 128 | 950,303 | 77,503 | 10.73x | 772,331 | 68,848 | 10.87x |
| Callbacks | 16 KB | 1 | 16,418 | 15,713 | 1.16x | 14,804 | 12,135 | 1.22x |
| Callbacks | 16 KB | 16 | 105,922 | 63,810 | 1.45x | 79,341 | 52,921 | 1.40x |
| Callbacks | 16 KB | 128 | 102,038 | 65,229 | 1.41x | 69,812 | 53,853 | 1.42x |
| Streaming, MB/s | 64 B | 1 | 251 | 193 | 1.09x | 202 | 208 | 0.94x |
| Streaming, MB/s | 64 B | 16 | 522 | 921 | 0.66x | 487 | 932 | 0.56x |
| Streaming, MB/s | 64 B | 128 | 531 | 928 | 0.68x | 469 | 931 | 0.59x |
| Streaming, MB/s | 1 KB | 1 | 2,156 | 1,318 | 1.60x | 1,779 | 870 | 1.84x |
| Streaming, MB/s | 1 KB | 16 | 1,406 | 1,527 | 1.23x | 1,182 | 1,202 | 0.99x |
| Streaming, MB/s | 1 KB | 128 | 1,373 | 1,508 | 1.30x | 1,258 | 1,311 | 1.10x |
| Streaming, MB/s | 16 KB | 1 | 2,174 | 1,558 | 1.35x | 1,864 | 561 | 2.54x |
| Streaming, MB/s | 16 KB | 16 | 2,013 | 1,666 | 1.18x | 1,632 | 1,243 | 1.24x |
| Streaming, MB/s | 16 KB | 128 | 1,948 | 1,623 | 1.16x | 1,733 | 1,217 | 1.23x |
Over all machines, calls run at 1.05-5.66x; the one cell behind is D with 128 plain 16 KB calls in flight (0.98x). Callbacks run at 1.04-15.0x. MagicOnion reaches the same rate with 16 in flight as with 128; the likely reason is that the messages of a StreamingHub pass one by one through a single gRPC stream, while WebSocketLite packs small calls in flight into shared WebSocket messages. With 16 KB payloads copying the bytes dominates and the two come closer. One stream of 1 KB or 16 KB items moves 1.17-3.86x MagicOnion's bytes on every machine; with 64-byte items it is 0.81-1.30x.

With 16 or 128 streams at once WebSocketLite shares one stream link between them, and its 64-byte items fall behind: 0.22-1.06x, worst on B. 1 KB items run at 0.30-0.59x on A and B without TLS (B also with TLS) and at 0.88-1.34x on C, D and E; 16 KB items at 0.96-1.70x everywhere. This is the fourth open item of section 26.

WebSocketLite against MagicOnion on each machine, with TLS (the size, then the number in flight):

| Machine | Calls 64 B, 16 | Calls 1 KB, 128 | Calls 16 KB, 128 | Callbacks 1 KB, 128 | 1 stream, 16 KB | 16 streams, 1 KB | 16 streams, 64 B |
|---|--:|--:|--:|--:|--:|--:|--:|
| A: 9950X, 32 threads | 2.88x | 3.01x | 1.41x | 10.38x | 2.54x | 1.37x | 0.52x |
| B: 9950X, 32 threads | 1.78x | 3.96x | 1.36x | 8.87x | 1.72x | 0.59x | 0.28x |
| C: 7940HX, 32 threads | 2.57x | 2.71x | 1.52x | 11.22x | 3.45x | 1.32x | 0.56x |
| D: 7940HS, 16 threads | 1.82x | 2.09x | 1.29x | 14.27x | 3.86x | 0.96x | 0.65x |
| E: 7940HS, 16 threads | 2.08x | 2.10x | 1.38x | 10.87x | 2.17x | 0.99x | 0.75x |
What a call or an item costs, without TLS, WebSocketLite / MagicOnion (the median of the five machines):

| Pattern | Size | In flight | p50, µs | p99, µs | Server CPU, µs | Client CPU, µs | Server bytes allocated | Client bytes allocated |
|---|---|--:|--:|--:|--:|--:|--:|--:|
| Calls | 64 B | 1 | 47 / 58 | 91 / 74 | 78.8 / 93.8 | 66.2 / 90.4 | 400 / 234 | 528 / 2,096 |
| Calls | 64 B | 128 | 133 / 408 | 189 / 569 | 2.7 / 32.0 | 4.8 / 29.3 | 212 / 2,951 | 339 / 6,705 |
| Calls | 16 KB | 128 | 1,551 / 2,220 | 2,383 / 3,640 | 59.9 / 130.0 | 37.2 / 92.1 | 16,753 / 19,395 | 16,751 / 23,378 |
| Callbacks | 64 B | 1 | 48 / 58 | 63 / 75 | 80.5 / 81.0 | 61.1 / 100.0 | 456 / 816 | 408 / 2,164 |
| Callbacks | 64 B | 128 | 118 / 1,576 | 194 / 1,935 | 5.7 / 56.9 | 2.4 / 48.5 | 269 / 775 | 220 / 1,738 |
| Callbacks | 16 KB | 128 | 1,178 / 1,957 | 1,621 / 2,347 | 32.9 / 76.8 | 29.4 / 65.8 | 439 / 1,518 | 16,649 / 18,096 |
| Streaming | 1 KB | 1 | - | - | 1.5 / 2.8 | 1.5 / 2.1 | 8 / 27 | 1,049 / 1,070 |
| Streaming | 16 KB | 1 | - | - | 23.0 / 32.0 | 20.6 / 26.1 | 155 / 468 | 16,415 / 16,810 |
With 128 calls of 64 bytes in flight the server spends about a twelfth of the CPU per call and allocates about a fourteenth. One at a time the CPU is close, since most of it goes into waking threads. Two medians of the p99 are worse than MagicOnion's: 64-byte calls one at a time without TLS (91 µs against 74) and 16 KB callbacks with 128 in flight over TLS (11.6 ms against 2.8 ms).

### 28.2 More connections

HTTP/2 clients often open several connections, so with 16 and 128 in flight the suite also gives each call, callback or stream a connection of its own, on both sides. WebSocketLite appears three times against that MagicOnion: still on its one connection, on as many connections as MagicOnion, and on one connection whose link has 4 call sockets and 8 stream links (WSL scaled, section 4.3). Medians of the five machines, above 1 WebSocketLite is ahead:

| Pattern | Size | In flight | WSL, one connection | the same, TLS | WSL, as many connections | the same, TLS | WSL scaled | the same, TLS |
|---|---|--:|--:|--:|--:|--:|--:|--:|
| Calls | 64 B | 16 | 2.14x | 2.18x | 1.38x | 1.22x | 1.90x | 1.84x |
| Calls | 64 B | 128 | 4.16x | 4.35x | 1.21x | 1.19x | 5.35x | 5.40x |
| Calls | 1 KB | 16 | 1.90x | 1.61x | 1.21x | 1.18x | 1.65x | 1.55x |
| Calls | 1 KB | 128 | 3.80x | 3.11x | 1.23x | 1.13x | 4.23x | 4.06x |
| Calls | 16 KB | 16 | 1.04x | 0.81x | 1.22x | 1.18x | 1.66x | 1.36x |
| Calls | 16 KB | 128 | 0.85x | 0.61x | 1.34x | 1.35x | 1.58x | 1.49x |
| Callbacks | 64 B | 16 | 2.24x | 2.11x | 1.31x | 1.23x | 1.79x | 1.79x |
| Callbacks | 64 B | 128 | 4.83x | 4.86x | 1.25x | 1.27x | 5.31x | 5.87x |
| Callbacks | 1 KB | 16 | 2.19x | 1.98x | 1.27x | 1.22x | 1.74x | 1.77x |
| Callbacks | 1 KB | 128 | 4.15x | 3.99x | 1.26x | 1.18x | 4.62x | 4.50x |
| Callbacks | 16 KB | 16 | 1.37x | 0.93x | 1.29x | 1.14x | 1.66x | 1.77x |
| Callbacks | 16 KB | 128 | 0.80x | 0.71x | 1.46x | 1.30x | 1.82x | 1.80x |
| Streaming | 64 B | 16 | 0.46x | 0.42x | 1.12x | 1.12x | 1.39x | 1.19x |
| Streaming | 64 B | 128 | 0.42x | 0.37x | 1.84x | 1.55x | 2.30x | 2.30x |
| Streaming | 1 KB | 16 | 0.38x | 0.39x | 1.12x | 1.36x | 1.06x | 1.34x |
| Streaming | 1 KB | 128 | 0.40x | 0.40x | 0.92x | 0.94x | 1.05x | 1.06x |
| Streaming | 16 KB | 16 | 0.38x | 0.41x | 1.05x | 1.11x | 1.02x | 1.19x |
| Streaming | 16 KB | 128 | 0.39x | 0.47x | 0.90x | 0.90x | 1.10x | 1.14x |
- **Small calls and callbacks:** one WebSocketLite connection beats 16 or 128 MagicOnion connections on every machine, 1.01-5.0x for calls and 1.08-5.2x for callbacks (leaving out one odd cell on E, where MagicOnion's 64-byte callbacks over TLS dropped to a third of their plain rate).
- **16 KB calls and callbacks:** MagicOnion on many connections passes one WebSocketLite socket (0.61-1.04x for calls, 0.71-1.37x for callbacks, medians). With several sockets on the link WebSocketLite leads again, 1.4-1.8x.
- **As many connections on both sides:** WebSocketLite leads every call and callback cell on every machine, calls 1.02-1.70x. Streams are mixed: 1.1-1.8x with 64-byte items, 0.90-1.36x with larger ones.
- **Streams:** 16 or 128 MagicOnion connections move 2 to 3 times what one WebSocketLite stream link does. WSL scaled brings every median to 1.02x or more, and 54 of the 60 machine cells.

For many busy streams or large calls between servers, set `StreamLinks` and `CallLinks` (section 4.3); clients with small calls do well on the defaults. [README.html](https://websocketlite.github.io/WebSocketLite/#magiconion) has an interactive chart of every cell on every machine.

---

## 29. Compared with WCF

**Summary.** Each result is WebSocketLite's divided by WCF's, the middle of five machines unless it says otherwise; above 1x WebSocketLite is ahead.

WebSocketLite leads with small messages and single streams, WCF with **Many large calls** and **Many streams** at once. WebSocketLite uses one connection; WCF (.NET Framework 4.8, net.tcp) opens one per call or stream in flight. **With more sockets** shows WebSocketLite on 4 call sockets.

| Scenario | Result | | Details |
|---|--:|---|---|
| **Small calls** | **5.5x** | WCF's calls / second | 64 B, 128 in flight; the same with TLS. One at a time 1.5x, with TLS 1.8x. 1 KB calls 4.4x. Ahead in 73 of 90 cells. |
| **Server calls client** | **5.8x** | WCF's callbacks / second | 64 B, 128 in flight; 6.6x with TLS. One at a time 1.8x; 16 KB callbacks with 128 in flight 1.2x. Ahead in 89 of 90 cells. |
| **One stream** | **1.1x** | WCF's MB / second | 1 KB items; 2.3x with TLS. 16 KB items 1.3x, with TLS 2.3x. With TLS ahead on all five machines. |
| **Many large calls** | **0.83x** | **WCF leads** | 16 KB calls, 128 in flight: one connection against 128. 0.78x with TLS. One at a time: 1.6x, with TLS 2.1x. |
| **Many streams** | **0.18x** | **WCF leads** | 16 streams of 1 KB items on one stream link against 16 connections of raw bytes. 0.36x with TLS. With 8 stream links: 0.63x, with TLS 1.2x. |
| **With more sockets** | **1.7x** | WCF's calls / second | The same 16 KB calls, WebSocketLite with [4 call sockets](#43-several-sockets-per-link-calllinks-streamlinks). 2.1x with TLS; 16 KB callbacks 3.5x. Ahead on all five machines. |

WCF is where many .NET services still run: .NET Framework 4.8 services with `[ServiceContract]` interfaces over net.tcp, named pipes or HTTP. WebSocketLite covers the same ground for .NET 10 and 11, with the contract still a C# interface, so a WCF service maps onto it method by method. The two differ in how they use a connection: WCF runs one call at a time per channel and scales by opening more channels; WebSocketLite runs every call, callback and stream of a client on one link.

| Aspect | WebSocketLite | WCF |
|---|---|---|
| Runtime | .NET 10 and 11, Windows, Linux, macOS, Blazor WebAssembly | Servers on .NET Framework 4.8 (Windows); clients also on .NET through the `System.ServiceModel` packages; CoreWCF, a community port, hosts services on .NET |
| Contract | A C# interface; proxy and service base generated at compile time | `[ServiceContract]` interfaces; proxies from `ChannelFactory<T>` or generated with svcutil from WSDL |
| Serialization | Pluggable, binary: MemoryPack, MessagePack or your own | `DataContractSerializer` (binary XML on net.tcp, text XML on HTTP) or `XmlSerializer` |
| Calls back to the client | Either peer hosts services and calls the other, with return values, on the same link | Duplex callback contracts on net.tcp, named pipes and WSDualHttp |
| Concurrency per connection | Many channels and up to 960 two-way calls in flight per link (more wait for a place), large messages interleaved | One channel per connection; parallel calls need more channels (or `ConcurrencyMode.Multiple` on a shared one) |
| Streaming | `IAsyncEnumerable` / `ChannelReader` of typed items in both directions, flow control, resume after a dropped link; Blobs for bulk bytes | One `Stream` per message with `TransferMode.Streamed`; no typed item streams |
| Transports | WebSocket; Unix socket on the same machine and in-memory in the same process, both automatic | net.tcp, named pipes, HTTP (SOAP), MSMQ, UDP |
| Hosting | Own listener (Kestrel or HttpListener) or inside an ASP.NET Core app | IIS / WAS, a Windows service, or `ServiceHost` in any process |
| Reconnect | Automatic; channels, subscriptions, groups and streams restored | None: a faulted channel is recreated by app code; WS-ReliableMessaging for retries within a session |
| Security | TLS, or its own Curve25519 + AES-GCM / XChaCha20 encryption with an optional pre-shared key; per-channel auth tokens | Transport (TLS, Windows) or message security (WS-Security), Windows, certificate and user name credentials |
| Compression | Zstd, Brotli or LZ4 per message, levels per method | GZip or Deflate on the binary encoder (custom binding) |
| Server-to-server routing | Forwarding proxies; a mesh with networks, roles and call signs | `RoutingService`; WS-Discovery |
| Fan-out | Groups, serialized once per send | None built in: a loop over callback channels |
| Durable queues | `RpcDurableQueue<T>` on any server | The MSMQ binding (Windows) |
| Interoperability | .NET peers only | SOAP and WSDL for clients in other languages |

**When WCF fits better:** clients in other languages that speak SOAP, MSMQ, WS-* security standards, or a service that must stay on .NET Framework. **When WebSocketLite fits better:** moving off .NET Framework, Linux and containers, Blazor clients, callbacks and streams on one connection, and reconnects that restore the session.

### 29.1 Measured

`--suite wcf` (part of `--suite all` on Windows) compares WebSocketLite with WCF on .NET Framework 4.8, the stack many .NET services still run on, in three patterns, each without and with TLS: calls (client to server, a `byte[]` each way), callbacks (the server calls the client, a `byte[]` each way; WCF through a duplex callback contract) and streaming (server to client; WCF's streamed transfer, a `Stream`). Client and server run in separate processes on the same machine; WCF runs in a .NET Framework 4.8 companion program (`WebSocketLite.Benchmark.Wcf`, built with the benchmark). WebSocketLite runs on the benchmark server (Kestrel) with every call, callback or stream in flight on one connection; WCF runs net.tcp and gets one channel (connection) per call, callback or stream in flight, its best case. With TLS both use the benchmark's localhost certificate and no client credential. The median of the five machines, calls or callbacks per second, streaming in MB/s:

| Pattern | Size | In flight | WSL | WCF net.tcp | WSL TLS | WCF net.tcp TLS |
|---|---|--:|--:|--:|--:|--:|
| Calls | 64 B | 1 | 19,069 | 10,706 | 17,686 | 8,272 |
| Calls | 64 B | 16 | 278,735 | 109,322 | 240,010 | 77,499 |
| Calls | 64 B | 128 | 956,091 | 187,744 | 837,233 | 153,632 |
| Calls | 1 KB | 1 | 20,501 | 11,770 | 16,716 | 7,931 |
| Calls | 1 KB | 16 | 216,812 | 107,593 | 173,558 | 75,958 |
| Calls | 1 KB | 128 | 826,002 | 181,922 | 586,040 | 151,295 |
| Calls | 16 KB | 1 | 14,534 | 7,976 | 12,095 | 4,661 |
| Calls | 16 KB | 16 | 72,353 | 70,370 | 42,833 | 44,447 |
| Calls | 16 KB | 128 | 78,044 | 98,051 | 43,830 | 56,550 |
| Callbacks | 64 B | 1 | 21,662 | 10,401 | 18,211 | 6,932 |
| Callbacks | 64 B | 16 | 291,803 | 100,217 | 248,463 | 71,106 |
| Callbacks | 64 B | 128 | 1,097,976 | 185,126 | 958,727 | 144,660 |
| Callbacks | 1 KB | 1 | 20,574 | 10,447 | 17,248 | 6,848 |
| Callbacks | 1 KB | 16 | 254,621 | 96,832 | 205,473 | 69,296 |
| Callbacks | 1 KB | 128 | 994,589 | 179,926 | 783,124 | 142,882 |
| Callbacks | 16 KB | 1 | 17,152 | 7,314 | 15,277 | 4,288 |
| Callbacks | 16 KB | 16 | 105,382 | 63,331 | 78,717 | 40,250 |
| Callbacks | 16 KB | 128 | 107,282 | 104,319 | 70,691 | 60,334 |
| Streaming, MB/s | 1 KB | 1 | 2,246 | 1,732 | 1,765 | 579 |
| Streaming, MB/s | 1 KB | 16 | 1,706 | 9,293 | 1,258 | 3,953 |
| Streaming, MB/s | 1 KB | 128 | 1,619 | 8,854 | 1,251 | 4,004 |
| Streaming, MB/s | 16 KB | 1 | 2,285 | 1,718 | 1,835 | 580 |
| Streaming, MB/s | 16 KB | 16 | 2,084 | 9,292 | 1,766 | 3,824 |
| Streaming, MB/s | 16 KB | 128 | 1,984 | 8,832 | 1,715 | 4,037 |

On each machine, 64 B and 1 KB with 16 or 128 in flight: calls at 1.2-6.8x WCF and 1.6-9.2x with TLS, callbacks at 1.5-8.1x and 2.0-9.6x with TLS; at 128 in flight the median 64-byte call takes 76-145 µs against 306-867 µs. One small message at a time WebSocketLite leads on every machine but B, where plain calls run at 0.85-0.86x WCF; with TLS it leads everywhere, 1.3-2.6x. 16 KB one at a time: 1.2-2.3x plain, 1.9-3.6x with TLS. With 16 or 128 large calls in flight WCF catches up or leads: 16 KB calls at 0.76-1.14x (TLS 0.66-1.14x), because WCF spreads them over 16 or 128 connections while WebSocketLite carries them on one (the third open item). 16 KB callbacks with 128 in flight run at 1.03-1.59x (TLS 0.98-2.01x).

Streaming: one stream of 1 KB or 16 KB items moves 0.9-1.5x WCF's bytes plain and 1.4-3.4x with TLS. With 16 or 128 streams at once WCF moves 3-17 times the bytes plain and 2-8 times with TLS: each WCF stream is a raw byte stream on its own connection, while WebSocketLite's streams share one stream link and deliver items with framing, credit and pacing; on A and B 16 streams of 1 KB items deliver about a quarter of what one stream does (A: 727 MB/s against 2,724), the fourth open item. With 64-byte items the comparison does not hold: a WCF `Stream` has no item boundaries, so its rows count bytes (`wcf.md` lists them).

WebSocketLite against WCF on each machine, with TLS (the size, then the number in flight):

| Machine | Calls 64 B, 16 | Calls 1 KB, 128 | Calls 16 KB, 128 | Callbacks 1 KB, 128 | 1 stream, 16 KB | 16 streams, 16 KB |
|---|--:|--:|--:|--:|--:|--:|
| A: 9950X, 32 threads | 3.44x | 3.97x | 0.77x | 5.38x | 3.37x | 0.53x |
| B: 9950X, 32 threads | 1.94x | 3.60x | 0.99x | 4.82x | 1.73x | 0.31x |
| C: 7940HX, 32 threads | 3.10x | 3.87x | 0.78x | 5.48x | 3.16x | 0.43x |
| D: 7940HS, 16 threads | 2.34x | 5.65x | 0.74x | 8.36x | 2.29x | 0.36x |
| E: 7940HS, 16 threads | 2.41x | 6.88x | 0.88x | 9.35x | 2.25x | 0.38x |

### 29.2 Several sockets per link: WSL scaled

The rows of 29.1 keep WebSocketLite on one socket against WCF on as many connections as it has calls in flight. Between servers a WebSocketLite link can run on several sockets (section 4.3), so the suite also runs WSL scaled: WebSocketLite on one connection whose link has 4 call sockets and 8 stream links (`--scaled-links` changes the counts), with a channel per call, callback or stream in flight, against the same WCF rows. It is a configuration for server-to-server traffic, not the default, so it is shown here on its own and not counted in 29.1. All five machines: the median against WCF and against WebSocketLite on one socket, with the range over the machines:

| Pattern | Size | In flight | vs WCF | vs WCF, TLS | vs one socket | vs one socket, TLS |
|---|---|--:|--:|--:|--:|--:|
| Calls | 64 B | 16 | 1.70x (1.03-2.20) | 2.26x (1.36-2.46) | 0.75x (0.62-1.00) | 0.70x (0.70-1.02) |
| Calls | 64 B | 128 | 5.74x (5.22-11.01) | 6.35x (5.40-14.44) | 1.14x (0.95-1.62) | 1.18x (1.00-1.58) |
| Calls | 1 KB | 16 | 1.58x (0.89-2.19) | 1.95x (1.27-2.36) | 0.78x (0.72-1.26) | 0.85x (0.75-1.28) |
| Calls | 1 KB | 128 | 4.45x (4.08-8.36) | 4.40x (4.29-9.19) | 1.02x (0.95-1.35) | 1.22x (1.08-1.42) |
| Calls | 16 KB | 16 | 1.70x (1.51-1.87) | 1.83x (1.64-2.21) | 1.61x (1.49-2.43) | 1.93x (1.51-2.77) |
| Calls | 16 KB | 128 | 1.68x (1.31-2.72) | 2.10x (1.31-2.36) | 1.90x (1.59-3.24) | 2.11x (1.71-2.99) |
| Callbacks | 64 B | 16 | 1.96x (1.14-2.32) | 2.36x (1.48-2.64) | 0.76x (0.66-0.96) | 0.74x (0.68-0.91) |
| Callbacks | 64 B | 128 | 6.13x (5.60-11.53) | 7.08x (5.80-14.47) | 1.10x (0.96-1.43) | 1.07x (0.88-1.56) |
| Callbacks | 1 KB | 16 | 1.89x (1.13-2.24) | 2.27x (1.48-2.63) | 0.71x (0.68-0.98) | 0.75x (0.73-1.04) |
| Callbacks | 1 KB | 128 | 5.66x (4.87-9.97) | 5.92x (5.44-11.19) | 1.30x (0.97-1.55) | 1.20x (1.01-1.31) |
| Callbacks | 16 KB | 16 | 2.61x (2.46-2.87) | 3.20x (3.06-3.47) | 1.48x (1.18-2.15) | 1.66x (1.40-1.96) |
| Callbacks | 16 KB | 128 | 3.46x (2.19-3.76) | 3.64x (3.00-5.50) | 2.31x (2.02-3.31) | 2.74x (2.54-3.10) |
| Streams | 64 B | 16 | n/a | n/a | 2.95x (2.83-6.27) | 3.07x (2.78-5.46) |
| Streams | 64 B | 128 | n/a | n/a | 6.33x (5.78-8.11) | 6.44x (5.35-8.67) |
| Streams | 1 KB | 16 | 0.63x (0.54-1.03) | 1.24x (0.73-1.46) | 5.27x (3.26-9.83) | 3.70x (3.20-5.94) |
| Streams | 1 KB | 128 | 0.61x (0.45-0.87) | 1.19x (0.61-1.42) | 4.74x (2.69-6.84) | 3.63x (2.69-4.73) |
| Streams | 16 KB | 16 | 0.63x (0.54-0.96) | 1.29x (0.74-1.43) | 2.50x (1.87-5.79) | 2.97x (2.30-3.96) |
| Streams | 16 KB | 128 | 0.59x (0.46-0.80) | 1.16x (0.67-1.38) | 2.45x (1.54-5.50) | 2.89x (2.08-3.98) |

The 16 KB calls WCF leads on one socket now lead on every machine, 1.31-2.72x WCF, and 16 KB callbacks run at 2.19-5.50x, with or without TLS: 1.5-2.7x what one socket carries (medians). Small messages with 128 in flight gain 1.0-1.3x over one socket and lead WCF 4.4-7.1x (median). With 16 small messages in flight one socket is not the limit, and spreading them costs 15-30% (0.70-0.85x). Streams of 1 KB and 16 KB items move 2.5-5.3x what they move on one stream link: more than WCF's bytes with TLS (1.16-1.29x, median; B 0.61-0.74x) and about 0.6 of them plain, where a WCF stream is a raw byte stream on a connection of its own and WebSocketLite frames, credits and paces typed items. 64-byte streams do not compare with WCF, whose rows count bytes (29.1).

---

## 30. Queues and streams compared with RabbitMQ

**Summary.** Each result is WebSocketLite's divided by RabbitMQ's, the middle of five machines unless it says otherwise; above 1x WebSocketLite is ahead.

Two comparisons, both with the brokers in Docker on all five machines (2026-12-18, version 22.0.0): durable queues against RabbitMQ queues and durable streams against RabbitMQ streams.

**Queues.** WebSocketLite leads in every row except **Large messages**. Durable on both sides: a message is on disk before it is confirmed.

| Scenario | Result | | Details |
|---|--:|---|---|
| **Publishing** | **1.5x** | RabbitMQ's confirmed messages / second | 64 B, 256 in flight. 1 KB messages 1.45x. From 0.41x on B, where RabbitMQ publishes fastest, to 3.6x on A. |
| **Consuming** | **19x** | RabbitMQ's messages / second | A stored backlog of 64 B messages, 4 consumers (18-24x). With one consumer 13x; 1 KB messages 15-18x. |
| **Both at once** | **9.9x** | RabbitMQ's messages / second | Publishing and consuming 64 B messages together, one consumer (6.3-12x). 1 KB messages 7.5x. |
| **Large messages** | **0.87x** | **RabbitMQ leads** | Publishing 64 KB messages (0.45-2.4x). Consuming them 1.07x; both at once 1.35-1.54x. |
| **One message at a time** | **1.7x** | faster than RabbitMQ | From publish to delivery, 64 B: 250 µs against 424 µs (median). The same with 1 KB messages. |

**Streams.** A RabbitMQ stream confirms a message once it is written, without an fsync, which is the `Write` durability of a WebSocketLite stream, so the rows compare `Write`. WebSocketLite leads with small messages and in every replay; RabbitMQ appends **large messages** faster, and no `Flush` row is here because RabbitMQ streams have no such guarantee (with an fsync per group commit WebSocketLite appends 79K 64-byte messages a second, 0.26x RabbitMQ without one).

| Scenario | Result | | Details |
|---|--:|---|---|
| **Appending** | **1.8x** | RabbitMQ's confirmed messages / second | 64 B, 256 in flight (1.6-1.9x). 1 KB messages 1.6x. |
| **Replay** | **22x** | RabbitMQ's messages / second | One reader reading a stored backlog of 64 B messages (18-26x). 1 KB messages 2.9x; 64 KB the same as RabbitMQ. |
| **Appending and reading live** | **1.5x** | RabbitMQ's deliveries / second | 64 B, one reader; 1 KB 1.8x. With 4 readers 1.3x. |
| **Large messages** | **0.40x** | **RabbitMQ leads** | Appending 64 KB messages: 12,700 against 29,400 a second. Reading them live with 4 readers 1.9x. |
| **One message at a time** | **1.7x** | faster than RabbitMQ | From append to delivery, 64 B: 250 µs against 417 µs (median). |
| **Service calls through a stream** | **0.56x** | RabbitMQ's confirmed messages / second | Calls of a generated proxy stored by the stream, 64 B, against plain appends to a RabbitMQ stream. Replay 10x; one call at a time 1.6x faster. |

WebSocketLite queues do the job of a RabbitMQ work queue for .NET services that already talk over WebSocketLite: named durable queues, publisher confirms, prefetch, acknowledgements and dead letters. There is no separate broker to run. The queue lives in a server you already have, on the links you already have.

| | WebSocketLite queues | RabbitMQ |
|---|---|---|
| Where the queue runs | Inside a WebSocketLite server (any mesh agent can host queues) | A separate broker process (Erlang), clustered for availability |
| Protocol and security | The WebSocketLite link: TLS or WSL encryption, the link's compression, auth tokens checked once per channel | AMQP 0-9-1 (also MQTT, STOMP with plugins), TLS, users and virtual hosts |
| Who can connect | .NET peers, Blazor WebAssembly in the browser (straight over the WebSocket), any node through a gateway or mesh route (`GetQueueAsync<T>(name, "@agent")`) | Clients in many languages; browsers through the Web STOMP or Web MQTT plugin |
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

### 30.1 Measured

`--suite queue` (part of `--suite all`) measures durable queues (section 6) in the benchmark server process against a RabbitMQ broker on the same machine: WebSocketLite with `Flush`, `Write` and `None` next to RabbitMQ persistent (a durable classic queue with persistent messages, confirmed once written to disk, like `Flush`) and transient (the same kind of queue with non-persistent messages, kept in memory; RabbitMQ 4 refuses non-durable shared queues). Per message size (64 B, 1 KB, 64 KB): confirmed publishes with 256 in flight and nobody consuming, draining a stored backlog with 1 and 4 consumers, publishing and consuming at once with 1 and 4 consumers, and one message in flight for the publish-to-delivery latency. Every producer and consumer has its own connection; consumers acknowledge each message with prefetch 128; RabbitMQ is driven by RabbitMQ.Client 7 with tracked publisher confirms. With Docker the whole suite runs in Linux containers: `rabbitmq:4` in one, the WebSocketLite benchmark server in a second, the benchmark client in a third, on one Docker network, so the client reaches both brokers the same way and both run on the same kernel and disk; nothing is installed on the machine and the containers are removed afterwards. Without Docker it runs on the machine against `WSL_RABBITMQ` or a broker on localhost:5672, or with the WebSocketLite rows only, and the report says why. The RabbitMQ broker's own CPU is not measured. A feature comparison is in section 30.

All five machines ran the suite in Docker on 2026-12-18 with version 22.0.0, so every row below, WebSocketLite's too, ran in Linux containers. The median of the five machines, messages per second:

| Cell | WSL `Flush` | RabbitMQ persistent | WSL `Write` | WSL `None` | RabbitMQ transient |
|---|--:|--:|--:|--:|--:|
| Publish 64 B, 256 in flight | 91,862 | 40,795 | 628,720 | 673,456 | 34,671 |
| Publish 1 KB, 256 in flight | 63,478 | 41,492 | 369,980 | 407,858 | 38,696 |
| Publish 64 KB, 256 in flight | 5,721 | 7,009 | 13,028 | 13,448 | 5,635 |
| Drain 64 B, 1 consumer | 381,164 | 29,380 | 426,640 | 445,059 | 29,453 |
| Drain 64 B, 4 consumers | 1,781,682 | 88,378 | 1,415,718 | 1,598,570 | 85,679 |
| Drain 1 KB, 4 consumers | 1,185,670 | 67,147 | 740,055 | 1,346,483 | 62,079 |
| Drain 64 KB, 4 consumers | 26,218 | 24,172 | 25,899 | 30,015 | 24,731 |
| Publish and consume 64 B, 1 consumer | 299,484 | 30,473 | 414,764 | 432,357 | 27,683 |
| Publish and consume 1 KB, 4 consumers | 199,351 | 36,814 | 232,054 | 281,290 | 29,343 |
| Publish and consume 64 KB, 4 consumers | 8,055 | 4,929 | 8,991 | 12,411 | 2,621 |
| One 64 B message in flight (p50) | 1,992 (250) | 1,265 (424) | 4,161 (243) | 4,570 (217) | 3,796 (259) |

With fsync on both sides WebSocketLite drains 13-19x RabbitMQ's messages of 64 B and 1 KB (the median of each machine's ratio; 7.4-24x over the machines) and, publishing and consuming at once, moves 5.7-9.9x as many (3.6-12x). Confirmed publishes of 64 B messages run at 1.5x RabbitMQ's, with the widest spread of the suite: 3.6x on A, 2.8x on E, 1.5x on D, 1.05x on C and 0.41x on B, where RabbitMQ publishes 94,000 a second, the most of the five, and WebSocketLite's `Flush` 38,000, the least. At 64 KB the disk and the copies decide: publishing runs at 0.87x RabbitMQ (0.45-2.4x), draining at 1.07-1.14x and both at once at 1.35-1.54x. A message in flight end to end takes 250 µs with an fsync against RabbitMQ's 424 µs. No cell failed or stalled in this run.

On Windows, without Docker, the WebSocketLite rows of A, B and C in the run of 2026-12-17 (version 21.2.1, the journal on the machine's NTFS disk), 64-byte messages, messages per second:

| Machine | `Flush` publish | `Flush` publish and consume, 1 consumer | `Flush` one in flight, p50 | `Write` publish | `Write` drain, 4 consumers | `None` publish |
|---|--:|--:|--:|--:|--:|--:|
| A | 59,935 | 10,335 | 671 µs | 1,884,687 | 1,832,705 | 2,173,601 |
| B | 18,396 | 3,746 | 1,032 µs | 1,785,165 | 6,164,810 | 2,014,090 |
| C | 18,404 | 2,511 | 1,945 µs | 1,433,733 | 4,288,486 | 1,656,102 |

`Write` and `None` run at 1.4-2.2 million publishes and 1.8-6.2 million deliveries per second on Windows, several times what the same queues reach inside Docker's VM. `Flush` on Windows is bound by FlushFileBuffers, which costs 0.7-2 ms per call on these disks against about 0.25 ms in the Linux VM, and with publishers and consumers at once it falls much further than the fsync alone explains (the second open item).

Draining is where the gap is largest: a WebSocketLite consumer gets batches of up to 256 messages pushed down its link, and a Flush queue confirms a publish whose messages were all acknowledged before its flush without waiting for the disk, as RabbitMQ does. One message in flight costs one fsync either way.

### 30.2 Queues on one link with several sockets

The rows above give every producer and consumer a connection of its own, as RabbitMQ's clients have. Between two servers the producers and consumers of a service more likely share one link, and that link can run on several sockets (section 4.3). The queue suite's last rows (all five machines) do that: every producer and consumer of a cell on one client whose link has 2 or 4 call sockets and 4 stream links, each on its own queue channel. Queues do not use the stream links; their channels spread over the call sockets. These rows compare WebSocketLite with WebSocketLite, so they stay out of the RabbitMQ comparison. The regular row and the 4-4 row in messages per second, the median of the five machines, then each machine's one-link rows against its regular ones, the median with the range:

${1}| Publish 64 B, 256 in flight | `Flush` | 91,862 | 97,664 | 1.04x (1.01-1.82) | 1.06x (1.05-1.08) |
| Publish 1 KB, 256 in flight | `Flush` | 63,478 | 64,443 | 1.02x (0.14-1.08) | 1.03x (0.62-1.08) |
| Drain 64 B, 4 consumers | `Flush` | 1,781,682 | 1,449,597 | 1.02x (0.78-1.13) | 1.05x (0.77-1.52) |
| Publish and consume 64 B, 1 consumer | `Flush` | 299,484 | 302,219 | 1.00x (0.90-1.36) | 1.01x (0.98-1.42) |
| Publish and consume 1 KB, 1 consumer | `Flush` | 195,095 | 212,919 | 1.02x (0.98-1.24) | 1.14x (1.04-1.30) |
| Publish and consume 1 KB, 4 consumers | `Flush` | 199,351 | 211,081 | 0.99x (0.89-1.04) | 1.05x (0.36-1.10) |
| Publish 1 KB, 256 in flight | `None` | 407,858 | 419,247 | 1.10x (1.04-1.14) | 1.11x (0.98-1.15) |
| Drain 1 KB, 1 consumer | `None` | 357,725 | 349,737 | 1.05x (1.03-1.14) | 0.99x (0.97-1.11) |
| Drain 1 KB, 4 consumers | `None` | 1,346,483 | 583,584 | 0.41x (0.28-0.67) | 0.43x (0.40-0.54) |
| Drain 64 KB, 4 consumers | `None` | 30,015 | 15,401 | 0.39x (0.30-0.70) | 0.57x (0.49-0.80) |
| Publish and consume 1 KB, 1 consumer | `None` | 346,835 | 362,294 | 0.71x (0.61-2.15) | 1.00x (0.86-2.15) |
| Publish and consume 1 KB, 4 consumers | `None` | 281,290 | 353,025 | 0.96x (0.88-2.30) | 1.24x (1.09-2.30) |
| One 64 B message in flight | `None` | 4,570 | 3,877 | 0.93x (0.89-0.94) | 0.85x (0.81-0.93) |

In Linux containers one link changes little for most cells: publishing, draining with one consumer, and publishing and consuming at once run within about 10% of a connection each for both `Flush` and `None`. Four consumers draining a backlog of 1 KB or 64 KB messages get less (0.39-0.57x for `None`), most with 2 call sockets: on separate connections each consumer has a socket and three loops of its own, on one link they share 2 or 4. A message in flight takes 7-15% longer. On Windows, in the run of 2026-12-17, `Flush` with a publisher and one consumer at once ran 1.9-3.4x faster on one link than on a connection each (the second open item); in containers, where the fsync is cheaper, that cell runs the same either way.

### 30.3 Durable streams compared with RabbitMQ streams

`--suite durable` (the last part of `--suite all`) measures durable streams (section 6.1) against RabbitMQ streams (the `rabbitmq_stream` plugin of `rabbitmq:4`, driven by RabbitMQ.Stream.Client 1.14 with its raw producer and consumer). Both are append-only logs that keep their records after they are read, and any number of readers read them from any position. The guarantees differ in one point: a RabbitMQ stream confirms a message once it is written to the stream's file, without an fsync per message, which is what a WebSocketLite stream does with `Write`. `Flush` (fsync before the confirm, in group commits) has no RabbitMQ counterpart, and `None` keeps the records in memory only.

Rows: a stream of byte arrays over a link (`GetStreamAsync<byte[]>`) at each durability; a RabbitMQ stream; service calls through a stream (calls of a generated proxy, stored by the host and handled by the other parties; the sender also keeps what it sent); and a stream opened in the benchmark's own process, without a link. Cells per message size: confirmed appends with 256 in flight and nobody reading, replay of a stored backlog of about 64 MB by one reader, appending and reading live with 1 and 4 readers (each reader gets every message), and one message in flight for the append-to-delivery latency. Every appender and reader has a connection of its own. In the live cells appends are held while readers are more than 32 MB behind, so the cells measure a flow the readers sustain. All five machines ran it in Docker on 2026-12-18 with version 22.0.0: RabbitMQ, the benchmark server and the client in three Linux containers on one Docker network. The median of the five machines.

Appends and replay, messages per second:

| Row | Append 64 B | Append 1 KB | Append 64 KB | Replay 64 B | Replay 1 KB | Replay 64 KB |
|---|--:|--:|--:|--:|--:|--:|
| Stream over a link, `Flush` | 79,087 | 71,531 | 2,990 | 6,704,920 | 943,021 | 9,019 |
| Stream over a link, `Write` | 641,087 | 377,932 | 12,678 | 9,383,204 | 940,546 | 9,717 |
| Stream over a link, `None` | 677,328 | 419,574 | 12,779 | 9,606,960 | 907,950 | 10,369 |
| **RabbitMQ stream** | 359,444 | 194,560 | 29,429 | 450,479 | 321,622 | 10,328 |
| Service calls through a stream, `Flush` | 66,026 | 35,842 | 6,152 | 3,008,238 | 574,810 | 8,236 |
| Service calls through a stream, `Write` | 205,422 | 118,698 | 8,939 | 4,769,145 | 606,513 | 8,321 |
| Service calls through a stream, `None` | 480,150 | 300,667 | 10,358 | 6,522,221 | 834,611 | 9,921 |
| Stream in process, `Flush` | 15,278 | 12,114 | 2,992 | 8,410,375 | 2,773,658 | 48,801 |
| Stream in process, `Write` | 559,816 | 257,744 | 15,942 | 23,820,186 | 3,141,436 | 51,649 |
| Stream in process, `None` | 6,755,162 | 2,681,527 | 54,234 | 30,269,092 | 5,894,904 | 92,510 |

Appending and reading live, deliveries per second:

| Row | 1 reader, 64 B | 1 reader, 1 KB | 1 reader, 64 KB | 4 readers, 64 B | 4 readers, 1 KB | 4 readers, 64 KB |
|---|--:|--:|--:|--:|--:|--:|
| Stream over a link, `Flush` | 97,998 | 61,955 | 2,802 | 372,862 | 221,691 | 8,465 |
| Stream over a link, `Write` | 537,727 | 317,338 | 5,862 | 1,653,620 | 848,160 | 21,832 |
| Stream over a link, `None` | 630,741 | 370,880 | 6,500 | 1,835,096 | 1,051,308 | 25,235 |
| **RabbitMQ stream** | 352,534 | 159,712 | 6,618 | 1,327,567 | 630,285 | 9,733 |
| Service calls through a stream, `Flush` | 63,772 | 35,001 | 4,740 | 253,776 | 140,938 | 17,522 |
| Service calls through a stream, `Write` | 201,398 | 117,584 | 5,418 | 721,563 | 391,904 | 19,631 |
| Service calls through a stream, `None` | 497,142 | 276,650 | 7,861 | 1,727,006 | 957,756 | 26,342 |
| Stream in process, `Flush` | 15,215 | 13,596 | 2,726 | 60,396 | 54,583 | 11,518 |
| Stream in process, `Write` | 454,439 | 206,745 | 11,793 | 1,779,589 | 807,284 | 37,449 |
| Stream in process, `None` | 5,483,827 | 2,162,780 | 35,855 | 13,020,279 | 4,758,511 | 107,367 |

One message in flight, from the append call to the delivery, p50 / p99 in µs:

| Row | 64 B | 1 KB | 64 KB |
|---|--:|--:|--:|
| Stream over a link, `Flush` | 1,235 / 2,455 | 1,226 / 1,890 | 1,516 / 4,629 |
| Stream over a link, `Write` | 250 / 316 | 252 / 319 | 362 / 535 |
| Stream over a link, `None` | 241 / 310 | 242 / 308 | 333 / 474 |
| **RabbitMQ stream** | 417 / 579 | 421 / 581 | 645 / 1,587 |
| Service calls through a stream, `Flush` | 1,909 / 2,943 | 1,903 / 3,104 | 2,316 / 7,531 |
| Service calls through a stream, `Write` | 269 / 341 | 270 / 344 | 451 / 756 |
| Service calls through a stream, `None` | 247 / 315 | 250 / 315 | 372 / 515 |

WebSocketLite over the RabbitMQ stream: the median of each machine's ratio with the range over the machines (above 1x WebSocketLite is ahead; the last column is latency, RabbitMQ's p50 over WebSocketLite's):

| Row | Append 64 B | Append 64 KB | Replay 64 B | Replay 1 KB | Live 64 B, 1 reader | Live 1 KB, 4 readers | One in flight, 64 B |
|---|--:|--:|--:|--:|--:|--:|--:|
| Stream over a link, `Write` | 1.80x (1.56-1.92) | 0.40x (0.01-0.71) | 22x (18.00-26.27) | 2.9x (2.49-3.45) | 1.53x (0.96-1.71) | 1.34x (0.15-1.48) | 1.67x (1.58-2.67) |
| Stream over a link, `None` | 1.90x (1.82-2.05) | 0.47x (0.40-0.80) | 21x (18.40-24.32) | 2.8x (2.44-3.13) | 1.79x (1.74-1.90) | 1.76x (1.58-1.80) | 1.73x (1.62-3.07) |
| Stream over a link, `Flush` | 0.26x (0.06-0.36) | 0.13x (0.06-0.20) | 16x (10.94-18.83) | 2.9x (2.41-3.17) | 0.30x (0.09-0.36) | 0.37x (0.17-0.51) | 0.39x (0.11-0.40) |
| Service calls through a stream, `Write` | 0.56x (0.44-0.66) | 0.32x (0.12-0.45) | 10x (8.20-11.79) | 1.80x (1.53-2.23) | 0.55x (0.42-0.62) | 0.63x (0.53-0.68) | 1.58x (1.50-2.60) |
| Service calls through a stream, `None` | 0.93x (0.84-1.57) | 0.37x (0.30-0.53) | 14x (11.32-16.67) | 2.6x (2.19-3.03) | 0.95x (0.86-1.54) | 1.21x (1.15-1.68) | 1.69x (1.57-2.85) |

**Where WebSocketLite leads.** At RabbitMQ's own guarantee (`Write`) a stream over a link confirms 1.8x RabbitMQ's appends of 64 B messages and 1.6x of 1 KB ones, replays a backlog of 64 B messages at 22x (9.4 million a second against 450,000) and of 1 KB messages at 2.9x, delivers 1.5-1.8x live to one reader and 1.3x to four, and takes 250 µs for a message in flight against 417 µs. Replay is where the gap is largest: the host sends the stored bytes in blocks of 60 KB as they are on disk, and the reader takes the records out of each block.

**Where RabbitMQ leads.** Appending 64 KB messages: 12,700 a second against RabbitMQ's 29,400 (0.40x; 0.47x even with `None`, so the disk is not what holds it back), and a single reader of 64 KB messages gets the same from both. `Flush` pays for its fsync: 79,000 appends of 64 B messages a second with 256 in flight and 1.2 ms for one message in flight, a guarantee RabbitMQ streams do not offer. Service calls through a stream store more per message than a plain append (the call's type, its sender and number, and the sender's own copy), and with `Write` they confirm 0.56x the appends of a RabbitMQ stream; replay stays at 10x and a single call takes 269 µs against 417 µs.

**Odd cells.** E, the laptop, stalled with 64 KB records at `Write`: 318 appends a second over a link, three cells with no delivery at all, and one service-call cell that failed with `RpcNotDeliveredException`; its `None` and `Flush` rows and every other machine ran normally, and the medians above leave those cells out where nothing was delivered (the sixth open item). The in-process rows have no latency column: an in-process append returns before the reader has the record, so with one message in flight the reader falls behind and the number measures its backlog, not a round trip. In-process `Flush` appends (15,000 a second) run below the same stream over a link (79,000), most likely because 16 threads of one process share each group commit where 256 remote appends in flight do.

## 31. Other benchmarks

WebSocketLite on its own: transports and forwarding, large payloads, serializers, several sockets per link, handler schedulers, and durable streams.

### 31.1 Transports and forwarding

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

### 31.2 Large payloads

Test suite part 4 (machine E), one 100 MB incompressible call, median of 6. This cell swings up to 2x from run to run (the GC and the socket buffers dominate), so read it as orders of magnitude: plain WebSocket 231 ms serialized and 383 ms as a Blob in this run (the best of 6: 209 / 162 ms); XChaCha20 link 604 ms serialized against 266 ms as a Blob (each piece encrypted on its own, in parallel with the socket); Unix socket 103 ms serialized against 22 ms as a Blob; other process: WebSocket with AES-GCM 387 / 267 ms, XChaCha20 627 / 253 ms, Unix socket 56 / 28 ms. Browser numbers are in [13.4](#114-measured-100-mb-localhost).

### 31.3 Serializers

Messages are serialized through per-link codec tables indexed by type id (`RpcSerializer`, `RpcCodecTable`), so finding a message's codec costs an array index, not a dictionary lookup. MessagePack, the other serializer package, matches MemoryPack end to end on small messages (0.95-1.08x for ints, byte arrays, strings and single DTOs) and falls to 0.74-0.84x on lists of 137-547 DTOs, where MemoryPack's raw speed (up to 1.8x) shows; MessagePack's messages are about 20% smaller (the serializer study in the test suite's report, `SerializerPerformanceTests`).

### 31.4 Several sockets per link

`--suite links` (part of `--suite all`) runs calls and streams over one link with 1, 2, 4, 8 and 16 sockets: `CallLinks` for calls, `StreamLinks` for streams (section 4.3), each plain, with WebSocketLite encryption and with TLS, 64 calls or streams in flight, each on its own channel, client and server in two processes. Five machines: calls or items per second on one socket, then the gain over one socket, both the median of the five machines with the range:

| Pattern | Size | 1 socket | 2 | 4 | 8 | 16 |
|---|---|--:|--:|--:|--:|--:|
| Calls, plain | 64 B | 579,720 | 1.37x (1.28-1.53) | 1.29x (0.93-1.58) | 1.34x (0.77-1.40) | 1.12x (0.63-1.21) |
| Calls, plain | 1 KB | 537,868 | 1.14x (1.10-1.22) | 1.35x (0.92-1.50) | 1.31x (0.72-1.61) | 1.10x (0.63-1.47) |
| Calls, plain | 16 KB | 66,417 | 1.72x (1.60-1.75) | 2.06x (1.80-3.19) | 2.52x (2.09-3.80) | 2.62x (2.30-3.75) |
| Calls, plain | 64 KB | 6,346 | 3.78x (2.78-8.26) | 6.46x (4.44-8.79) | 7.25x (4.74-8.90) | 5.94x (4.99-8.25) |
| Calls, plain | 256 KB | 1,969 | 2.09x (1.95-3.18) | 3.03x (2.32-4.38) | 2.88x (2.18-3.49) | 2.69x (1.96-3.32) |
| Calls, WSL encryption | 64 B | 422,069 | 1.39x (1.32-1.44) | 1.98x (1.26-2.03) | 1.77x (0.98-2.08) | 1.40x (0.80-1.95) |
| Calls, WSL encryption | 1 KB | 426,510 | 1.10x (1.08-1.19) | 1.43x (0.94-1.69) | 1.45x (0.93-1.94) | 1.20x (0.81-1.82) |
| Calls, WSL encryption | 16 KB | 51,504 | 1.76x (1.73-1.96) | 2.44x (2.03-3.22) | 3.14x (2.46-3.59) | 2.87x (2.40-3.49) |
| Calls, WSL encryption | 64 KB | 5,304 | 2.85x (2.37-4.72) | 6.67x (5.70-9.20) | 6.63x (5.81-8.58) | 6.54x (4.54-9.76) |
| Calls, WSL encryption | 256 KB | 1,813 | 2.27x (1.92-2.46) | 3.20x (2.15-3.39) | 2.86x (1.98-3.07) | 2.63x (1.77-3.09) |
| Calls, TLS | 64 B | 569,478 | 1.22x (1.15-1.28) | 1.39x (0.92-1.42) | 1.23x (0.68-1.42) | 1.01x (0.58-1.30) |
| Calls, TLS | 1 KB | 397,371 | 1.15x (1.15-1.24) | 1.39x (1.07-1.57) | 1.41x (0.87-1.66) | 1.22x (0.78-1.58) |
| Calls, TLS | 16 KB | 32,861 | 1.76x (1.69-1.84) | 2.65x (2.20-2.96) | 3.08x (2.39-3.93) | 3.31x (3.11-3.69) |
| Calls, TLS | 64 KB | 6,767 | 1.84x (1.70-2.05) | 3.69x (3.32-4.75) | 4.24x (3.71-4.99) | 4.12x (3.36-4.43) |
| Calls, TLS | 256 KB | 2,346 | 1.53x (1.39-1.99) | 2.08x (1.91-2.78) | 1.97x (1.87-2.62) | 1.84x (1.73-2.18) |
| Streams, plain | 64 B | 9,247,303 | 1.72x (1.65-1.88) | 3.73x (2.24-4.26) | 5.37x (3.42-6.01) | 4.33x (3.68-7.71) |
| Streams, plain | 1 KB | 1,521,497 | 1.92x (1.80-2.71) | 3.15x (2.46-5.04) | 4.05x (2.31-4.95) | 3.06x (2.51-4.84) |
| Streams, plain | 16 KB | 92,769 | 1.87x (1.54-2.04) | 3.21x (1.83-3.47) | 3.28x (1.64-5.32) | 3.51x (1.73-4.48) |
| Streams, plain | 64 KB | 22,682 | 1.94x (1.70-2.01) | 2.95x (2.25-3.38) | 2.46x (2.25-3.68) | 2.30x (1.97-3.08) |
| Streams, plain | 256 KB | 5,587 | 1.84x (1.45-1.90) | 2.47x (1.70-2.68) | 1.90x (1.71-2.59) | 1.71x (1.54-2.33) |
| Streams, WSL encryption | 64 B | 8,565,806 | 1.78x (1.71-1.79) | 3.76x (2.69-4.05) | 5.24x (3.89-6.22) | 4.16x (3.54-8.17) |
| Streams, WSL encryption | 1 KB | 1,293,707 | 2.06x (1.33-2.63) | 3.59x (2.27-7.44) | 4.55x (2.43-9.99) | 3.53x (2.74-10.05) |
| Streams, WSL encryption | 16 KB | 75,441 | 2.07x (1.99-2.28) | 3.48x (3.33-3.71) | 3.92x (3.08-5.23) | 4.23x (3.04-4.52) |
| Streams, WSL encryption | 64 KB | 19,721 | 1.94x (1.63-2.03) | 3.07x (2.27-3.59) | 2.79x (2.24-4.72) | 2.54x (2.29-3.87) |
| Streams, WSL encryption | 256 KB | 4,738 | 1.81x (1.51-1.93) | 2.68x (1.93-2.95) | 2.30x (1.86-3.31) | 1.89x (1.80-2.54) |
| Streams, TLS | 64 B | 7,701,139 | 1.77x (1.55-1.86) | 3.89x (2.56-4.08) | 4.72x (3.96-6.25) | 4.36x (3.97-8.47) |
| Streams, TLS | 1 KB | 1,153,162 | 1.87x (1.78-2.26) | 3.55x (3.31-4.00) | 4.14x (3.94-5.14) | 4.05x (3.34-4.88) |
| Streams, TLS | 16 KB | 84,650 | 1.86x (1.73-1.87) | 3.05x (2.79-3.32) | 3.53x (2.89-3.94) | 3.43x (3.02-3.84) |
| Streams, TLS | 64 KB | 22,083 | 1.82x (1.63-1.84) | 2.67x (2.49-3.12) | 2.58x (2.20-3.58) | 2.30x (2.17-3.07) |
| Streams, TLS | 256 KB | 3,644 | 1.92x (1.68-2.16) | 3.34x (2.35-3.67) | 3.29x (2.29-3.96) | 2.97x (2.13-3.31) |

Large calls gain the most: 64 KB calls run 6.5-7.3x faster on 4 or 8 sockets (3.7-4.2x with TLS, median), where one socket's loops queue them behind each other. Small calls gain 1.1-2.0x on 2 or 4 sockets. On 16 sockets they run slower than on 4, and on A slower than on one (0.58-0.81x): its two dies make the extra loops pay for crossing between them. Streams gain 2.5-5.4x from 4 or 8 stream links at every size up to 64 KB. B's streams of 64-byte items keep gaining up to 16 stream links (7.7-8.5x).

### 31.5 Handler schedulers

The measurements behind [4.4 Schedulers](#44-schedulers-heavy-services-on-threads-of-their-own-advanced).

Measured on one laptop (16 logical CPUs, one die; `SchedulerTests.LightCallLatency_UnderHeavyHandlers_WithAndWithoutScheduler`, median of three runs): light two-way calls (`Sum`, on the thread pool) for 3 s while 32 callers keep a heavy service busy with 5 ms CPU-bound calls, the heavy service run six ways. Every way but the unlimited pool gives the heavy work at most 4 CPUs, so the limited pool is the like-for-like comparison for a scheduler of 4 threads.

| Heavy service | Light p50, own link | Light p50 / p99, heavy calls' link | Heavy calls/s | Process CPU |
|---|---|---|---|---|
| Synchronous, on the dispatch loop (the default) | 0.067 ms | 156 ms / 160 ms | 200 | 7-24% |
| Asynchronous, thread pool, no limit | 0.087 ms | 0.37 ms / 8.6 ms | 3,675 | 91% |
| Asynchronous, thread pool, 4 at once (`SemaphoreSlim`) | 0.048 ms | 0.049 ms / 0.104 ms | 800 | 41% |
| Scheduler, 4 threads, unpinned | 0.047 ms | 0.048 ms / 0.117 ms | 783 | 41% |
| Scheduler, 4 threads, pinned to die 0 (all CPUs here) | 0.047 ms | 0.045 ms / 0.106 ms | 797 | 41% |
| Scheduler, 4 threads, pinned to CPUs 0-3 | 0.051 ms | 0.054 ms / 0.112 ms | 772 | 41% |

What this shows, and what it does not:

- A synchronous heavy handler holds its link's dispatch loop, so light calls on that link wait behind it (156 ms) and the heavy work runs one call at a time. Making the handler asynchronous, or putting it on a scheduler, fixes both.
- Without a limit, the heavy work takes every CPU and light calls get slow at the tail (p99 7-9 ms).
- A scheduler of 4 threads and the thread pool limited to 4 at once with a `SemaphoreSlim` measured the same within noise. On this machine a scheduler is a configuration-only way to cap a service and give it threads of its own, not a faster one.
- Pinning showed no gain here: one die, and a heavy loop that touches no shared memory. Where it can help is a machine with several dies (CPUs on different L3 caches) and handlers that share data: keeping them on one die keeps that data in one cache. The five-machine suite below measures that case.

On five machines (the benchmark's `scheduler` suite, `run-scheduler.ps1`: two Ryzen 9 9950X and one 7940HX with two dies each, two 7940HS with one), a server process per setup runs a work service that reads a shared data set at random and writes a shared hot table. The data set is 32 MB (about one die's L3 cache) or 4 MB (fits in it). The load is light (1,000 reads per call, 8 callers), medium (10,000, 32) or heavy (100,000, 128), while a second link sends about 2,000 light calls a second. Neither process is pinned. Work calls per second against the thread pool limited to N calls at once (`SemaphoreSlim`), median of the five machines (split: of the three two-die machines):

| Data | Load | N | Unpinned | Die 0 | Split over two dies | `Cpus`: one hardware thread of each of N cores | `Cpus`: both hardware threads of N/2 cores | One CPU per thread |
|---|---|--:|--:|--:|--:|--:|--:|--:|
| 32 MB | Light | 8 | 0.94x | 0.97x | 0.90x | 0.94x | 0.92x | 0.90x |
| 32 MB | Medium | 4 | 1.00x | 0.99x | **1.10x** | **1.14x** | 0.89x | **1.11x** |
| 32 MB | Medium | 8 | 1.03x | 1.05x | **1.10x** | **1.16x** | 0.95x | **1.15x** |
| 32 MB | Heavy | 4 | 1.00x | 0.98x | **1.10x** | **1.15x** | 0.89x | **1.15x** |
| 32 MB | Heavy | 8 | 1.01x | 1.00x | 1.05x | **1.25x** | 0.96x | **1.26x** |
| 4 MB | Light | 8 | 0.97x | 0.95x | 0.83x | 0.96x | 0.93x | 0.90x |
| 4 MB | Medium | 4 | 1.01x | 1.00x | 0.77x | **1.11x** | 0.87x | 1.07x |
| 4 MB | Medium | 8 | 0.95x | 0.93x | 0.98x | 0.97x | 0.86x | 0.96x |
| 4 MB | Heavy | 4 | 0.95x | 0.92x | 0.78x | **1.10x** | 0.87x | 1.09x |
| 4 MB | Heavy | 8 | 1.00x | 1.01x | 0.82x | **1.11x** | 0.88x | **1.15x** |

- **A scheduler of N threads, unpinned, equals the thread pool limited to N calls at once** (0.94-1.03x, the same tail).
- **One hardware thread per core is the pinning that pays.** A `Cpus` list with one hardware thread of each of N cores ran medium and heavy work 10-25% faster at 4 and 8 threads (medians; only medium work on 8 threads with 4 MB gained nothing; heavy, 8 threads, 32 MB: 1.21-1.36x on every machine), with a 7-26% shorter p99 with 32 MB (two-die machines, heavy, 8 threads: 9.7 ms against 11.4 ms). Unpinned or held to a die, two scheduler threads can share one core's two hardware threads; the list gives each thread a core of its own.
- **Both hardware threads of fewer cores is the worst choice** (0.86-0.96x, down to 0.64x on one machine).
- **One CPU per thread gains nothing over the one-per-core list**: the OS places threads well inside the set.
- **A die alone gains nothing** (0.92-1.05x, within noise). **Splitting the threads over two dies** gained 5-10% with 32 MB of data, which can then use both dies' caches, and cost up to 23% with 4 MB, which fits one.
- **Light work loses 3-10% when pinned** to N CPUs: with little work per call, the hand-off and the CPUs the rest of the process needs matter more than the core.
- **Capping the heavy work is what protects the light calls.** With the heavy load on the unlimited pool, light calls on another link took 2.9 ms at p99; with the work capped at 8, by a scheduler or a `SemaphoreSlim`, 0.10-0.11 ms.
### 31.6 Durable streams

`DurableStreamPerformanceTests.StreamsAndQueues_ByDurability` measures durable streams, plain and with the messages of a party and its server, at each durability (`None`, `Write`, `Flush`), next to a durable queue at the same durability, with 64-byte and 1 KB records, one operation at a time and 64 under way:

| Row | What one operation is |
|---|---|
| Stream append, in process | `RpcDurableStream<T>.AppendAsync` from 1 and from 64 writers |
| Stream read back, in process | Reading the whole stream again from its start |
| Stream append, over a link | `AppendAsync` on a stream opened with `GetStreamAsync`, confirmed by the server |
| Message from the server | Stored on the server until the party has it |
| Message from a party | `SendAsync` until `Delivered`: stored at the party, sent, stored on the server, answered |
| Queue publish, consume, ack | `PublishAsync` until a consumer has the message and acked it |

Each row gives operations per second, bytes allocated and CPU per operation (client and server together, they share the process), and the time of one operation with nothing else under way (p50, p99). The `Flush` rows measure the disk as much as the library.

```
dotnet test WebSocketLite.Tests -c Release -f net10.0 --filter "FullyQualifiedName~DurableStreamPerformanceTests"
```

The run takes about three minutes and writes part 8 of `PerformanceResults/<time>-perf-run.md` and `<time>-perf-streams.csv`; `WSL_PERF_SECONDS` sets the seconds per row (default 3).

Allocation per operation, measured on one laptop (.NET 10, client and server in one process, 60,000 operations one at a time):

| Operation | Bytes allocated | Of that, the link's own cost per message |
|---|---|---|
| Message from a party (`SendAsync` until `Delivered`) | about 850 | about 780 (a request and its answer) |
| Message from the server, read live, one at a time | about 380 | about 380 (one message) |
| Ordinary two-way call, for comparison | about 2,500 | |

---

## 32. Recommendations

Recommended settings for the links of a typical system: browser (Blazor) and desktop (WPF) clients that reach a gateway, a hub that coordinates workers, and a data service behind them. Each recommendation comes from the measurements above; where a setting stays at its default, the table says why the default is right.

**Your own system.** The [Config Designer](DESIGNER.html) draws it: add nodes of these kinds, put any server on a mesh, connect them, adjust each connection and node (sockets, security, timeouts, schedulers, mesh networks and roles), and copy one `appsettings.json` for all of them, with placeholders for pre-shared keys, mesh certificates and network keys. New connections start with the values below.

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

Why:

- **Clients 1-1.** One socket carries about 1.5 GB/s of payload each way on a desktop (16 KB calls); no client comes near it, and WebAssembly runs on one thread, so more sockets add connections and no speed (section 4.3). The stream link (the second "1") keeps a busy stream from delaying calls.
- **Servers 4-4, Worker → Data 4-8.** Four call sockets give 16 KB calls 2.1-2.7x one socket, 64 KB calls 3.7-6.7x and small calls 1.3-2.0x; 16 make small calls slower. Four stream links give streams 2.5-3.9x; eight pay off for many concurrent streams of small items (4.1-5.4x), which is what a data service feeding several workers carries (section 31.4). On four call sockets 16 KB calls beat WCF's connection per call on every machine (section 29.2).
- **TLS where the network is not yours, WSL encryption inside it.** A link over TLS skips WSL encryption, so it is never paid twice. Between servers on a private network, `UseEncryption` with a `PreSharedKey` needs no certificates and costs about what TLS does from 1 KB up (1 KB calls at 128 in flight: 659,000/s with WSL encryption, 586,000/s with TLS, 884,000/s plain; section 27.2). Each socket of a 4-4 link encrypts on its own loops, so encryption spreads over cores too.
- **Compression off on fast links.** zstd at level Low cut 1 KB calls from 884,000 to 256,000/s on loopback; it pays only when the network, not the CPU, is the limit. Turn it on per service (`RequireCompression`) for large compressible data to clients on slow links. Browsers run zstd managed (WebSocketLite.Zstd) and XChaCha20 managed (WebSocketLite.XChaCha20, registered by WebSocketLite.Blazor).
- **Large payloads over HTTP for clients.** With a `BlobPort`, Blob payloads of 1 MB and more from TLS clients go over plain HTTP requests next to the link instead of through it, which in a browser is the fast path (section 11.2). Between servers they stay on the link, where interleaving keeps calls flowing beside them.
- **Schedulers only where handlers are heavy.** Give a CPU-heavy service of a worker or the data service a scheduler with one hardware thread per core (section 31.5: 10-25% more medium and heavy work than the limited pool, and light calls on other links stay at about 0.1 ms p99). Leave gateways and hubs without one: their handlers are light, and light work ran 3-10% slower when pinned.
- **Same machine, same process.** Two nodes on one machine meet over a Unix socket and two endpoints in one process over an in-memory link, without any setting (sections 13 and 14); the socket counts above do not apply to them.

**Timeouts and sizes.** Set on the acceptor of each link (they are link settings); the dialer's `ConnectTimeout` and `ReconnectInterval` come from the acceptor after the first handshake.

| Setting | Client links (Blazor, WPF) | Server links | Why |
|---|---|---|---|
| `ConnectTimeout` | 10 s | 5 s (default) | One attempt, TLS handshake included: give mobile and distant clients room; inside a data centre 5 s finds a dead peer sooner |
| `ReconnectInterval` | 5 s (default) | 2 s | Servers come back quickly after a restart; clients should not hammer a gateway that is down |
| `PingInterval` | 5 s (default) | 5 s (default) | Detects a dead link within about two intervals; shorter adds traffic without finding it much sooner |
| `RequestTimeout` | 30 s (default) | 30 s (default) | Streams are exempt; raise it only for single calls that carry very large payloads over slow links |
| `StreamResume` | 2 min (default) | 2 min (default) | A browser tab or a laptop that sleeps or loses Wi-Fi gets its streams back within it |
| `MaxMessageSize` | 16 MB (default); larger only for Blob uploads (e.g. 256 MB) | 16 MB (default) | Larger results belong in streams or Blob payloads, which do not hold a whole message in memory on the way |
| `InterleavingThreshold` | 64 KB (default) | 64 KB (default) | Larger messages go in 64 KB chunks between other traffic, so small calls keep a 0.2 ms median during a 1 MB transfer (section 27) |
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
