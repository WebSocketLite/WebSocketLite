# WebSocketLite samples

Runnable samples for [WebSocketLite](https://github.com/WebSocketLite/WebSocketLite), a high-performance RPC framework for .NET over WebSockets. The guide and the SDK reference are at https://websocketlite.github.io/WebSocketLite/.

Each folder holds the projects of one sample (all of them are in `WebSocketLite.Samples.sln`). They use the WebSocketLite packages from NuGet.org, at the version set once in `Directory.Build.props` (`WebSocketLiteVersion`), so you need only the .NET 10 SDK. Run each project from its own folder with `dotnet run`, servers first. The first build after cloning (or after you change a contract) can fail once with WSL001 "Build again": the generator has written the `.g.cs` file next to the contract, and the second build uses it.

To build against packages that are not on NuGet.org yet (your own builds of a newer version), set `WslLocalPackages` to the folder that holds the `.nupkg` files: `dotnet build -p:WslLocalPackages=C:\path\to\packages`, or put it in a `local.props` next to `Directory.Build.props` (git-ignored; `Directory.Build.props` shows the file). Those builds restore into `.packages-local` here, never into the machine-wide package cache.

| Folder | Shows | Projects |
|---|---|---|
| [GettingStarted](GettingStarted) | The smallest thing to run: one service `IDemoService` (Authenticate, SendMessage with the server's Message to every client, GetUpperLowerCase, GetPrice, Sum and a Blob Upload), a console server, a console client and a Blazor client | `WebSocketLite.Examples.GettingStarted.Shared`, `.Server`, `.Client`, `.Blazor` |
| [TradingDesk](TradingDesk) | Everything in one app: up to three Blazor traders behind an HTTPS gateway, a hub, an orders node, a db node (SQLite: trader accounts and every execution), a market data node and three dealing desks (execution workers, one process starts all three) on a mesh. A login page (passwords hashed in the db, checked by the gateway, the token kept per tab), a floor chat docked on every page with pop-ups when traders sign in or out, calls (quotes), a server stream (prices), durable queues (orders: competing workers, retries, dead letters, TTL), FIX-style execution reports journaled per account and replayed from the last one seen after any restart, mesh groups (the tape, presence, chat, notices per user), peer to peer between apps (`@gateway/<name>` child agents), `RequireEncryption` and `RequireCompression` per method, TLS outside and plain links inside | `WebSocketLite.Examples.TradingDesk.Shared`, `.Hub`, `.Db`, `.Orders`, `.MarketData`, `.Desk`, `.Gateway` (ASP.NET, serves the app), `.App` (Blazor WebAssembly), `.Launcher` (starts them all) |

Loopback and Unix sockets are on by default, so an example uses them whenever both ends are in one process or on one machine; TradingDesk turns Unix sockets off (`TradingDesk.json`) so its hops are WebSockets.

The keys in the example appsettings.json files (PreSharedKey, TokenKey) are samples: generate your own for anything real (`Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))`).

## GettingStarted

```powershell
cd GettingStarted/WebSocketLite.Examples.GettingStarted.Server; dotnet run
cd GettingStarted/WebSocketLite.Examples.GettingStarted.Client; dotnet run
cd GettingStarted/WebSocketLite.Examples.GettingStarted.Blazor; dotnet run
```

Start the server first (it listens on ws://localhost:8080), then any number of console clients and browser tabs (http://localhost:5131). Sign in with any name and the password `demo` (`Authenticate` is `RequireEncryption`, so it is encrypted on the plain link). A line typed in the console, or sent from the page, goes to the server (`SendMessage`, one-way), which passes it to every client with one group send (`Message`); both methods are logged at `Information` (`[RpcMethod(LogLevel = LogLevel.Information)]`), so the server's console shows the chat. In the console client: `/sum 1 2 3`, `/price MSFT`, `/case Hello`, `/upload <file>`; the page has a button for each and a file picker (uploads up to 100 MB, the server's `MaxMessageSize`).

## TradingDesk

```powershell
dotnet dev-certs https --trust
cd TradingDesk/WebSocketLite.Examples.TradingDesk.Launcher; dotnet run
```

The launcher builds every node, starts them in this console in order (hub, db, orders, market data, the Desk program with its three desks, the gateway), each once the one before listens, prefixes every line with the node it came from and opens the gateway in the browser (`dotnet run -- --no-browser` skips that; `dotnet run -- --debug` turns on the WebSocketLite debug log in every node). Ctrl+C stops everything, and so does closing the window: every node watches the launcher. The nodes run in their own project folders, so the data is the same as when each is started on its own with `dotnet run` in its folder (start the hub first), for instance to restart one node while the others keep running.

Open https://localhost:7443 in up to three browser windows and sign in as different traders on the login page: `alice` / `alice-demo`, `bob` / `bob-demo`, `carol` / `carol-demo` (the db node adds them on first start, from `TradingDesk:Traders`). The full picture, with roles, networks, link types and boundaries, is in [TradingDesk/architecture.svg](TradingDesk/architecture.svg). Every process reads one file, `TradingDesk/TradingDesk.json` (one endpoint section per process), so the whole topology is in one place:

```
browser apps ──TLS──> Gateway (7443, mesh agent) ──plain──> Hub (9300) <──plain── MarketData (9302), desk1-3
                              ├──────────plain────────> Orders (9301): queues + execution journal on disk
                              └──────────plain────────> Db (9303): accounts + executions (SQLite)
```

- **Login.** `/login` signs in with an account and password. The gateway asks the db node (`IAccounts.Verify`, over its plain link: the method is `RequireEncryption`, so the password is encrypted there too), which checks a salted PBKDF2-SHA256 hash in SQLite, records the login and locks an account for a minute after five wrong passwords. The gateway answers with a signed token valid 8 hours; the app keeps it in sessionStorage, so a reload signs in again without the password and every tab can be another trader. Sign out closes the link.
- **Outside TLS, inside plain.** The apps reach the gateway over HTTPS (the ASP.NET development certificate); behind it every link is a plain WebSocket without TLS or link encryption, and compression is off. Per method: `SignIn`, `PlaceOrder` and the app-to-app `Whisper` are `RequireEncryption` (encrypted on the TLS hop as well), the instrument list and the execution report streams are `RequireCompression` (compressed on the plain hops too). The browser has no Brotli, so `Shared` references WebSocketLite.Zstd.
- **Calls and a server stream.** Prices come from the market data node (a simulated market that ticks four times a second) through the mesh route `@marketdata` (`ClientNetworks: market`): a quote is a call, the price ladder is an `IAsyncEnumerable<PriceTick>` stream.
- **Durable queue.** `PlaceOrder` publishes to the queue `orders` on the orders node (confirmed once on disk, TTL 10 minutes). The three dealing desks `desk1`, `desk2` and `desk3` (processes of their own, started by the `Desk` program) compete for it, two orders at a time each: desk *n* fills in *n* legs, each at a firm quote it asks the market data node for over a direct link, journals each fill on the orders node and then stores it in the db node's `executions` table (`ITradeStore.Save`, idempotent by execution id like the journal; the order is acknowledged after both); the tape and the reports name the desk that filled. An order over 1,000,000 is refused by every desk, three times, then goes to `orders.dead`, which the orders node turns into a Rejected report and a notice.
- **Execution reports that survive restarts.** Each fill is a FIX-style `ExecutionReport` with a per-account sequence number, appended to a journal (`Orders/storage/executions`) and fsynced; the execution id (order id and leg) keeps a redelivered order from being journaled twice. The app reads `Reports(afterSeq)` from the last number it showed: stop the orders node, the gateway or the browser and the stream reopens where it stopped. Reopen the app after closing it and the reports that came in meanwhile are marked "new while away" (the last number seen is kept in localStorage).
- **Groups.** The floor is the mesh group `floor`: the orders node puts every fill on the tape with one send from its own copy of the service, the gateway counts each trader's tabs from `Join` / `Leave` and `RpcGroup.Changed` and tells the floor when the first tab comes (signed in, or back after a lost link) and the last one goes (signed out, or lost the connection), chat goes to the group, and notices go to `Groups.User(name)` (every tab of one trader).
- **Chat on every page.** The floor channel belongs to the tab's session (`TraderFloor`, made by `TraderSession` after sign-in), not to a page: the layout docks the chat on the right of the desk and the account page alike, keeps the lines and an unread count while the dock is closed, and pops up sign-ins, sign-outs, private messages and notices wherever the trader is. Signing out calls `Leave` first, so the others see "signed out" at once rather than a lost link.
- **Peer to peer.** A signed-in app is the gateway's child agent `gateway/<name>`: another app sends it a private message through the route `@gateway/<name>`, relayed by the gateway.
- **The network split.** The orders node, the db node and the desks are only in the network `backend`, so no browser can route to them; the apps reach the orders queue, the journal and the accounts only through the gateway's own checks (tokens checked once per channel).
- **Configuration and logs.** `TradingDesk.json` holds only what differs from the library defaults: listen ports, mesh call signs, roles and networks, the queue declarations, `UseEncryption` on the gateway and Unix sockets off; the app's `wwwroot/appsettings.json` holds only where to dial. Start the launcher with `--debug` (or set `"WebSocketLite": "Debug"` under `Logging:LogLevel`, or the environment variable `TRADINGDESK_Logging__LogLevel__WebSocketLite=Debug` for one node) and every node logs each request and response it sends or receives, and each group message per member, with all its parameters: the service interfaces carry `StringFormatter` attributes (passwords and private messages masked, long texts cut, symbol lists and instrument lists shortened) and the message types (`Shared/Models`) print as one line, e.g. `VerifyRequest; Account: alice; Password: (***)` or `PlaceOrderResponse; Result: 30158044964 queued 01:14:05.003`.

Things to try: a wrong password (five in a row lock the account for a minute); stop the desks, place orders (they wait in the queue), restart the orders node, start the desks again and watch the fills arrive. Restart the gateway: the apps reconnect, join the floor again and their report streams resume. Stop one desk process while it holds orders: the other desks get them.

## License

The sample code is under the MIT License ([LICENSE.txt](LICENSE.txt)): use, copy and change it in your own projects. The WebSocketLite packages it references keep their own license, which ships in each package.
