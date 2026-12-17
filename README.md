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

**Author:** Kirill Prokopenko (websocketlite@outlook.com) | **GitHub:** [WebSocketLite/WebSocketLite](https://github.com/WebSocketLite/WebSocketLite) | **Version:** 21.1.6 | **Target:** .NET 10 and .NET 11 | **License:** [Free for personal and educational use · 60-day commercial evaluation](#licensing)

This file is meant to be complete: it covers every feature, how to turn it on in code and in configuration, and how to use it. You should not need to read the source to set WebSocketLite up. For every public type and member, and what each is for, see the SDK reference: [SDK.md](https://github.com/WebSocketLite/WebSocketLite/blob/main/SDK.md) (also as a page with a searchable menu, [SDK.html](https://websocketlite.github.io/WebSocketLite/SDK.html)).

---

## Core capabilities

One programming model for service calls, events, streams and messaging, from local processes to distributed networks.

- **[Strongly typed RPC](#2-defining-services).** Define services as C# interfaces. A source generator writes typed proxies, service bases and binary messages for your serializer (MemoryPack or MessagePack) at build time; contract ids need no id file.
- **[Bidirectional channels](#5-calling-in-both-directions-events-auth-tokens).** Client and server are roles, not capabilities: both peers host and call services, and servers can dial clients. Many independent channels share one link; one-way calls and events keep their order per channel, two-way calls run concurrently.
- **[Resumable streaming](#22-streams-iasyncenumerablet-and-channelreadert).** `IAsyncEnumerable<T>` and `ChannelReader<T>` in both directions, with flow control. Streams resume after a dropped link or a restart, and a dedicated stream WebSocket keeps bulk traffic away from latency-sensitive calls.
- **[Durable queues](#6-durable-queues-rpcqueuet).** Server-hosted queues with a journal that survives restarts: publisher confirms, competing consumers, acknowledgements, retries, delays and dead letters.
- **[Real-time broadcasting](#51-groups-one-call-to-many-channels).** Send to groups, rooms or single users, serialized once per send. Memberships come back with their channels after a reconnect.
- **[Flexible transports](#13-loopback-same-process).** In the same process, messages pass in memory by reference; on the same machine they go over a [Unix domain socket](#14-unix-domain-sockets-same-machine); otherwise over a WebSocket, with or without TLS.
- **[Security and compression](#8-security-tls-encryption-pre-shared-key).** TLS, or Curve25519 + XChaCha20/AES-GCM link encryption with an optional pre-shared key; per-channel authentication; zstd, Brotli or LZ4; encryption and compression chosen per method.
- **[Large binary payloads](#11-large-payloads-blobs).** Blob methods stream raw bytes with one copy per side, interleaved with small calls, and can leave the link over a plain HTTP side channel.
- **[Transparent forwarding](#15-forwarding-proxy-nodes).** A proxy node relays channels to workers behind it by rewriting two header bytes, without deserializing anything.
- **[Distributed mesh](#16-mesh-networks-roles-and-call-signs).** Agents find each other by network and role, with Ed25519 membership certificates, and call each other by call sign over a direct link or relays.
- **[Built-in resilience](#52-mesh-groups-group-calls-failover-and-queries).** Automatic reconnection, restored channels and subscriptions, resumable streams, and groups that follow clients when they fail over to another mesh agent.
- **[Blazor WebAssembly](#12-blazor-webassembly).** Browser apps use the same typed contracts as the back end, with a fast path for large uploads and downloads and file uploads straight from an input.

Zero-allocation hot paths: the send, receive and dispatch loops, framing and relaying. The architecture is in [How it works](#how-it-works).

---

## Performance at a glance

Selected results from the published two-process loopback benchmarks: client and server in separate processes on one machine; the median of five machines, their range in brackets.

|  | WebSocketLite | Competitor | Scenario |
|---|--:|--:|---|
| **Concurrent RPC throughput** | **3.27M calls/s** (1.76M-4.38M) | SignalR MessagePack: 834K calls/s (its peak) | 64-byte echo, 128 connections with 16 calls in flight each, Kestrel |
| **RPC latency during streaming** | **187 µs p99** (64-320) | SignalR MessagePack: 14,770 µs p99 | 64-byte echo calls alongside a 16 KB server-to-client stream, with the default stream link (a WebSocket of its own) |
| **Streaming throughput** | **1,679 MB/s** (1,336-3,228) | SignalR MessagePack: 409 MB/s | The same mixed workload: the stream's own throughput |
| **Durable queue delivery** | **516K messages/s** (D 620K, E 412K) | RabbitMQ persistent queue: 57K messages/s | 1 KB messages from a durable queue (`Flush`: on disk before it is confirmed) to 4 consumers, in Linux containers; the average of D and E, the two machines that ran RabbitMQ (in Docker) |

Author-published measurements on five Windows machines (Ryzen 9 9950X, 7940HX and 7940HS), .NET 10, WebSocketLite 21.1.4, MemoryPack, TLS off. These are distinct benchmark scenarios, not physical-network throughput or independent measurements. Test setup and every result: [section 26](#26-performance); against SignalR: [Compared with SignalR](#27-compared-with-signalr).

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
| Durable queue, retries, dead letters | `RpcQueue<T>` on the orders node, declared in configuration | RabbitMQ quorum queue with a delivery limit and a dead-letter exchange; retry delays through a TTL queue or a plugin |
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
6. [Durable queues: `RpcQueue<T>`](#6-durable-queues-rpcqueuet)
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
28. [Queues compared with RabbitMQ](#28-queues-compared-with-rabbitmq)
29. [Compared with WCF](#29-compared-with-wcf)
30. [Other benchmarks](#30-other-benchmarks)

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
    <PackageReference Include="WebSocketLite" Version="21.1.4" />
    <PackageReference Include="WebSocketLite.CodeGen" Version="21.1.4" PrivateAssets="all" />
    <PackageReference Include="WebSocketLite.MemoryPack" Version="21.1.4" />
  </ItemGroup>
</Project>
```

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

A channel is cheap: a 16-bit id on the link. Calls on one channel are ordered as sent for one-way calls and events; two-way calls run concurrently on the receiving side (each handler runs as soon as its request arrives; answers come back in any order and are matched by id). Use separate channels for independent streams of work. A link supports up to 256 two-way calls in flight at once.

`client.State` (`ConnectionState`), `client.IsLoopback`, `client.IsUnixSocket`, `client.HasHttpChannel` (Blob side channel in use) describe the current link.

### 4.3 Several sockets per link: `CallLinks`, `StreamLinks`

A link is one connection between two peers: one handshake, one key exchange, one set of channels. Underneath, it can use more than one WebSocket. Each socket has its own send, receive and dispatch loops, and those loops bound what one socket carries: on a fast desktop about 2.5 GB/s of payload each way, less with encryption, and less still when many large calls queue behind each other. Clients and apps never come near that; a pair of servers that trade many large calls or several busy streams can. For them the link joins more sockets, and the channels and streams spread over them.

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
- **How many.** More sockets than the CPU has cores to run their loops cost more than they bring. On the five machines of section 30.4, 4 call sockets gave the most for large calls (2-8x one socket from 16 KB up) and 2 to 4 for small ones; 4 to 8 stream links gave the most for streams (2.5-7.7x); 16 of either ran no faster than 8, and small calls on 16 sockets ran slower than on one on most machines.

Measured with the benchmark's `--suite links` on five machines (client and server in two processes, 64 calls or streams in flight, each on its own channel): calls or items per second on one socket, then the gain over one socket, both the median of the five machines (every cell with its range in section 30.4):

| Pattern | Size | 1 socket | 2 | 4 | 8 | 16 |
|---|---|--:|--:|--:|--:|--:|
| Calls, plain | 64 B | 580,847 | 1.37x | 1.20x | 1.11x | 0.92x |
| Calls, plain | 16 KB | 68,288 | 1.66x | 2.07x | 2.12x | 2.19x |
| Calls, plain | 64 KB | 5,138 | 3.64x | 7.77x | 7.57x | 6.83x |
| Calls, TLS | 16 KB | 33,692 | 1.75x | 2.71x | 2.92x | 2.86x |
| Streams, plain | 1 KB | 967,475 | 1.92x | 4.19x | 5.47x | 4.12x |
| Streams, plain | 16 KB | 89,580 | 1.84x | 3.26x | 3.25x | 3.33x |
| Streams, WSL encryption | 1 KB | 745,330 | 1.98x | 5.69x | 7.72x | 5.94x |
| Streams, TLS | 16 KB | 76,742 | 1.76x | 2.93x | 3.25x | 2.99x |

Against WCF, which opens one connection per call or stream in flight, a 4-4 link turns the 16 KB calls and callbacks WCF led into a lead of 1.2-5.0x on all five machines, and with TLS its streams move about WCF's bytes (section 29.2).

**Recommended between servers: 4-4.** From the links suite and WSL scaled on the five machines:

| Setting | Value | Why |
|---|--:|---|
| `CallLinks` | 4 | Large calls gain the most at 4 (16 KB 2.1-2.7x one socket, 64 KB 3.4-7.8x, median) and small calls 1.2-1.9x; 8 adds at most 10% and 16 makes small calls slower. A 4-4 link beat WCF's connection per call on every machine |
| `StreamLinks` | 4 | Streams 2.4-5.7x one stream link. 8 pays only for many concurrent streams of small items (64 B and 1 KB: 3.7-7.7x) on hosts with 32 threads or more, and gives the same or less from 16 KB up |
| `MaxLinks` (host) | 16 (default) | Grants 4-4 and 4-8 and caps what a peer can ask for |
| Clients, Blazor | 1-1 (default) | One socket is not their limit, and WebAssembly runs on one thread |

```jsonc
// appsettings.json of a server that dials another server
"Rpc": { "Endpoints": { "Orders": { "Dial": [{ "Host": "orders", "Port": 9000 }], "CallLinks": 4, "StreamLinks": 4 } } }
```

Queue consumers that drain a backlog side by side on one shared 4-4 link get about 0.6x of what they get on a connection each (section 28.2): give a consumer that must drain fast a link of its own.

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

## 6. Durable queues: `RpcQueue<T>`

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
| `Overflow` | `RejectPublish` | What a full queue does: refuse the publish (`RpcQueueFullException`), or `DropHead`: drop its oldest messages (to the dead-letter queue, reason `Overflow`) |
| `MessageTtl` | 0 (none) | A message not delivered within this time goes to the dead-letter queue (reason `Expired`), or is dropped without one. A publish can give its own |
| `MaxAttempts` | 0 (no limit) | Deliveries a message gets at most (up to 255); after the last one fails it goes to the dead-letter queue (reason `Rejected`) |
| `RetryDelay` | 0 | How long a nacked message waits before it is delivered again (a nack can give its own) |
| `DeadLetter` | none | The queue that receives rejected, expired and dropped messages, with the reason |
| `MemoryLimit` | `32MB` | Message bytes kept in memory; beyond it, messages stay on disk and are read back in order as consumers catch up |
| `SegmentSize` | `64MB` | Size of one journal file |

Durations and sizes take the forms of section 20.2. The queue files live in `<Storage.Path>/queues/<server name>/<queue>/`; a browser keeps no files, so its queues are memory only.

**Publishing.** Any peer of the server, or the server itself, opens a queue by name and publishes:

```csharp
RpcQueue<OrderPlaced> orders = await client.GetQueueAsync<OrderPlaced>("orders");
await orders.PublishAsync(new OrderPlaced(42, "AAPL", 100));                    // completes when stored
_ = orders.PublishAsync(next);                                                  // fire and forget, still in order
await orders.PublishAsync(reminder, delay: TimeSpan.FromMinutes(5));           // not delivered before 5 minutes
await orders.PublishAsync(quote, ttl: TimeSpan.FromSeconds(30));               // expires after 30 s
await orders.FlushAsync();                                                     // everything published so far is stored

RpcQueue<OrderPlaced> local = server.Queues.Get<OrderPlaced>("orders");        // the server's own handle, no link
```

`T` is any type the link's serializer handles (a MemoryPack or MessagePack type, `string`, `byte[]`). `PublishAsync` completes when the queue stored the message at its durability: that is the publisher confirm. With `Flush`, a publish whose messages were all delivered and acknowledged before the flush is confirmed then, without waiting for the disk (as RabbitMQ does): a consumed message needs no fsync to be safe. Publishes are batched: up to `MaxInFlight` (8) batches wait for their confirm at a time, and what is published meanwhile goes in the next batch, so many small publishes cost few messages on the wire. A batch that was sent when the link dropped is sent again when the client reconnects, and the server stores it once. `GetQueueAsync<T>(name, route)` also opens a queue through a forwarding node or a mesh route (sections 15 and 16), like any channel.

**Across nodes.** A queue is opened on a channel like any service, so it can also be reached through a route: `GetQueueAsync<T>("orders", "@orders-agent")` opens the queue of the mesh agent `orders-agent` through the hub or gateway in between (an agent writes `mesh.GetQueueAsync<T>("orders-agent", "orders")`, which also takes a direct link when there is one), and a browser behind a gateway agent does the same with the gateway's `ClientNetworks`. The relays pass the frames on as they are; publish confirms, deliveries and acknowledgements cross every hop, and the queue stays on the agent that hosts it.

**Consuming.** A handler, or a loop:

```csharp
// Acknowledged when the handler returns, nacked (retried after RetryDelay) when it throws.
await orders.ConsumeAsync(async (delivery, ct) =>
{
    await Fill(delivery.Message, ct);
}, prefetch: 64, concurrency: 4, cancellationToken: stop);

// Or settle each delivery yourself.
await foreach (RpcQueueDelivery<OrderPlaced> delivery in orders.Consume(prefetch: 64, stop))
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
- `RpcQueueDelivery<T>` also has `Sequence` (the queue's number for the message), `Attempt` (1 on the first delivery), `Redelivered`, `EnqueuedAt` and, in a dead-letter queue, `DeadLetterReason`.
- Several consumers of one queue (on any peers) share its messages: each goes to one of them, round robin in batches. Messages are delivered in publish order; a redelivered message goes back to the front of the queue.
- Leaving the loop, or cancelling, stops new deliveries; what the consumer still holds can be settled until it disposes the queue. After a reconnect the consumer subscribes again by itself; settles of deliveries from before the drop are ignored, since those messages were already given back. When a consumer disposes its queue, or its link drops, every message it had not acknowledged goes back to the front of the queue for the others.
- `ConsumeAsync` with `concurrency` above 1 runs that many handlers at once (completion order may then differ from publish order).

**Guarantees.** At least once: a message is delivered until it is acknowledged, so a consumer that fails after its work but before its acknowledgement reaches the server gets the message again (`Redelivered` is true). Make handlers idempotent, or check `Sequence`. With `Flush`, a confirmed publish survives a crash of the machine; with `Write`, a crash of the process. Attempts, acknowledgements and the order survive a restart.

**Managing queues** (server side, `server.Queues`): `Names`, `Exists(name)`, `GetInfo(name)` (`RpcQueueInfo`: `Ready`, `Unacked`, `Delayed`, `Consumers`, `Published`, `Acked`, `DeadLettered`, `Durability`), `Purge(name)` (removes ready and delayed messages, returns how many), `Declare(name, options)`, `Close()`. A peer reads the same counters with `await queue.GetInfoAsync()`.

**How it is stored.** Each queue appends its messages to journal files (`<seq>.wslq`, records with a CRC-32C, checked on start; a torn tail is cut) and its acknowledgements to an ack log (`acks.wsla`, rewritten when it grows over 1 MB). A file is deleted once every message in it is acknowledged. Messages over the memory limit are read back from the journal when consumers reach them. Retries and delayed publishes are released by the server's existing sweeper (every 100 ms to 1 s), with no thread or timer of their own. Each queue has one lock; publishes and deliveries go as batches of up to 256 messages (256 KB).

**Not covered.** Queues live on one server: no replication to another node (run a queue on the agent that owns the work, and reach it through the mesh), no exchanges or routing keys (name the queue), no priorities.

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

The .NET rows from the 18.0.0 run, per transport, are in [24.7](#302-large-payloads).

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
| `Advertise` | servers: the listen address (machine name when listening on all interfaces); clients: none | Addresses other agents may dial directly, `[ { "Host": "...", "Port": N } ]`, with this endpoint's `UseTls`. `[]` = never dialed directly |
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
- Keys are flat: the `RpcOptions` keys and the `RpcConnectionOptions` keys sit side by side in an endpoint. The nested objects are `Mesh` (section 16.3) and `Queues` (section 6).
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
| `Dial` | none | client, or a server that dials | Array of addresses. A client tries them in turn; a server dials all of them |
| `UseTls` | `false` | both | wss/https for Listen and Dial. A dialer must know it, so it isn't sent by the server |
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
| `TimeoutException` ("RPC request timed out.") | No answer within `RequestTimeout` |
| `InvalidOperationException` | The link is down (the call must be retried; the client reconnects by itself), or more than 256 two-way calls are in flight |
| `RpcTargetLostException` | A routed channel's worker went away (section 15), or a mesh route broke (section 16) |
| `RpcMeshException` | `RpcMesh.GetProxyAsync` / `ConnectAsync`: the call sign is not visible or has no route (section 16) |
| `RpcConnectionRejectedException` | The server refused the connection in the handshake (validator, duplicate link, key confirmation failure / PreSharedKey mismatch, contract mismatch) |
| `RpcBlobException` (`StatusCode`) | A Blob ticket transfer was refused (404 unknown, used or expired ticket; 413 too large; 500 handler failed) |
| `RpcQueueFullException` (`Queue`) | A publish to a full queue whose `Overflow` is `RejectPublish` (section 6). Opening a queue that is not declared (without `AutoCreate`) fails with `RpcResponseException`, `ErrorCode = QueueNotFound` |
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

- WebSocket path `/ws/`, binary messages. Wire protocol 21; peers with another version are refused in the handshake.
- Frame: `[Flags:1][ChannelId:2 LE][Envelope]`. Envelope: `[Head:1]([CallbackId:2 LE] two-way only)[TypeId:2 LE]([TokenLength: varint][Token])[Body]`; head bits 0-1 kind (0 one-way, 1 request, 2 response), 0x04 auth token present, bits 4-7 serializer id (0 for WebSocketLite's own messages, ids below 50, in its built-in format). Flags: 0x01 compressed, 0x02 encrypted, 0x08 encryption required.
- Batch: `[0x10]([Length: varint][Frame])...`.
- Chunk: `[0x20 | First 0x80 | Last 0x40][Slot:1]([Total:4])[data]`, at most 8 large messages in flight per direction.
- Blob stream: first chunk `[0x20|0x80|0x10(|0x40)][Slot][Total:4][FrameLength:4][Frame][piece]`, then `[0x20(|0x40)][Slot][piece]`. Pieces are encrypted one by one when the frame is, and never compressed.
- Blob reference (HTTP side channel): `[0x70][0][Length:4][FrameLength:4][Frame][Id:16]`.
- Channels: 16-bit ids (the dialer opens odd ids, the acceptor even); channel 0 is the system channel.
- Stream frame (section 2.2): an ordinary frame of the call's channel whose payload is `[0xC8][Kind:1][StreamId:2 LE][Body]`; kinds 1 item (the serialized item; the serializer id in the high 4 bits of the kind byte, as for 6), 2 complete, 3 error (`[Code:1][UTF-8 message]`), 4 cancel, 5 credit (`[Count:4 LE]`), 6 items (`([Length: 7-bit varint][Item])...`: a producer packs the items its source has ready, as far as its credit goes, into one frame of up to 32 KB (below the interleaving threshold), sent as soon as the source has to wait; the consumer is woken once per frame). Stream ids are per channel, chosen by the caller; frames from the side that did not open the stream carry bit 0x8000. An id is reused only after both sides sent and received a final frame.
- 256 two-way calls in flight per link. `MaxMessageSize` per message (16 MB default). Blob HTTP threshold 1 MB.
- HTTP endpoints under `/ws/blob/`: `<ticket>` (tickets), `u/<token>/<id>`, `d/<token>/<id>`, `p/<token>` (side channel).
- Mesh (section 16): one-way `MeshHello`, `MeshAnnounce`, `MeshWithdraw` and two-way `MeshPing` on the system channel (core contracts 18-22); routed channels name the agent as route `@<callsign>`.
- Groups (section 5.2): one-way `GroupMessage` and two-way `GroupQuery` on the system channel, one-way `ChannelGroups` from host to client (core contracts 23-26); `ReserveChannel` carries the channel's group names.
- Queues (section 6): on a channel of the queue service, two-way `QueueOpen`, `QueueInfo` and `QueuePublish` (`[1][Batch:8][Count:4][Length:4]` then records `[Length:4][Flags:1]([TTL ms: varint])([Delay ms: varint])[message]`), one-way `QueueSubscribe` (prefetch), `QueueDeliver` (`[1][Count:4][Length:4]` then records `[Tag:8][Seq:8][Enqueued:8][Attempt:1][Flags:1][Length: varint][message]`) and `QueueAck` (`[1][Count:4][Length:4]` then `[Op:1][Tag:8]([Delay ms: varint])`; ops ack, nack, reject, release) (core contracts 27-34). The flags byte carries the serializer id in its high 4 bits; messages are serialized once by the publisher and passed on as bytes.

---

## 26. Performance

The two-process numbers below come from five Windows machines that ran the same self-contained `WebSocketLite.Benchmark --suite all` package (`--full`: 1 s warm-up and 3 s measured per cell) on 2026-12-16 between 11:32 and 13:52, with version 21.1.4, MemoryPack, .NET 10.0.16, Release and Server GC: every suite, including durable queues against RabbitMQ (28.1) and WCF (29.1). Each machine ran its own client and server; nothing crossed machines. Cells that looked off, the WCF suite (redesigned after the run) and E's queue suite were run again the same evening with `--cells` and merged into the run folders; each folder's `reruns.md` lists what changed. The same machines ran the whole suite a second time that evening (18:31-21:17) with version 21.1.6, which adds several sockets per link (section 4.3). Apart from the cells that use that, it repeated this run: per machine and suite the median cell landed within 2% of the first run, with two exceptions in the sixth open item, and E's streams ran 22% faster. So the tables keep the first run, and the cells that put one link on several sockets, which exist only in the second run, are kept apart from the like-for-like comparisons: WSL scaled against WCF in 29.2, queues on one link in 28.2 and the links suite in 30.4 (folders `*-20261216-18*` and `*-20261216-19*`, the comparison of the two runs in `cross-21.1.6.md`). The machines were not idle: B and E did other work during the run (last column), and A, C and D ran nothing else of note.

| Machine | CPU | Logical CPUs | Dies (CCDs) | Memory | Memory speed | Power plan | Windows build | Other work during the run |
|---|---|--:|--:|--:|--:|---|---|---|
| A (reference) | Ryzen 9 9950X | 32 | 2 | 64 GB | 5200 MT/s | High performance | 26300 | none |
| B | Ryzen 9 9950X | 32 | 2 | 192 GB | 3600 MT/s | High performance | 26100 | a light to medium load on several threads |
| C | Ryzen 9 7940HX | 32 | 2 | 32 GB | 5200 MT/s | High performance | 26300 | none |
| D | Ryzen 9 7940HS | 16 | 1 | 96 GB | 5600 MT/s | Balanced | 26300 | none; Docker, so the queue suite ran in Linux containers against RabbitMQ |
| E | Ryzen 9 7940HS (laptop) | 16 | 1 | 32 GB | 6400 MT/s (LPDDR5X) | Turbo | 26300 | a work remote desktop session and, from time to time, team calls |

Three differences matter most in the results. A, B and C have two CPU dies, each with its own L3 cache, while D and E have one; code that hands work between threads pays more on two dies (section 27.5). B has the slowest memory and an older Windows build, and SignalR runs faster on B than on any other machine. B and E shared their CPUs with other work, so their cells, single calls and p99 most of all, carry that load: read a cell where only B or E stands out as the machine's state before reading it as the framework's.

Tables and charts show the median of the five machines unless they name one (the queue tables against RabbitMQ: the average of D and E, the two that ran it), and ratios are the median of each machine's ratio; the cross-machine tables show each machine. Treat the numbers as relative: compare WebSocketLite with SignalR in the same cell rather than across tables, since repeated runs drift by 10-30% (E, a laptop, drifts most). SignalR runs with its defaults (one invocation at a time per connection; JSON sends `byte[]` as base64). Higher is better unless the column says otherwise.

**Like with like.** Every comparison with SignalR pairs the same work: WebSocketLite plain against SignalR plain, and WebSocketLite with TLS against SignalR with TLS (on a TLS link WebSocketLite skips its own encryption, so both encrypt once, in TLS). WebSocketLite's own encryption (`UseEncryption` without TLS) has no SignalR counterpart: rows and columns marked **WSL only** show what that feature costs against WebSocketLite plain, and no ratio or count against SignalR includes them. Compression is each framework's own (zstd for WebSocketLite, permessage-deflate for SignalR), so compressed cells compare two different codecs on the same payload, not identical work. The raw results are in [WebSocketLite.Benchmark/BenchmarkResults](https://github.com/WebSocketLite/WebSocketLite/tree/main/WebSocketLite.Benchmark/BenchmarkResults), one folder per machine for this run (`*-20261216-1*`, next to the folders of earlier runs) plus `cross-5-machines.md`, every cell of this run side by side with its cell number (the `cell_no` column of every CSV; `--cells` runs chosen cells again, section 26.1). Each folder of a 32-thread machine also holds `push-1die` and `push-2dies`, the push suite pinned to 16 logical CPUs on one die and spread over two (section 27.5). The stream blocks are JSON-like text, so zstd has work to do. The in-process numbers (test suite) are from the 16-thread laptop (machine E) in [WebSocketLite.Tests/PerformanceResults](https://github.com/WebSocketLite/WebSocketLite/tree/main/WebSocketLite.Tests/PerformanceResults) (`20261205-025738-*`). [README.html](https://websocketlite.github.io/WebSocketLite/) has an interactive table of every cell on every machine, and a tooltip on every outlier with the machine, its setup, how it differs from the others and a reading of the cause.

**Where WebSocketLite leads.** Every stream cell on every machine: 240 of 240 head-to-head cells (plain, TLS, compressed, TLS and compressed), 1.31-11.1x SignalR MessagePack (27.4). Small calls next to a running stream, where streams get a WebSocket of their own: 4.2-105x SignalR's calls per second with a p99 3-284 times lower, while the stream itself moves 2-6x the bytes (27.4). Calls without compression: 229 of 240 cells (27.2). Push to clients: 164 of 180 plain cells and 161 of 180 TLS cells (27.5). Against WCF on .NET Framework 4.8 over net.tcp, 64 B and 1 KB with 16 or 128 in flight on every machine: calls at 1.2-6.6x and callbacks at 1.7-7.6x, with TLS 1.7-8.9x and 2.0-8.6x; one stream of 1 KB or 16 KB items with TLS at 1.4-3.3x its bytes (29.1). Durable queues against RabbitMQ in Docker on D and E: 1.4-2.0x its confirmed publishes and 7-18x its consumption for 64 B and 1 KB messages, with fsync on both sides (28.1). Between servers, with a link on several sockets (WSL scaled, 29.2), the 16 KB calls and callbacks WCF leads on one socket turn into a lead on every machine: calls at 1.2-2.5x WCF and callbacks at 2.2-5.0x.

**Open items.** Six results are behind where they should be:

1. **Push streams to many clients on two dies.** Streams to 10 or 100 clients on A, B and C run at 0.52-0.87x SignalR in a few cells (64 B and 1 KB items), where D and E, with one die, lead most of them by up to 2x. Push in general costs several times the server CPU per message on two dies; pinned to one die those machines are the fastest of the five. Section 27.5.
2. **`Flush` queues with publishers and consumers at once.** With fsync per group commit, publishing and consuming 64-byte messages together runs at 2,000-24,000 messages/s on A, B and C, while publishing alone runs at 20,000-66,000 and the same cells with `Write` at 1.1-1.5 million; in Linux containers on D and E the same `Flush` cell runs at 247,000-309,000. 64 KB `Flush` messages with publishers and consumers at once are uneven on E: 347-720 per second in Docker against RabbitMQ's 2,639-4,534 there and 8,331-9,038 on D, and in two passes on Windows once 203-278 and once 2,116-6,243 (cells 5017-5018). A consumer's acknowledgements and the publisher's flushes should share a group commit; my guess, to be checked with a profile, is that on NTFS they queue behind each other. With the publisher and the consumer on one link (28.2) the same `Flush` cells run 2.7-2.9x faster (median of five machines, up to 8.8x), which points the same way. Section 28.1.
3. **Many large calls in flight against WCF.** 16 KB calls with 16 or 128 in flight run at 0.61-1.10x WCF net.tcp (0.66-1.07x with TLS), and 16 KB callbacks with 128 in flight at 0.44-1.67x: WCF spreads them over one connection each, WebSocketLite carries them on one connection, whose send and receive loops then bound it at about 2.5 GB/s of payload on A. One at a time and with small messages WebSocketLite leads. On a link with 4 call sockets (section 4.3), 16 KB calls run at 1.24-2.52x WCF (TLS 1.27-2.38x) and 16 KB callbacks at 2.21-3.79x (TLS 2.87-4.95x) on all five machines, so between servers the gap closes by configuration; on the default single call socket it stays. Sections 29.1 and 29.2.
4. **Several streams on one link.** Streams to one client share its stream link: 16 streams of 1 KB items deliver about a quarter of what one stream does (A: 698 MB/s against 2,682), and 16 KB streams no more than one, while WCF, with one connection per stream, moves 3-8 times the bytes with 16 or 128 streams. With 4 stream links (section 4.3) the same streams move 1.9-9.3x what they move on one stream link, 0.57-1.17x WCF's bytes with TLS and 0.41-0.65x plain: closer, and still short of WCF without TLS. Sections 29.1 and 29.2.
5. **Small calls on B and E.** Eleven of the 240 uncompressed matrix cells trail SignalR MessagePack: five are calls with 16 in flight on B (four of 1 KB, one of 64 B; 0.83-0.91x), where SignalR runs faster than anywhere else, and six are 64 B and 1 KB calls with 1 or 16 in flight on E (0.88-0.98x), which shared its CPUs with a remote desktop session and calls. A, C and D lead all of them.
6. **Whole suites of WebSocketLite cells on two dies in the second run.** In the 21.1.6 run, C's matrix ran its WebSocketLite cells a median of 19% lower than the first run (SignalR in the same suite within 1%), and the WCF suite's WebSocketLite calls and callbacks with 1 or 16 in flight ran 13-26% lower on A, B and C (WCF within 2%; D and E unchanged; the matrix on A and B unchanged). Those cells ran once more that night (21.1.6 again, `--cells`): B's and C's WCF-suite cells came back to the first run's level (0.95-1.02x), so they were run-to-run variance, while A's WCF-suite cells at 1 and 16 in flight (0.85-0.90x) and C's matrix (0.83-0.90x, with 17-18% more CPU per call, while SignalR ran 15-22% faster in the same rerun) repeated. The same 21.1.6 code shows no change in A's matrix or on B, D and E, so a cost in the code would have to depend on the machine; `benchmark-ab.ps1` runs the affected cells on A and C with the 21.1.4 and 21.1.6 libraries in turns to settle it.


### 26.1 How it is measured

| Tool | What it runs | Output |
|---|---|---|
| Test suite, `Category=Performance` | In one process (client and server share the CPUs, both sides counted): part 1 echo against SignalR, part 2 forwarding cost, part 2b forwarding over each transport, part 3 transports (same/other process x WebSocket/Unix socket/loopback), part 4 100 MB serialized against Blob, part 5 streams against SignalR, then the loopback, codec, serializer and compression studies. 3 s per cell (`WSL_PERF_SECONDS`), about 45 minutes | `WebSocketLite.Tests/PerformanceResults/<time>-perf-run.md` plus one CSV per part; `WSL_PERF_RUN=<stamp>` adds parts to an existing report |
| `WebSocketLite.Benchmark` | Two processes on loopback TCP, a console client and a console server it starts, so each side's CPU and allocations are measured on their own. Suites: `matrix` (TLS x encryption x compression x interleaving x auth x size x calls in flight, plus small calls during a 1 MB transfer), `compare` (hosts and security), `stream`, `scale` (1-128 connections), `push` (server to client: one-way per connection, group, stream, two-way; 1-100 clients, 64 B-16 KB), `queue` (durable queues against RabbitMQ, section 28.1), `wcf` (against WCF on .NET Framework 4.8, Windows, sections 29.1 and 29.2), `links` (calls and streams over 1 to 16 sockets per link, section 30.4) | `BenchmarkResults/benchmark-<time>-<suite>.md` and `.csv` |
| `WebSocketLite.Benchmark --suite all` | Every suite, each against its own server process (on 32 or more logical CPUs also the push suite on half of them, one die and then two, about 9 minutes more; queue first, so a stopped Docker shows at once): 105-113 minutes in the first run below and 132-137 in the second, which adds the links suite and WSL scaled, about 2.5 hours with `--long` (2 s + 6 s per cell); `--parts` picks suites, `--cores N` limits both processes to N logical CPUs, `--auth off` or `on` keeps one auth setting; every cell has a fixed number (matrix from 1, compare 1001, stream 2001, scale 3001, push 4001, queue 5001, wcf 6001, push-1die 7001, push-2dies 8001, links 9001), shown in the console and in the `cell_no` column, and `--cells 12,381,4030-4035` runs only those cells | A folder `<machine>-<N>t-<time>` with `machine.json`, `summary.md`, `console.log` and each suite's md + csv |
| `WebSocketLite.Benchmark report <folder> <folder>...` | Puts complete runs from several machines (or core counts) side by side | `cross-<time>.md` |
| `WebSocketLite.Benchmark merge <run> <cells run>` | Puts the cells of a `--cells` run into the complete run of the same machine, replacing the rows with the same numbers | The run's CSVs, and `reruns.md` with the old and new rows |

To compare machines, `publish.ps1` builds a self-contained zip (no SDK needed on the target) with `run-full.cmd` / `run-full.sh` (it installs a trusted localhost certificate for the TLS cells first when needed) and `compare-runs.cmd`. Details: [WebSocketLite.Benchmark/README.md](https://github.com/WebSocketLite/WebSocketLite/blob/main/WebSocketLite.Benchmark/README.md).

---

## 27. Compared with SignalR

ASP.NET Core SignalR is the default choice for real-time .NET, and the closest thing to WebSocketLite. Both keep a long-lived connection and let either side call the other. They make different trade-offs: SignalR aims at reach (any browser, any network, several client languages, managed scale-out); WebSocketLite aims at .NET-to-.NET systems that need typed contracts, many concurrent conversations per link and low overhead. Measured results are in section 26.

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
| Durable queues | `RpcQueue<T>`: messages stored on the server (fsync, OS cache or memory), publisher confirms, competing consumers with acks, retries, dead letters, TTL and delays | None built in; a separate broker |
| Clients | .NET, including Blazor WebAssembly | .NET, JavaScript / TypeScript, Java and more |
| Support | One author | Microsoft, part of ASP.NET Core, large ecosystem |

**When SignalR fits better:** plain JavaScript or mobile clients, browsers behind proxies that block WebSockets, groups that span many servers without a mesh, or a managed service to scale out. **When WebSocketLite fits better:** .NET services and Blazor apps that call each other heavily, need many independent conversations on one link, move large binary payloads, run several processes on one machine, or route between servers.

### 27.1 Calls against SignalR (two processes)

`--suite matrix`, one connection, a `byte[]` echo, TLS off, auth off, WebSocketLite in the same Kestrel server as SignalR. Median of the five machines:

| Payload | WSL calls/s, 128 in flight | SignalR MessagePack | SignalR JSON | vs MessagePack | WSL CPU µs/call | MessagePack CPU µs/call | JSON CPU µs/call |
|---|--:|--:|--:|--:|--:|--:|--:|
| 64 B | 1,022,920 | 534,040 | 475,415 | 1.92x | 7.4 | 26.9 | 29.9 |
| 1 KB | 820,912 | 334,802 | 199,879 | 2.33x | 11.0 | 34.0 | 50.2 |
| 16 KB | 73,709 | 22,576 | 18,154 | 3.01x | 101 | 329 | 172 |
| 256 KB | 2,634 | 986 | 415 | 1.99x | 1,271 | 4,164 | 2,324 |

CPU is client plus server per call. A 64-byte call one at a time allocates about 530 bytes on the client and 400 on the server, against 1,490 and 1,050 for SignalR MessagePack, the same on every machine (at 128 in flight WebSocketLite's fall to about 340 and 210; SignalR's counters vary too much there to quote).

**The Windows send buffer.** Windows gives a TCP socket a 64 KB send buffer. With about 2 MB of 16 KB calls in flight, a link with that buffer stops and starts: every 10-30 ms all its calls finish in one burst, so p99 reaches 20-40 ms while p50 stays near 2 ms. WebSocketLite sets 4 MB on the sockets it dials and on its Kestrel listener (`SocketSendBufferSize`, Windows only). Plain 16 KB calls at 128 in flight run at 61,845-97,289 calls/s across the machines, with p99 from 2.4 ms (A) to 8.1 ms (C; B 7.7 ms, E 6.2 ms, D 3.6 ms). SignalR JSON shows the stall: its p99 for the same cell is 21-49 ms on every machine.

WebSocketLite against SignalR MessagePack on each machine, calls/s at 128 in flight:

| Machine | 64 B | 1 KB | 16 KB | 256 KB | 64 B, TLS | 1 KB, TLS | 16 KB, TLS | 256 KB, TLS |
|---|--:|--:|--:|--:|--:|--:|--:|--:|
| A: 9950X, 32 threads | 1.88x | 2.33x | 3.47x | 1.93x | 1.56x | 2.48x | 2.03x | 3.02x |
| B: 9950X, 32 threads | 3.06x | 2.82x | 2.57x | 1.77x | 2.01x | 1.90x | 1.74x | 1.96x |
| C: 7940HX, 32 threads | 1.92x | 2.31x | 3.26x | 2.76x | 1.35x | 2.26x | 2.48x | 2.85x |
| D: 7940HS, 16 threads | 1.98x | 2.65x | 3.01x | 3.08x | 1.38x | 2.29x | 1.93x | 2.44x |
| E: 7940HS, 16 threads | 1.78x | 2.28x | 2.98x | 1.99x | 1.34x | 2.06x | 1.85x | 2.66x |

Latency of one call at a time (p50, median of the five machines): 64 B 46 µs against 66 µs for SignalR MessagePack and 54 µs for JSON; 1 KB 46 / 68 / 58 µs; 16 KB 67 / 117 / 90 µs; 256 KB 378 / 1,028 / 742 µs. The 64-byte p50 on each machine: A 36 against 46 µs, B 34 against 52 µs, C 46 against 66, D 61 against 69 (Balanced power plan: each call pays a core wake-up), E 78 against 71 (E shared its CPUs with a remote desktop session; the fourth open item).

**SignalR with parallel invocations.** SignalR runs one hub invocation of a client at a time by default (`MaximumParallelInvocationsPerClient` 1), so calls in flight on one connection wait for each other on the server. The matrix and the compare and scale suites also run SignalR MessagePack on a hub with it raised to 128 ("SignalR MsgPack par"). It changes nothing measurable here: against the default hub, 0.86-1.30x per cell and 1.00x on the geometric mean of all 480 cells with 16 or 128 in flight, so every ratio above holds against both. The echo hub method returns synchronously, so its invocations finish before the next one is read either way; a hub method that awaits I/O would gain more from the setting.

**Small calls during a large transfer:** 16 64-byte calls in flight on one channel while a 1 MB echo runs on another. Median small-call latency, median of the five machines: WebSocketLite 206 µs, SignalR MessagePack 3,588 µs, SignalR JSON 8,630 µs (17x and 39x); across the five machines WebSocketLite 174-272 µs against 2,144-4,188 µs for MessagePack. The 1 MB echo itself runs at 320 MB/s with interleaving (860 MB/s with interleaving off, when the small calls wait behind whole 1 MB frames: p50 1,362 µs) against 442 MB/s for SignalR MessagePack; bulk data belongs in [Blob methods](#11-large-payloads-blobs). A stream next to calls is a different case: section 27.4.

**In one process** (test suite part 1, machine E, 3 s cells, 32 in flight), WebSocketLite against SignalR MessagePack: 64 B 484,002 vs 374,969 (1.29x), 1 KB 301,428 vs 250,414 (1.20x), 16 KB 51,036 vs 19,412 (2.63x), 256 KB 1,748 vs 721 (2.42x). CPU per call at 1 KB: 17.3 µs, against 41.1 for MessagePack and 53.0 for JSON. With TLS: 64 B 396,578 vs 321,471 (1.23x), 16 KB 26,663 vs 15,741 (1.69x).

### 27.2 Security, compression and auth

The same matrix, every combination of TLS, WebSocketLite encryption (`UseEncryption`, AES-GCM here) and zstd (`UseCompression`, level Low), calls/s at 128 in flight, auth off, median of the five machines. The payload is text, so zstd has something to compress. SignalR has no encryption of its own; its compression is WebSocket permessage-deflate. Rows with WSL encryption on are WSL only (compare them with the same row with encryption off); the like-for-like rows are WSL encryption off against SignalR with the same TLS setting.

| TLS | WSL encryption | Compression | 64 B | 1 KB | 16 KB | 256 KB |
|---|---|---|--:|--:|--:|--:|
| off | off | off | 1,022,920 | 820,912 | 73,709 | 2,634 |
| off | off | zstd | 998,685 | 282,563 | 35,398 | 2,276 |
| off | on | off | 671,587 | 605,516 | 62,662 | 2,790 |
| off | on | zstd | 675,673 | 260,049 | 30,896 | 1,948 |
| on | off | off | 834,000 | 575,052 | 41,082 | 2,485 |
| on | off | zstd | 831,201 | 259,455 | 28,707 | 1,868 |
| on | on | off | 626,788 | 467,937 | 38,213 | 2,382 |
| on | on | zstd | 593,241 | 246,146 | 28,645 | 1,771 |
| WSL on HttpListener | off | off | 875,881 | 615,272 | 52,578 | 407 |
| SignalR MessagePack | | off | 534,040 | 334,802 | 22,576 | 986 |
| SignalR MessagePack | | deflate | 632,895 | 217,541 | 8,886 | 187 |
| SignalR MessagePack, TLS | | off | 604,983 | 253,899 | 17,274 | 871 |
| SignalR MessagePack, TLS | | deflate | 608,473 | 191,120 | 8,332 | 181 |
| SignalR JSON | | off | 475,415 | 199,879 | 18,154 | 415 |
| SignalR JSON, TLS | | deflate | 517,310 | 130,143 | 44,047 | 282 |

What to take from it:

- **Without compression and without its own encryption, WebSocketLite is ahead of SignalR MessagePack in 229 of 240 cells** across the five machines (TLS off and on, auth off and on, every size and 1, 16 or 128 in flight). The eleven exceptions are on the two machines that shared their CPUs with other work: five calls with 16 in flight on B (0.83-0.91x) and six 64 B and 1 KB calls with 1 or 16 in flight on E (0.88-0.98x); the fourth open item.
- **TLS or WSL encryption, not both.** The benchmark host registers sockets without `transportEncrypted`, so its "TLS on, encryption on" rows encrypt twice. A real host listening with TLS (`UseTls`, `CertificatePath`, or `RegisterClientAsync(..., transportEncrypted: true)`) skips WSL encryption on those links and lands on the "TLS on, encryption off" row. Without TLS, WSL encryption costs 26-45% of throughput on 64-byte calls at 128 in flight on A, C, D and E (an AES-GCM seal and open per message) and less as messages grow; at 16 in flight, 64-byte and 1 KB calls run at 0.86-1.14x SignalR MessagePack, which encrypts nothing, and 16 KB and 256 KB calls at 1.89-3.07x. B pays the most: 58% on 64-byte calls and 0.69-0.73x SignalR at 16 in flight, against 26% on A with the same CPU; the data is in cache, so the platform (build, possibly memory integrity) and the other work B was doing are likelier causes than its memory speed.
- **Compression costs CPU that loopback doesn't pay back.** zstd at level Low turns a 1 KB echo from 821,000 into 283,000 calls/s here (median of the five machines), because loopback moves bytes for free. On a real network the smaller messages win once the link, not the CPU, is the limit: the test suite's compression study (`*-perf-compression.csv`) ranks the algorithms and levels by link speed. Leave `UseCompression` off on fast LANs and on loopback; turn it on per service (`RequireCompression`) for large compressible data over slow links. Messages under 1 KB are never compressed (`MinCompressLength`), so the 64-byte rows match with and without zstd. Most of the cells where SignalR MessagePack is ahead are compressed ones (its permessage-deflate against zstd).
- **Latency of one call** moves less: 36.1 µs plain, 37.2 µs with WSL encryption (WSL only), 47.2 µs with TLS, 48.5 µs with both, against 46.4 µs (52.2 µs with TLS) for SignalR MessagePack at 64 B.

**Auth.** Every matrix cell ran twice back to back, auth off and then on. With auth on, WebSocketLite opens its channel with a token and the handler checks it the way section 10 ("Authorization per method") shows: compared once, then `RpcChannel.TryGetTrust` on every later call. SignalR connects with a bearer token (an authentication handler reads it) and calls a hub method with `[Authorize]`, which evaluates the policy on every invocation. Change from auth off to auth on, geometric mean over all cells of each framework on each machine:

| | Calls/s | p50 latency | CPU per call |
|---|--:|--:|--:|
| WebSocketLite, Kestrel | -1.7% to +0.3% | +0.8% to +3.2% | -0.5% to +3.0% |
| WebSocketLite, HttpListener | -2.8% to +0.1% | -0.7% to +5.4% | +0.7% to +2.0% |
| SignalR MessagePack | -6.9% to -3.8% | +3.9% to +6.9% | +3.4% to +6.4% |
| SignalR MessagePack, parallel invocations | -7.2% to -4.5% | +4.7% to +7.3% | +5.1% to +7.1% |
| SignalR JSON | -7.0% to -3.3% | +2.9% to +7.7% | +2.5% to +6.5% |

A trusted channel makes WebSocketLite's check nearly free; SignalR pays for the policy on each call.

The `compare` suite (hosts and security, in the same folders) repeats a subset of these cells; `cross-5-machines.md` lists it with the others.

### 27.3 Scaling with connections

`--suite scale`: N connections at once, 16 calls in flight each, both processes on the same machine. One connection is bound by its own three loops, so throughput grows with connections until the CPUs are shared out. Machine A:

| Scenario | 1 conn | 8 conns | 32 conns | 128 conns | Peak | Server CPU µs/call at peak |
|---|--:|--:|--:|--:|--:|--:|
| WSL Kestrel, 64 B | 302,416 | 1,313,973 | 2,282,538 | 3,274,881 | **3,274,881** (128) | 4.09 |
| WSL Kestrel + WSL encryption, 64 B | 250,885 | 1,101,252 | 1,869,113 | 2,986,084 | 2,986,084 (128) | 4.68 |
| WSL Kestrel + TLS, 64 B | 266,516 | 1,159,788 | 2,044,923 | 3,034,774 | 3,034,774 (128) | 4.50 |
| WSL HttpListener, 64 B | 270,151 | 930,720 | 1,921,016 | 2,201,039 | 2,543,984 (64) | 5.44 |
| SignalR MessagePack, 64 B | 252,302 | 758,567 | 470,190 | 416,481 | 928,070 (16) | 14.26 |
| SignalR MessagePack + TLS, 64 B | 208,304 | 708,522 | 423,085 | 388,827 | 757,458 (16) | 17.68 |
| SignalR MessagePack, parallel invocations, 64 B | 247,858 | 757,576 | 433,515 | 416,428 | 870,882 (16) | 14.95 |
| WSL Kestrel, 1 KB | 264,323 | 1,021,375 | 1,306,016 | 2,116,865 | 2,116,865 (128) | 6.35 |
| WSL Kestrel + TLS, 1 KB | 195,376 | 769,397 | 1,061,465 | 1,374,176 | 1,374,176 (128) | 9.74 |
| SignalR MessagePack, 1 KB | 194,126 | 505,218 | 405,014 | 403,638 | 589,510 (16) | 22.69 |

Peak 64-byte calls/s on each machine:

| Machine | WSL Kestrel | SignalR MessagePack | Ratio |
|---|--:|--:|--:|
| A: 9950X, 32 threads | 3,274,881 | 928,070 | 3.5x |
| B: 9950X, 32 threads | 4,384,894 | 1,634,195 | 2.7x |
| C: 7940HX, 32 threads | 3,395,805 | 833,908 | 4.1x |
| D: 7940HS, 16 threads | 2,752,072 | 635,694 | 4.3x |
| E: 7940HS, 16 threads | 1,825,350 (32) | 639,534 | 2.9x |

SignalR peaks at 4-16 connections and falls back after on A, C, D and E (A: 416,000 calls/s at 128); on B (1.63 million calls/s; B is the one machine on Windows build 26100) it holds its peak to 128 connections; with parallel invocations it peaks at the same counts. WebSocketLite keeps growing to 128 connections at about a quarter of SignalR's server CPU per call on every machine but E, where it peaks at 32 connections: E shared its 16 threads with a remote desktop session. Each two-way call takes its pending-call object from a lock-free slot per CPU core, so 2,048 calls in flight share no lock. At 128 connections the 64-byte p99 on machine A is 1.5 ms for WebSocketLite and 16.7 ms for SignalR MessagePack.

### 27.4 Streams

One stream at a time on one connection, whole streams back to back (per stream 100,000 ints, or blocks of JSON-like text: about 2 MB of them in two processes, 20,000 1 KB or 2,000 16 KB in one), default credit window (256 items, and about 512 KB for items over 2 KB). Server to client is an `IAsyncEnumerable` result (SignalR: a streaming hub method read with `StreamAsync`); client to server an `IAsyncEnumerable` parameter (SignalR: a client-to-server stream).

Two processes (`--suite stream`), items/s, median of the five machines. The ratio column (the median of each machine's ratio) pairs WSL plain with SignalR MessagePack and WSL TLS with MessagePack TLS; the two WSL only columns have no SignalR counterpart and compare with WSL plain:

| Direction | Item | WSL plain | WSL encryption (WSL only) | WSL zstd + encryption (WSL only) | WSL TLS | SignalR MessagePack | MessagePack TLS | SignalR JSON | WSL vs MessagePack (plain / TLS) |
|---|---|--:|--:|--:|--:|--:|--:|--:|--:|
| server -> client | int | 3,685,451 | 3,849,587 | 3,716,053 | 3,508,205 | 2,006,193 | 1,894,478 | 1,292,738 | 1.83x / 1.77x |
| server -> client | 1 KB | 1,741,824 | 1,546,236 | 1,338,286 | 1,401,546 | 568,679 | 813,438 | 346,857 | 3.28x / 1.74x |
| server -> client | 4 KB | 473,229 | 415,979 | 324,442 | 369,165 | 138,259 | 186,096 | 117,954 | 3.88x / 1.77x |
| server -> client | 8 KB | 222,912 | 188,523 | 119,796 | 184,855 | 75,857 | 94,098 | 63,796 | 3.55x / 1.79x |
| server -> client | 16 KB | 109,512 | 90,229 | 27,163 | 88,747 | 45,585 | 48,863 | 34,275 | 2.47x / 1.63x |
| server -> client | 32 KB | 53,586 | 42,640 | 16,197 | 46,697 | 19,231 | 25,106 | 11,683 | 3.26x / 1.68x |
| client -> server | int | 4,097,951 | 3,833,126 | 3,653,885 | 3,491,674 | 2,243,668 | 2,187,850 | 1,538,155 | 1.68x / 1.49x |
| client -> server | 1 KB | 1,219,697 | 1,367,622 | 1,328,791 | 861,802 | 374,616 | 315,729 | 199,113 | 3.02x / 2.73x |
| client -> server | 4 KB | 321,447 | 374,682 | 308,572 | 216,155 | 95,553 | 81,070 | 94,247 | 3.36x / 2.67x |
| client -> server | 8 KB | 167,626 | 164,655 | 117,140 | 99,362 | 47,953 | 41,166 | 85,298 | 3.50x / 2.41x |
| client -> server | 16 KB | 82,551 | 70,502 | 24,942 | 38,631 | 24,228 | 20,728 | 20,939 | 3.31x / 1.86x |
| client -> server | 32 KB | 57,111 | 52,427 | 14,734 | 24,063 | 12,203 | 10,330 | 9,076 | 4.18x / 2.32x |


Across the five machines WebSocketLite leads SignalR MessagePack in all 60 plain cells and all 60 TLS cells (1.64-6.10x plain, 1.44-2.87x with TLS), and in all 120 compressed cells, zstd against permessage-deflate (1.31-11.1x); per int item it uses 0.52-0.93 µs of CPU (both sides together) against 2.67-3.97 µs for SignalR MessagePack. Large items are paced by bytes: with items over 2 KB a stream keeps about 512 KB unacknowledged instead of 256 items, so a plain client-to-server stream of 32 KB items runs at 43,000-73,500 items/s on every machine (2.3-5.2x SignalR MessagePack) without filling the 4 MB socket send buffer.

WSL only: with zstd on, a stream of text blocks is bound by the codec, which runs in the link's send loop: 8 KB items at 98,000-151,000 per second, the same with or without WSL encryption on every machine but E (77,000 with encryption against 98,000 without, client to server, while E's other work ran), so encryption adds nothing measurable on top of compression.

**Calls next to a stream.** Interleaving orders frames before they reach the socket, but a running stream keeps about 512 KB in the socket buffers, and a call queued behind those bytes waits for them; on a lossy network it also waits for the stream's retransmits. So a client link carries streams on a WebSocket of its own by default (`RpcOptions.StreamLink`, on the listen port unless `StreamPort` names another; see 4.2). `--suite stream` measures it: 4 callers make 64-byte echo calls back to back on their own channels while a stream of 16 KB blocks runs flat out on another channel of the same connection; SignalR runs both on its hub connection. Median of the five machines, TLS off:

| Stream direction | Setup | Calls/s | p50 µs | p99 µs | Stream MB/s |
|---|---|--:|--:|--:|--:|
| server -> client | WebSocketLite | 57,862 | 59 | 187 | 1,679 |
| server -> client | WebSocketLite, stream link off | 22,270 | 108 | 312 | 1,000 |
| server -> client | SignalR MessagePack | 4,160 | 231 | 14,770 | 409 |
| client -> server | WebSocketLite | 77,845 | 48 | 86 | 1,291 |
| client -> server | WebSocketLite, stream link off | 23,813 | 102 | 417 | 644 |
| client -> server | SignalR MessagePack | 2,232 | 1,534 | 14,821 | 338 |

On every machine and in every TLS and compression setting the calls run at 4.2-105x SignalR's rate (10-45x plain, the most with the stream going up) with a p99 3-284 times lower, while WebSocketLite's stream moves 2.0-5.8x SignalR's bytes. Against WebSocketLite with the stream on the calls' socket, the separate link gives the calls 2.4-4.3x the rate and a p99 1.4-6.3 times lower, and the stream runs faster too (1.1-2.7x). Calls per second with the stream link on, plain, down / up: A 76,556 / 97,899, B 120,856 / 127,232, C 57,862 / 77,845, D 53,806 / 74,156, E 50,029 / 65,809. The test suite's part 7 (`DedicatedStreamLinkPerformanceTests`) runs the same setup through a network emulator: with 1% loss on a WAN path a call's p50 drops from 450 ms to 31 ms, with 2% loss and 50 ms delay from 1.4 s to 62 ms. The raw cells are `stream-calls.csv` in each machine folder.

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
| 1 | 64 B | 1.81M / 1.08M (1.54x) | 1.62M / 1.05M (1.58x) | 2.67M / 1.12M (2.45x) | 377k / 173k (2.10x) |
| 1 | 1 KB | 998k / 931k (1.07x) | 993k / 827k (1.25x) | 1.31M / 913k (1.46x) | 321k / 180k (1.66x) |
| 1 | 16 KB | 79k / 74k (1.06x) | 77k / 71k (1.11x) | 89k / 74k (1.24x) | 23k / 13k (1.69x) |
| 10 | 64 B | 1.88M / 1.05M (1.78x) | 1.32M / 1.11M (1.19x) | 2.72M / 3.81M (1.03x) | 1.73M / 924k (2.33x) |
| 10 | 1 KB | 3.80M / 926k (3.61x) | 1.22M / 998k (1.22x) | 3.94M / 2.85M (1.38x) | 1.28M / 784k (2.39x) |
| 10 | 16 KB | 350k / 213k (1.68x) | 329k / 218k (1.62x) | 303k / 258k (1.22x) | 172k / 150k (1.15x) |
| 100 | 64 B | 3.90M / 1.14M (2.65x) | 3.22M / 1.48M (1.33x) | 4.89M / 6.29M (1.10x) | 4.57M / 2.41M (1.71x) |
| 100 | 1 KB | 2.66M / 1.15M (1.88x) | 2.61M / 1.18M (1.54x) | 2.26M / 3.98M (0.69x) [A 0.54x, B 0.69x, C 0.52x, D 1.03x, E 0.69x] | 2.79M / 2.06M (1.36x) |
| 100 | 16 KB | 314k / 213k (1.41x) | 318k / 233k (1.32x) | 215k / 208k (0.99x) [A 0.99x, B 1.05x, C 1.00x, D 0.92x, E 0.87x] | 274k / 222k (1.21x) |


With TLS on both sides (WebSocketLite with TLS against SignalR MessagePack with TLS), msg/s ratio, the median of each machine's ratio:

| Clients | Size | One-way per channel | Group | Stream | Two-way |
|--:|--:|--:|--:|--:|--:|
| 1 | 64 B | 1.49x | 2.45x | 2.06x | 1.26x |
| 1 | 1 KB | 1.48x | 1.72x | 1.64x | 1.42x |
| 1 | 16 KB | 1.64x | 1.67x | 1.70x | 1.05x |
| 10 | 64 B | 4.95x | 2.13x | 0.71x | 2.25x |
| 10 | 1 KB | 3.96x | 2.93x | 1.20x | 2.03x |
| 10 | 16 KB | 1.80x | 1.79x | 1.19x | 1.29x |
| 100 | 64 B | 3.06x | 1.54x | 0.63x | 1.63x |
| 100 | 1 KB | 3.10x | 2.33x | 0.99x | 1.36x |
| 100 | 16 KB | 1.47x | 1.47x | 0.94x | 1.42x |


**Streams to one client** keep up with one-way calls on the same link: 16 KB items reach 74,000-133,000 items/s (1.2-1.7x SignalR, 1.6-1.7x with TLS) against 58,000-125,000 for one-way calls, and 1 KB items 1.4-1.7x SignalR on every machine. With 10 clients 16 KB streams run at 1.2-1.6x, with 100 clients at 0.87-1.05x.

**One die against two.** Push is where the machines differ most. The same cell, 64-byte one-way calls per channel to 10 clients, TLS off, in the full run (all logical CPUs) and in the two passes `--suite all` adds on machines with 32 or more logical CPUs, the push suite pinned to half of them: first on one die (the first 16 CPUs, `push-1die`), then 8 on each die (`push-2dies`). D and E have one die and 16 logical CPUs; their full runs are the comparison:

| Machine | Run | WebSocketLite msg/s | SignalR msg/s | WSL server CPU µs/msg | SignalR server CPU µs/msg |
|---|---|--:|--:|--:|--:|
| A: 9950X | all 32 CPUs, two dies | 1.88M | 1.05M | 6.74 | 15.86 |
| A: 9950X | 16 CPUs, one die | 9.53M | 2.91M | 0.74 | 3.56 |
| A: 9950X | 16 CPUs, two dies | 5.66M | 2.21M | 1.47 | 4.45 |
| B: 9950X | all 32 CPUs, two dies | 1.64M | 1.00M | 8.33 | 14.45 |
| B: 9950X | 16 CPUs, one die | 10.60M | 2.47M | 0.77 | 3.44 |
| B: 9950X | 16 CPUs, two dies | 4.65M | 1.36M | 2.01 | 7.14 |
| C: 7940HX | all 32 CPUs, two dies | 1.29M | 1.00M | 8.40 | 17.68 |
| C: 7940HX | 16 CPUs, one die | 8.21M | 2.38M | 0.91 | 4.43 |
| C: 7940HX | 16 CPUs, two dies | 4.29M | 1.73M | 1.99 | 6.34 |
| D: 7940HS | all 16 CPUs, one die | 7.41M | 2.00M | 0.98 | 5.41 |
| E: 7940HS | all 16 CPUs, one die | 5.95M | 1.62M | 1.01 | 6.26 |

On one die the 16-core desktops are the fastest machines of the five: A and B deliver 9.5-10.6 million messages per second at about 0.75 µs of server CPU each, 1.3-1.8x D and E. The same 16 CPUs spread over two dies deliver about half as much at 2-2.6x the CPU, and all 32 CPUs a fifth to a sixth as much at 9-11x the CPU. SignalR shows the same pattern, less steeply (2.91M on one die, 2.21M spread, 1.05M on all CPUs on A). The cost is cache lines moving between the dies and threads waking each other across them: the server's sender, each link's send loop and the client's receive loops hand messages along through shared queues, and with all 32 CPUs the thread pool runs the 10 links' loops on both dies. Two-way calls, which wait for each answer, lose less (A: 2.54M on one die, 979k on all CPUs). On a two-die server, an affinity mask that keeps the process on one die (Task Manager, `start /affinity`, or `DOTNET_PROCESSOR_COUNT` with an affinity mask) delivers the most for push-heavy work; it is the first open item.

Across the full runs SignalR MessagePack is ahead in 16 of 180 plain cells (WebSocketLite plain against SignalR plain) and 19 of 180 TLS cells, mostly streams to 10 and 100 clients on A, B and C (21 of the 35; the rest six group cells, four streams on D and E, two two-way cells and two one-way cells). With compression (zstd against permessage-deflate) it is ahead in 24 of 180 and, with TLS, 20 of 180 cells, mostly one 1 KB message to one client at a time, where zstd costs more CPU than deflate. On D and E WebSocketLite leads with 64-byte and 1 KB messages to 10 and 100 clients by 1.7-3.7x for one-way calls, 1.2-2.1x for groups, 0.7-2.0x for streams, 1.3-2.0x for two-way calls.

Server CPU per delivered 64-byte message at 100 clients (TLS off), machine A against machine D:

| Method | WebSocketLite, A | SignalR, A | WebSocketLite, D | SignalR, D |
|---|--:|--:|--:|--:|
| One-way per channel | 12.93 µs | 22.20 µs | 1.08 µs | 4.38 µs |
| Group | 16.52 µs | 18.83 µs | 1.25 µs | 2.13 µs |
| Stream | 5.43 µs | 6.31 µs | 0.78 µs | 0.69 µs |
| Two-way | 3.36 µs | 6.08 µs | 2.09 µs | 3.74 µs |

With zstd + encryption a stream of 1 KB items to 100 clients carries 5.8M msg/s against 2.8M for one-way calls on the same link (machine A): compression and encryption run once per frame of packed items. Fan-out latency is close for both frameworks (medians of the five machines; one way, per channel, to a group or as a stream): about 65-73 µs to one client (SignalR 76-80 µs), 280-340 µs to 100 for 64 B and 1 KB (SignalR 263-338 µs), 0.53 ms for 16 KB to 100 clients (SignalR 0.62 ms).

What this means:
- **Streams carry the most with small items:** 1.2-1.6x one-way calls with ticks, 2.6-3x with compression and encryption. The sender packs the items that are ready into one frame, so one frame header, compression pass and encryption tag cover several items. Across processes a stream to one client now keeps up with one-way calls at every size; to 10 and 100 clients on two-die machines it can trail them (the first open item).
- **Groups and one-way calls are close in throughput:** per-link work dominates (envelope, compression, encryption, the socket, and the client's receive). A group still serializes once instead of once per member, allocates nothing per member on the server (150 against 205 B per delivered tick), and costs less CPU at 100 clients. The saving grows with the cost of serializing the message. A group is also the only one of the four that needs no loop over channels, follows clients across reconnects, and spans a mesh.
- **Two-way calls cost 2-8x** in throughput in one process and add an answer per message. Use them only when the server needs the answer. Against SignalR's client results WebSocketLite leads on every machine at 100 clients (1.3-1.9x for 64 B and 1 KB), and by 2.3-4.7x with 10 clients on the two-die machines.
- **Against SignalR** the largest lead is in one-way calls per connection (1.27-4.34x with 10 or 100 clients on machine A; 1.7-3.7x for 64 B and 1 KB on D and E): SignalR's `Clients.Client(id).SendAsync` costs more per call than its `Clients.All`, while WebSocketLite's per-channel call is as cheap as its group send.
- **Latency is the same** for one-way calls, groups and streams at a given load (tens of µs to one client or ten, about 250 µs to fan out to 100 clients from one process). Streams have the tightest p99.

So: push market data with groups (one serialization, membership kept across reconnects, mesh-wide). Use a stream per subscriber for per-client feeds that must not lose items or that need backpressure (execution reports with a sequence number, history, exports). Use two-way calls only when the server needs an answer.

---

## 28. Queues compared with RabbitMQ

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

### 28.1 Measured

`--suite queue` (part of `--suite all`) measures durable queues (section 6) in the benchmark server process against a RabbitMQ broker on the same machine: WebSocketLite with `Flush`, `Write` and `None` next to RabbitMQ persistent (a durable classic queue with persistent messages, confirmed once written to disk, like `Flush`) and transient (the same kind of queue with non-persistent messages, kept in memory; RabbitMQ 4 refuses non-durable shared queues). Per message size (64 B, 1 KB, 64 KB): confirmed publishes with 256 in flight and nobody consuming, draining a stored backlog with 1 and 4 consumers, publishing and consuming at once with 1 and 4 consumers, and one message in flight for the publish-to-delivery latency. Every producer and consumer has its own connection; consumers acknowledge each message with prefetch 128; RabbitMQ is driven by RabbitMQ.Client 7 with tracked publisher confirms. With Docker the whole suite runs in Linux containers: `rabbitmq:4` in one, the WebSocketLite benchmark server in a second, the benchmark client in a third, on one Docker network, so the client reaches both brokers the same way and both run on the same kernel and disk; nothing is installed on the machine and the containers are removed afterwards. Without Docker it runs on the machine against `WSL_RABBITMQ` or a broker on localhost:5672, or with the WebSocketLite rows only, and the report says why. The RabbitMQ broker's own CPU is not measured. A feature comparison is in section 28.

D and E ran the suite in Docker, so they have RabbitMQ rows, and their WebSocketLite queues ran in Linux containers too (E's Docker engine failed during the full run, so its queue part was run again with `--cells` once the engine answered). A, B and C have no Docker and ran the WebSocketLite rows on Windows: the benchmark server on the machine, its journal on the machine's NTFS disk. Machines D and E in Docker, the average of the two, messages per second:

| Cell | WSL `Flush` | RabbitMQ persistent | WSL `Write` | WSL `None` | RabbitMQ transient |
|---|--:|--:|--:|--:|--:|
| Publish 64 B, 256 in flight | 106,239 | 62,329 | 585,574 | 605,790 | 41,502 |
| Publish 1 KB, 256 in flight | 68,692 | 47,934 | 295,199 | 342,238 | 46,266 |
| Publish 64 KB, 256 in flight | 5,727 | 6,753 | 10,987 | 13,127 | 8,196 |
| Drain 64 B, 1 consumer | 348,312 | 38,966 | 401,838 | 406,632 | 37,547 |
| Drain 64 B, 4 consumers | 1,280,396 | 83,628 | 1,331,179 | 1,424,207 | 74,486 |
| Drain 1 KB, 4 consumers | 516,076 | 56,987 | 614,361 | 954,418 | 55,898 |
| Drain 64 KB, 4 consumers | 22,516 | 23,296 | 22,289 | 27,505 | 24,199 |
| Publish and consume 64 B, 1 consumer | 277,673 | 37,609 | 392,896 | 386,501 | 30,611 |
| Publish and consume 1 KB, 4 consumers | 166,792 | 30,497 | 188,346 | 273,703 | 45,093 |
| One 64 B message in flight (p50) | 1,827 (275) | 1,172 (461) | 3,712 (258) | 4,233 (237) | 3,544 (283) |

With fsync on both sides WebSocketLite confirms 1.4-1.5x RabbitMQ's publishes of 64 B and 1 KB messages on D (1.5-2.0x on E), drains 7-14x as many (8-18x on E) and, publishing and consuming at once, moves 5.4-8.7x as many on both. At 64 KB the disk and the copies decide: on D the two are within 15% for publishing and draining and WebSocketLite leads 1.5-1.9x with both at once; on E WebSocketLite's `Flush` falls to 347-720 messages/s with both at once against RabbitMQ's 2,639-4,534 (the second open item). A message in flight end to end takes 249 µs with an fsync against 404 µs on D, and 300 µs against 519 µs on E.

On Windows, 64-byte messages, WebSocketLite only, messages per second:

| Machine | `Flush` publish | `Flush` publish and consume, 1 consumer | `Flush` one in flight, p50 | `Write` publish | `Write` drain, 4 consumers | `None` publish |
|---|--:|--:|--:|--:|--:|--:|
| A | 65,977 | 23,529 | 671 µs | 1,714,693 | 6,544,096 | 1,880,135 |
| B | 38,539 | 4,477 | 1,919 µs | 1,898,133 | 5,204,186 | 2,152,226 |
| C | 19,725 | 2,028 | 1,973 µs | 1,340,831 | 4,292,693 | 1,501,601 |

`Write` and `None` run at 1.3-2.2 million publishes and 4.3-6.5 million deliveries per second on Windows, several times what the same queues reach inside Docker's VM. `Flush` on Windows is bound by FlushFileBuffers, which costs 0.7-2 ms per call on these disks against about 0.25 ms in the Linux VM, and with publishers and consumers at once it falls much further than the fsync alone explains (the second open item).

Draining is where the gap is largest: a WebSocketLite consumer gets batches of up to 256 messages pushed down its link, and a Flush queue confirms a publish whose messages were all acknowledged before its flush without waiting for the disk, as RabbitMQ does. One message in flight costs one fsync either way.

### 28.2 Queues on one link with several sockets

The rows above give every producer and consumer a connection of its own, as RabbitMQ's clients have. Between two servers the producers and consumers of a service more likely share one link, and that link can run on several sockets (section 4.3). The queue suite's last rows (21.1.6 run, all five machines) do that: every producer and consumer of a cell on one client whose link has 2 or 4 call sockets and 4 stream links, each on its own queue channel. Queues do not use the stream links; their channels spread over the call sockets. These rows compare WebSocketLite with WebSocketLite, so they stay out of the RabbitMQ comparison. The regular row and the 4-4 row in messages per second, the median of the five machines, then each machine's one-link rows against its regular ones, the median with the range:

| Cell | Durability | A connection each | One link 4-4 | One link 2-4, gain | One link 4-4, gain |
|---|---|--:|--:|--:|--:|
| Publish 64 B, 256 in flight | `Flush` | 26,970 | 58,669 | 1.20x (1.07-3.68) | 1.06x (0.66-3.59) |
| Publish 1 KB, 256 in flight | `Flush` | 22,166 | 47,948 | 1.06x (0.99-18.41) | 0.96x (0.69-18.73) |
| Drain 64 B, 4 consumers | `Flush` | 1,901,383 | 4,286,170 | 1.66x (0.85-3.02) | 1.35x (0.83-3.47) |
| Publish and consume 64 B, 1 consumer | `Flush` | 12,472 | 52,416 | 2.88x (1.02-8.81) | 2.82x (1.01-6.98) |
| Publish and consume 1 KB, 1 consumer | `Flush` | 18,464 | 32,874 | 2.66x (0.97-6.20) | 1.88x (0.95-6.10) |
| Publish and consume 1 KB, 4 consumers | `Flush` | 21,001 | 36,661 | 1.48x (1.03-8.04) | 1.50x (1.05-8.06) |
| Publish 1 KB, 256 in flight | `None` | 404,994 | 656,964 | 1.12x (1.02-1.92) | 1.13x (1.00-1.90) |
| Drain 1 KB, 1 consumer | `None` | 699,661 | 705,600 | 0.99x (0.93-1.02) | 0.99x (0.96-1.05) |
| Drain 1 KB, 4 consumers | `None` | 2,142,680 | 1,060,824 | 0.74x (0.49-1.01) | 0.62x (0.49-0.88) |
| Drain 64 KB, 4 consumers | `None` | 26,164 | 18,454 | 0.41x (0.37-1.50) | 0.71x (0.50-1.51) |
| Publish and consume 1 KB, 1 consumer | `None` | 639,137 | 617,009 | 0.82x (0.60-1.14) | 0.98x (0.96-1.15) |
| Publish and consume 1 KB, 4 consumers | `None` | 491,275 | 443,659 | 1.03x (0.99-1.27) | 1.11x (0.74-1.32) |
| One 64 B message in flight | `None` | 15,977 | 16,080 | 1.01x (0.95-1.04) | 0.94x (0.85-1.01) |

For `None`, publishing, draining with one consumer and a message in flight run as on a connection each (0.94-1.01x), 1 KB publishes 12-13% faster, and publishing and consuming 1 KB with one consumer 18% slower on 2-4 and as fast on 4-4. Two things change more. Four consumers draining a backlog get less (0.41-0.74x the regular rows), most with 2 call sockets: on separate connections each consumer has a socket and three loops of its own, on one link they share 2 or 4. And `Flush` with publishers and consumers at once runs 1.5-2.9x faster: the consumer's acknowledgements and the publisher's batches reach the server on one link, and more of them share each group commit (the second open item). `Flush` cells swing from run to run, on E's Docker disk most of all (E's regular 1 KB `Flush` publish ran at 3,995 messages/s in this run against 59,107 in the first), which is where the widest ranges come from.

---

## 29. Compared with WCF

WCF is where many .NET services still run: .NET Framework 4.8 services with `[ServiceContract]` interfaces over net.tcp, named pipes or HTTP. WebSocketLite covers the same ground for .NET 10 and 11, with the contract still a C# interface, so a WCF service maps onto it method by method. The two differ in how they use a connection: WCF runs one call at a time per channel and scales by opening more channels; WebSocketLite runs every call, callback and stream of a client on one link.

| Aspect | WebSocketLite | WCF |
|---|---|---|
| Runtime | .NET 10 and 11, Windows, Linux, macOS, Blazor WebAssembly | Servers on .NET Framework 4.8 (Windows); clients also on .NET through the `System.ServiceModel` packages; CoreWCF, a community port, hosts services on .NET |
| Contract | A C# interface; proxy and service base generated at compile time | `[ServiceContract]` interfaces; proxies from `ChannelFactory<T>` or generated with svcutil from WSDL |
| Serialization | Pluggable, binary: MemoryPack, MessagePack or your own | `DataContractSerializer` (binary XML on net.tcp, text XML on HTTP) or `XmlSerializer` |
| Calls back to the client | Either peer hosts services and calls the other, with return values, on the same link | Duplex callback contracts on net.tcp, named pipes and WSDualHttp |
| Concurrency per connection | Many channels and up to 256 two-way calls in flight per channel, large messages interleaved | One channel per connection; parallel calls need more channels (or `ConcurrencyMode.Multiple` on a shared one) |
| Streaming | `IAsyncEnumerable` / `ChannelReader` of typed items in both directions, flow control, resume after a dropped link; Blobs for bulk bytes | One `Stream` per message with `TransferMode.Streamed`; no typed item streams |
| Transports | WebSocket; Unix socket on the same machine and in-memory in the same process, both automatic | net.tcp, named pipes, HTTP (SOAP), MSMQ, UDP |
| Hosting | Own listener (Kestrel or HttpListener) or inside an ASP.NET Core app | IIS / WAS, a Windows service, or `ServiceHost` in any process |
| Reconnect | Automatic; channels, subscriptions, groups and streams restored | None: a faulted channel is recreated by app code; WS-ReliableMessaging for retries within a session |
| Security | TLS, or its own Curve25519 + AES-GCM / XChaCha20 encryption with an optional pre-shared key; per-channel auth tokens | Transport (TLS, Windows) or message security (WS-Security), Windows, certificate and user name credentials |
| Compression | Zstd, Brotli or LZ4 per message, levels per method | GZip or Deflate on the binary encoder (custom binding) |
| Server-to-server routing | Forwarding proxies; a mesh with networks, roles and call signs | `RoutingService`; WS-Discovery |
| Fan-out | Groups, serialized once per send | None built in: a loop over callback channels |
| Durable queues | `RpcQueue<T>` on any server | The MSMQ binding (Windows) |
| Interoperability | .NET peers only | SOAP and WSDL for clients in other languages |

**When WCF fits better:** clients in other languages that speak SOAP, MSMQ, WS-* security standards, or a service that must stay on .NET Framework. **When WebSocketLite fits better:** moving off .NET Framework, Linux and containers, Blazor clients, callbacks and streams on one connection, and reconnects that restore the session.

### 29.1 Measured

`--suite wcf` (part of `--suite all` on Windows) compares WebSocketLite with WCF on .NET Framework 4.8, the stack many .NET services still run on, in three patterns, each without and with TLS: calls (client to server, a `byte[]` each way), callbacks (the server calls the client, a `byte[]` each way; WCF through a duplex callback contract) and streaming (server to client; WCF's streamed transfer, a `Stream`). Client and server run in separate processes on the same machine; WCF runs in a .NET Framework 4.8 companion program (`WebSocketLite.Benchmark.Wcf`, built with the benchmark). WebSocketLite runs on the benchmark server (Kestrel) with every call, callback or stream in flight on one connection; WCF runs net.tcp and gets one channel (connection) per call, callback or stream in flight, its best case. With TLS both use the benchmark's localhost certificate and no client credential. These cells were run again after the full run with `--cells` (same machines, same evening, benchmark 21.1.5 with the 21.1.4 library) and merged into the run folders. The median of the five machines, calls or callbacks per second, streaming in MB/s:

| Pattern | Size | In flight | WSL | WCF net.tcp | WSL TLS | WCF net.tcp TLS |
|---|---|--:|--:|--:|--:|--:|
| Calls | 64 B | 1 | 20,476 | 11,109 | 17,973 | 8,149 |
| Calls | 64 B | 16 | 300,716 | 109,748 | 247,468 | 79,466 |
| Calls | 64 B | 128 | 1,019,376 | 184,218 | 858,039 | 155,341 |
| Calls | 1 KB | 1 | 21,100 | 11,636 | 16,981 | 8,238 |
| Calls | 1 KB | 16 | 227,323 | 107,273 | 176,335 | 77,331 |
| Calls | 1 KB | 128 | 776,189 | 185,909 | 573,340 | 146,672 |
| Calls | 16 KB | 1 | 15,062 | 8,048 | 12,158 | 4,717 |
| Calls | 16 KB | 16 | 69,764 | 71,466 | 42,497 | 44,780 |
| Calls | 16 KB | 128 | 67,188 | 102,226 | 43,215 | 55,292 |
| Callbacks | 64 B | 1 | 21,533 | 10,602 | 18,613 | 7,135 |
| Callbacks | 64 B | 16 | 291,549 | 100,158 | 253,715 | 71,562 |
| Callbacks | 64 B | 128 | 1,094,764 | 179,970 | 961,835 | 146,281 |
| Callbacks | 1 KB | 1 | 20,986 | 10,461 | 18,478 | 6,902 |
| Callbacks | 1 KB | 16 | 230,518 | 96,848 | 205,869 | 69,459 |
| Callbacks | 1 KB | 128 | 938,659 | 180,405 | 757,538 | 143,465 |
| Callbacks | 16 KB | 1 | 17,648 | 7,246 | 15,246 | 4,340 |
| Callbacks | 16 KB | 16 | 103,243 | 63,992 | 79,101 | 41,403 |
| Callbacks | 16 KB | 128 | 73,394 | 99,383 | 57,731 | 57,644 |
| Streaming, MB/s | 1 KB | 1 | 2,221 | 1,745 | 1,859 | 577 |
| Streaming, MB/s | 1 KB | 16 | 757 | 9,211 | 968 | 3,976 |
| Streaming, MB/s | 1 KB | 128 | 817 | 8,945 | 1,118 | 4,109 |
| Streaming, MB/s | 16 KB | 1 | 2,237 | 1,720 | 1,805 | 579 |
| Streaming, MB/s | 16 KB | 16 | 1,680 | 9,261 | 1,265 | 3,965 |
| Streaming, MB/s | 16 KB | 128 | 1,671 | 8,886 | 1,343 | 4,110 |

On each machine, 64 B and 1 KB with 16 or 128 in flight: calls at 1.2-6.6x WCF and 1.7-8.9x with TLS, callbacks at 1.7-7.6x and 2.0-8.6x with TLS; at 128 in flight the median 64-byte call takes 65-142 µs against 303-934 µs. One at a time WebSocketLite leads on every machine but B, where plain calls and callbacks run at 0.88-1.00x WCF (B had other work running); with TLS it leads everywhere, 1.3-2.7x. 16 KB one at a time: 1.4-1.9x plain, 1.7-3.6x with TLS. With 16 or 128 large calls in flight WCF catches up or leads: 16 KB calls at 0.61-1.10x (TLS 0.66-1.07x) and callbacks at 128 in flight at 0.44-1.67x, because WCF spreads them over 16 or 128 connections while WebSocketLite carries them on one (the third open item).

Streaming: one stream of 1 KB or 16 KB items moves 0.9-1.4x WCF's bytes plain and 1.4-3.3x with TLS. With 16 or 128 streams at once WCF moves 3-8 times the bytes: each WCF stream is a raw byte stream on its own connection, while WebSocketLite's streams share one stream link and deliver items with framing, credit and pacing; on that one connection 16 streams of 1 KB items deliver about a quarter of what one stream does (A: 698 MB/s against 2,682), the fourth open item. With 64-byte items the comparison does not hold: a WCF `Stream` has no item boundaries, so its rows count bytes (`wcf.md` lists them).

WebSocketLite against WCF on each machine, with TLS (the size, then the number in flight):

| Machine | Calls 64 B, 16 | Calls 1 KB, 128 | Calls 16 KB, 128 | Callbacks 1 KB, 128 | 1 stream, 16 KB | 16 streams, 16 KB |
|---|--:|--:|--:|--:|--:|--:|
| A: 9950X, 32 threads | 3.53x | 3.89x | 0.73x | 5.38x | 3.32x | 0.33x |
| B: 9950X, 32 threads | 2.07x | 3.47x | 0.93x | 4.70x | 1.74x | 0.24x |
| C: 7940HX, 32 threads | 3.17x | 3.91x | 0.78x | 5.28x | 3.12x | 0.30x |
| D: 7940HS, 16 threads | 2.34x | 5.55x | 0.74x | 8.06x | 2.29x | 0.35x |
| E: 7940HS, 16 threads | 2.20x | 5.96x | 0.88x | 7.26x | 2.91x | 0.36x |

### 29.2 Several sockets per link: WSL scaled

The rows of 29.1 keep WebSocketLite on one socket against WCF on as many connections as it has calls in flight. Between servers a WebSocketLite link can run on several sockets (section 4.3), so the suite's last block, WSL scaled, runs WebSocketLite on one connection whose link has 4 call sockets and 4 stream links (`--scaled-links` changes the counts), with a channel per call, callback or stream in flight, against the same WCF rows. It is a configuration for server-to-server traffic, not the default, so it is shown here on its own and not counted in 29.1. 21.1.6 run, all five machines: the median against WCF and against WebSocketLite on one socket (same run), with the range over the machines:

| Pattern | Size | In flight | vs WCF | vs WCF, TLS | vs one socket | vs one socket, TLS |
|---|---|--:|--:|--:|--:|--:|
| Calls | 64 B | 16 | 1.71x (1.06-2.14) | 2.21x (2.06-2.40) | 0.78x (0.75-0.95) | 0.90x (0.84-1.36) |
| Calls | 64 B | 128 | 5.83x (5.47-12.25) | 6.70x (6.10-13.79) | 1.20x (0.92-1.64) | 1.27x (1.01-1.57) |
| Calls | 1 KB | 16 | 1.64x (0.93-1.74) | 1.91x (1.84-1.98) | 0.99x (0.92-1.04) | 1.09x (0.92-1.49) |
| Calls | 1 KB | 128 | 4.56x (3.74-7.75) | 4.31x (4.19-8.38) | 1.24x (0.73-1.35) | 1.33x (1.03-1.51) |
| Calls | 16 KB | 16 | 1.66x (1.56-1.70) | 1.68x (1.56-2.08) | 1.98x (1.40-2.12) | 2.23x (1.75-2.66) |
| Calls | 16 KB | 128 | 1.69x (1.24-2.52) | 2.07x (1.27-2.38) | 2.01x (1.78-2.79) | 2.60x (2.25-2.90) |
| Callbacks | 64 B | 16 | 2.03x (1.99-2.12) | 2.41x (2.14-2.56) | 0.89x (0.82-1.50) | 0.87x (0.78-1.29) |
| Callbacks | 64 B | 128 | 6.03x (5.46-10.94) | 6.49x (5.54-13.79) | 1.24x (0.83-1.57) | 1.18x (0.90-1.53) |
| Callbacks | 1 KB | 16 | 1.88x (1.76-2.11) | 2.28x (2.16-2.55) | 0.90x (0.77-1.39) | 1.00x (0.85-1.39) |
| Callbacks | 1 KB | 128 | 5.34x (4.83-9.40) | 5.66x (4.92-11.14) | 1.26x (0.83-1.60) | 1.27x (0.79-1.42) |
| Callbacks | 16 KB | 16 | 2.60x (2.34-3.08) | 3.05x (2.87-3.45) | 1.79x (1.22-2.09) | 1.64x (1.28-2.44) |
| Callbacks | 16 KB | 128 | 3.54x (2.21-3.79) | 3.74x (2.96-4.95) | 2.63x (2.47-4.52) | 2.65x (1.91-3.30) |
| Streams | 64 B | 16 | n/a | n/a | 2.40x (1.91-3.37) | 2.95x (2.02-3.33) |
| Streams | 64 B | 128 | n/a | n/a | 3.35x (2.05-3.66) | 3.50x (2.28-3.82) |
| Streams | 1 KB | 16 | 0.51x (0.50-0.61) | 0.95x (0.60-1.17) | 6.22x (3.08-9.27) | 4.69x (3.49-6.44) |
| Streams | 1 KB | 128 | 0.53x (0.41-0.57) | 0.85x (0.57-1.10) | 5.83x (3.59-7.19) | 3.85x (2.14-5.28) |
| Streams | 16 KB | 16 | 0.54x (0.49-0.65) | 1.06x (0.67-1.14) | 3.15x (2.42-4.07) | 3.27x (2.52-3.37) |
| Streams | 16 KB | 128 | 0.51x (0.45-0.61) | 0.96x (0.63-1.10) | 3.30x (1.87-3.79) | 3.03x (2.55-3.38) |

The cells WCF led on one socket now lead on every machine: 16 KB calls at 1.24-2.52x WCF and 16 KB callbacks at 2.21-4.95x, with or without TLS, 1.6-2.7x what one socket carries. Small messages with 128 in flight gain 1.2-1.3x over one socket and lead WCF 4.3-6.7x (median). With 16 small messages in flight one socket is not the limit, and spreading them costs a little (0.78-1.09x). Streams of 1 KB and 16 KB items move 3.0-6.2x what they move on one stream link: about WCF's bytes with TLS (0.85-1.06x, median) and half of them plain (0.51-0.54x), where a WCF stream is a raw byte stream on a connection of its own and WebSocketLite frames, credits and paces typed items. 64-byte streams do not compare with WCF, whose rows count bytes (29.1).

---

## 30. Other benchmarks

WebSocketLite on its own: transports and forwarding, large payloads, serializers, and several sockets per link.

### 30.1 Transports and forwarding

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

### 30.2 Large payloads

Test suite part 4 (machine E), one 100 MB incompressible call, median of 6. This cell swings up to 2x from run to run (the GC and the socket buffers dominate), so read it as orders of magnitude: plain WebSocket 231 ms serialized and 383 ms as a Blob in this run (the best of 6: 209 / 162 ms); XChaCha20 link 604 ms serialized against 266 ms as a Blob (each piece encrypted on its own, in parallel with the socket); Unix socket 103 ms serialized against 22 ms as a Blob; other process: WebSocket with AES-GCM 387 / 267 ms, XChaCha20 627 / 253 ms, Unix socket 56 / 28 ms. Browser numbers are in [13.4](#114-measured-100-mb-localhost).

### 30.3 Serializers

Messages are serialized through per-link codec tables indexed by type id (`RpcSerializer`, `RpcCodecTable`), so finding a message's codec costs an array index, not a dictionary lookup. MessagePack, the other serializer package, matches MemoryPack end to end on small messages (0.95-1.08x for ints, byte arrays, strings and single DTOs) and falls to 0.74-0.84x on lists of 137-547 DTOs, where MemoryPack's raw speed (up to 1.8x) shows; MessagePack's messages are about 20% smaller (the serializer study in the test suite's report, `SerializerPerformanceTests`).

### 30.4 Several sockets per link

`--suite links` (part of `--suite all` from 21.1.6) runs calls and streams over one link with 1, 2, 4, 8 and 16 sockets: `CallLinks` for calls, `StreamLinks` for streams (section 4.3), each plain, with WebSocketLite encryption and with TLS, 64 calls or streams in flight, each on its own channel, client and server in two processes. 21.1.6 run, five machines: calls or items per second on one socket, then the gain over one socket, both the median of the five machines with the range:

| Pattern | Size | 1 socket | 2 | 4 | 8 | 16 |
|---|---|--:|--:|--:|--:|--:|
| Calls, plain | 64 B | 580,847 | 1.37x (1.25-1.48) | 1.20x (1.02-1.57) | 1.11x (0.71-1.38) | 0.92x (0.48-1.17) |
| Calls, plain | 1 KB | 535,363 | 1.14x (1.10-1.19) | 1.20x (0.83-1.40) | 1.03x (0.71-1.19) | 0.82x (0.44-0.93) |
| Calls, plain | 16 KB | 68,288 | 1.66x (1.63-1.81) | 2.07x (1.64-2.84) | 2.12x (1.45-3.26) | 2.19x (1.74-2.79) |
| Calls, plain | 64 KB | 5,138 | 3.64x (3.37-4.00) | 7.77x (4.04-9.33) | 7.57x (3.76-10.22) | 6.83x (3.86-7.81) |
| Calls, plain | 256 KB | 1,643 | 2.00x (1.75-2.68) | 2.42x (2.24-3.39) | 2.79x (2.12-3.13) | 2.75x (1.81-3.35) |
| Calls, WSL encryption | 64 B | 430,882 | 1.41x (1.39-1.56) | 1.92x (1.30-1.97) | 1.44x (1.03-2.04) | 1.10x (0.68-1.63) |
| Calls, WSL encryption | 1 KB | 429,034 | 1.12x (1.07-1.35) | 1.43x (0.92-1.58) | 1.09x (0.89-1.52) | 0.89x (0.63-1.09) |
| Calls, WSL encryption | 16 KB | 56,911 | 1.73x (1.64-1.99) | 2.43x (1.77-2.85) | 2.49x (1.57-3.00) | 2.43x (1.98-2.70) |
| Calls, WSL encryption | 64 KB | 6,290 | 3.57x (1.97-4.81) | 5.69x (4.00-7.63) | 5.26x (3.53-8.90) | 4.64x (3.68-6.67) |
| Calls, WSL encryption | 256 KB | 1,847 | 1.93x (1.74-2.10) | 2.54x (2.01-3.06) | 2.45x (1.93-2.78) | 2.39x (1.73-2.76) |
| Calls, TLS | 64 B | 582,897 | 1.21x (1.15-1.23) | 1.25x (0.92-1.36) | 0.93x (0.66-1.38) | 0.73x (0.44-0.97) |
| Calls, TLS | 1 KB | 399,810 | 1.17x (1.16-1.29) | 1.38x (1.06-1.46) | 1.12x (0.86-1.32) | 0.92x (0.61-0.94) |
| Calls, TLS | 16 KB | 33,692 | 1.75x (1.66-1.82) | 2.71x (2.07-2.92) | 2.92x (1.86-3.53) | 2.86x (2.41-3.20) |
| Calls, TLS | 64 KB | 6,597 | 1.72x (1.66-2.15) | 3.39x (2.94-4.43) | 3.76x (3.37-4.72) | 3.81x (3.15-4.01) |
| Calls, TLS | 256 KB | 2,312 | 1.43x (1.36-1.88) | 1.97x (1.86-2.69) | 2.01x (1.86-2.61) | 1.91x (1.69-2.31) |
| Streams, plain | 64 B | 9,116,046 | 1.78x (1.66-1.81) | 3.63x (2.44-3.90) | 5.08x (3.53-5.88) | 4.40x (3.54-7.35) |
| Streams, plain | 1 KB | 967,475 | 1.92x (1.81-3.14) | 4.19x (3.54-6.37) | 5.47x (3.69-7.10) | 4.12x (3.55-6.44) |
| Streams, plain | 16 KB | 89,580 | 1.84x (1.66-1.94) | 3.26x (2.01-3.68) | 3.25x (1.82-5.26) | 3.33x (1.81-3.93) |
| Streams, plain | 64 KB | 22,783 | 1.95x (1.71-2.08) | 3.06x (2.31-3.31) | 2.55x (2.10-3.85) | 2.30x (1.95-2.94) |
| Streams, plain | 256 KB | 6,045 | 1.69x (1.41-2.99) | 2.37x (1.78-4.04) | 1.81x (1.80-4.38) | 1.79x (1.50-4.24) |
| Streams, WSL encryption | 64 B | 8,323,883 | 1.77x (1.71-1.93) | 3.66x (2.58-3.89) | 4.90x (3.34-5.91) | 4.02x (3.38-7.14) |
| Streams, WSL encryption | 1 KB | 745,330 | 1.98x (1.50-2.62) | 5.69x (2.42-7.03) | 7.72x (3.03-8.63) | 5.94x (2.94-8.66) |
| Streams, WSL encryption | 16 KB | 79,226 | 1.79x (1.33-2.04) | 3.39x (3.31-5.19) | 3.74x (3.06-7.06) | 3.65x (2.95-5.73) |
| Streams, WSL encryption | 64 KB | 19,492 | 1.97x (1.95-2.10) | 3.21x (2.85-3.38) | 2.85x (2.35-4.61) | 2.75x (2.12-3.32) |
| Streams, WSL encryption | 256 KB | 4,679 | 1.67x (1.56-1.99) | 2.51x (2.20-2.70) | 2.32x (2.06-2.72) | 2.01x (1.74-2.50) |
| Streams, TLS | 64 B | 7,348,819 | 1.83x (1.72-2.10) | 3.51x (2.58-3.99) | 3.66x (3.03-5.46) | 3.89x (3.54-7.17) |
| Streams, TLS | 1 KB | 945,003 | 1.85x (1.47-2.23) | 3.88x (2.97-4.19) | 4.58x (4.04-5.60) | 4.22x (3.86-5.32) |
| Streams, TLS | 16 KB | 76,742 | 1.76x (1.71-1.95) | 2.93x (2.64-3.44) | 3.25x (2.98-3.99) | 2.99x (2.87-3.69) |
| Streams, TLS | 64 KB | 20,453 | 1.76x (1.51-1.90) | 2.68x (2.43-3.39) | 2.75x (2.12-3.66) | 2.43x (2.13-3.12) |
| Streams, TLS | 256 KB | 2,945 | 1.85x (1.71-2.57) | 2.77x (2.62-4.19) | 3.27x (2.65-4.06) | 3.09x (2.56-3.59) |

Large calls gain the most: 64 KB calls run 5.3-7.8x faster on 4 or 8 sockets (3.4-3.8x with TLS, median), where one socket's loops queue them behind each other. Small calls gain 1.1-1.9x on 2 or 4 sockets, and on 16 sockets most machines run them slower than on one, A and C most of all (0.44-0.70x), whose two dies make the extra loops pay for crossing between them. Streams gain 2.5-7.7x from 4 or 8 stream links at every size up to 64 KB. B, with the slowest memory, carries the most on one socket at 64 KB and gains the least there, and its streams of 64-byte items keep gaining up to 16 stream links (7.1-7.4x).

---

## Licensing

**WebSocketLite is free for personal and educational use without prior approval.**

Free licenses for independent open-source projects are available upon request. Please obtain a signed license before using WebSocketLite in your project.

The free 60-day commercial evaluation starts when you first use WebSocketLite for evaluation. You may build and test prototypes in development and test environments only. Commercial production use and continued commercial evaluation after 60 days require a commercial license.

Redistribution requires express permission in a signed license.

To request an open-source project license or discuss commercial terms, email [websocketlite@outlook.com](mailto:websocketlite@outlook.com). See `LICENSE.txt` in each package for the full terms.
