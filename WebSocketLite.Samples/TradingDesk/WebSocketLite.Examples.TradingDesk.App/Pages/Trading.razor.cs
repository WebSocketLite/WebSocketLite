// Copyright (c) 2026 Kirill Prokopenko (websocketlite@outlook.com).
// Sample code under the MIT License: use, copy and change it freely, in any project.
// The WebSocketLite packages it uses have their own license. See LICENSE.txt.

using System.Globalization;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using WebSocketLite.Client;
using WebSocketLite.Examples.TradingDesk.Shared.Contracts;
using WebSocketLite.Examples.TradingDesk.Shared.Models;
using WebSocketLite.Shared;

namespace WebSocketLite.Examples.TradingDesk.App.Pages
{
    /// <summary>
    /// The trading page. Everything goes over the session's WebSocket to the gateway (TLS):
    /// <list type="bullet">
    /// <item>DeskProxy: PlaceOrder (an encrypted method), Reports (the FIX-style report stream, compressed);</item>
    /// <item>the session's floor (<see cref="TraderFloor"/>): the tape here, the chat in the layout's dock;</item>
    /// <item>MarketDataProxy at "@marketdata": instruments (compressed), quotes (calls), ticks (a stream), relayed through the mesh;</item>
    /// </list>
    /// </summary>
    public partial class Trading : IAsyncDisposable
    {
        /// <summary>localStorage access.</summary>
        [Inject] public IJSRuntime Js { get; set; } = null!;
        /// <summary>This tab's signed-in trader and link.</summary>
        [Inject] public TraderSession Session { get; set; } = null!;

        /// <summary>The link to the gateway (the session's).</summary>
        private RpcClient? _client;
        /// <summary>The session's floor (for the tape), while the page listens to it.</summary>
        private TraderFloor? _floor;
        /// <summary>The trading API, on a channel that carries the token.</summary>
        private DeskProxy? _desk;
        /// <summary>The market data node through the mesh, or null while it is unreachable.</summary>
        private MarketDataProxy? _market;
        /// <summary>Stops the stream loops.</summary>
        private readonly CancellationTokenSource _stop = new();

        /// <summary>The signed-in account, null before the page opened.</summary>
        private string? _user;
        /// <summary>The trader's name from the accounts database.</summary>
        private string _displayName = string.Empty;
        /// <summary>The last error, shown under the header.</summary>
        private string? _error;

        /// <summary>The instrument list.</summary>
        private Instrument[] _instruments = [];
        /// <summary>Last tick per symbol and whether it went up.</summary>
        private readonly Dictionary<string, (decimal Bid, decimal Ask, int Move)> _prices = new(StringComparer.Ordinal);
        /// <summary>The market data move counter of the last rendered tick (one render per move, not per tick).</summary>
        private long _tickSeq;
        /// <summary>Market data state line.</summary>
        private string _marketStatus = "Connecting to @marketdata...";

        /// <summary>Order ticket.</summary>
        private string _symbol = "EURUSD";
        /// <summary>Order ticket.</summary>
        private Side _side = Side.Buy;
        /// <summary>Order ticket.</summary>
        private long _quantity = 100_000;
        /// <summary>The last firm quote for the ticket.</summary>
        private PriceQuote? _quote;

        /// <summary>The blotter: execution reports, newest first.</summary>
        private readonly List<BlotterRow> _blotter = new();
        /// <summary>The last sequence number applied (FIX MsgSeqNum); the stream is (re)opened after it.</summary>
        private long _lastSeq;
        /// <summary>The last sequence number this browser had shown for the account before this visit (localStorage).</summary>
        private long _seenBefore;
        /// <summary>When the current report stream was opened.</summary>
        private DateTime _reportsOpenedUtc;
        /// <summary>Report stream state line.</summary>
        private string _reportsStatus = string.Empty;
        /// <summary>Reports replayed on (re)opening, and how many of those this browser had not seen.</summary>
        private int _replayed;
        /// <summary>See <see cref="_replayed"/>.</summary>
        private int _missed;


        /// <summary>A blotter row.</summary>
        private sealed record BlotterRow(ExecutionReport Report, bool Replayed, bool Missed);

        /// <summary>
        /// Opens the page for the session's trader (the layout opened the session: resumed after a reload, floor joined): the
        /// desk channel with the token and the two streams. The tape comes from the session's floor.
        /// </summary>
        protected override async Task OnInitializedAsync()
        {
            if (!await Session.OpenAsync() || Session.Client is not { } client || Session.SignIn is not { } signIn || Session.Floor is not { } floor)
            {
                return;
            }

            _client = client;
            _user = signIn.Account;
            _displayName = signIn.DisplayName;
            _floor = floor;
            floor.Changed += OnFloorChanged;
            _desk = await client.GetProxyAsync<DeskProxy>(signIn.Token);
            _seenBefore = await LoadSeenAsync();
            _lastSeq = 0;
            _ = RunReportsAsync(_stop.Token);
            _ = RunTicksAsync(_stop.Token);
        }

        /// <summary>The floor changed (a print on the tape, or anything else it shows): render again.</summary>
        private void OnFloorChanged()
        {
            _ = InvokeAsync(StateHasChanged);
        }

        /// <summary>Stops listening to the session's floor (the page is going away; the floor stays with the session).</summary>
        private void Detach()
        {
            if (_floor is { } floor)
            {
                floor.Changed -= OnFloorChanged;
                _floor = null;
            }
        }

        /// <summary>
        /// The FIX-style report stream: asks for everything after the last sequence number applied, keeps reading live
        /// reports, and after any break (gateway or orders node restarted, link lost for longer than stream resume) opens it
        /// again from the same number. A report at or below that number is a duplicate and skipped; nothing can be missed.
        /// </summary>
        private async Task RunReportsAsync(CancellationToken cancellationToken)
        {
            while (!cancellationToken.IsCancellationRequested && _desk is { } desk)
            {
                try
                {
                    _reportsOpenedUtc = DateTime.UtcNow;
                    _reportsStatus = $"Reports: open after #{_lastSeq}";
                    await InvokeAsync(StateHasChanged);
                    await foreach (ExecutionReport report in desk.ReportsAsync(_lastSeq, cancellationToken))
                    {
                        if (report.Seq <= _lastSeq)
                        {
                            continue;
                        }
                        bool replayed = report.TransactTimeUtc < _reportsOpenedUtc;
                        bool missed = replayed && report.Seq > _seenBefore;
                        if (replayed)
                        {
                            _replayed++;
                        }
                        if (missed)
                        {
                            _missed++;
                        }
                        _blotter.Insert(0, new BlotterRow(report, replayed, missed));
                        _lastSeq = report.Seq;
                        _reportsStatus = $"Reports: live, last #{_lastSeq}";
                        await SaveSeenAsync(_lastSeq);
                        await InvokeAsync(StateHasChanged);
                    }
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    return;
                }
                catch (Exception ex)
                {
                    _reportsStatus = $"Reports: {Errors.Message(ex)}; reopening after #{_lastSeq} in 2 s";
                    await InvokeAsync(StateHasChanged);
                }
                await Task.Delay(2000, cancellationToken).ConfigureAwait(true);
            }
        }

        /// <summary>The market data node through the mesh: the instrument list once, then ticks; reopened when it comes back.</summary>
        private async Task RunTicksAsync(CancellationToken cancellationToken)
        {
            while (!cancellationToken.IsCancellationRequested && _client is { } client)
            {
                try
                {
                    _market ??= await client.GetProxyAsync<MarketDataProxy>("@marketdata");
                    if (_instruments.Length == 0)
                    {
                        _instruments = await _market.InstrumentsAsync();
                    }
                    string[] symbols = new string[_instruments.Length];
                    for (int i = 0; i < symbols.Length; i++)
                    {
                        symbols[i] = _instruments[i].Symbol;
                    }
                    _marketStatus = "Prices: live from @marketdata (relayed by the mesh)";
                    await foreach (PriceTick tick in _market.TicksAsync(symbols, cancellationToken))
                    {
                        int move = 0;
                        if (_prices.TryGetValue(tick.Symbol, out (decimal Bid, decimal Ask, int Move) last))
                        {
                            move = tick.Bid > last.Bid ? 1 : tick.Bid < last.Bid ? -1 : last.Move;
                        }
                        _prices[tick.Symbol] = (tick.Bid, tick.Ask, move);
                        // One render per market move (all symbols of a move arrive together), not per tick.
                        if (tick.Seq != _tickSeq)
                        {
                            _tickSeq = tick.Seq;
                            await InvokeAsync(StateHasChanged);
                        }
                    }
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    return;
                }
                catch (Exception ex)
                {
                    _marketStatus = $"Prices: {Errors.Message(ex)}; retrying in 2 s";
                    _market?.Dispose();
                    _market = null;
                    await InvokeAsync(StateHasChanged);
                }
                await Task.Delay(2000, cancellationToken).ConfigureAwait(true);
            }
        }

        /// <summary>A firm quote for the ticket (a call to the market data node, through the gateway and the mesh).</summary>
        private async Task QuoteAsync()
        {
            await RunAsync(async () =>
            {
                if (_market is not { } market)
                {
                    throw new InvalidOperationException("The market data node is not reachable.");
                }
                _quote = await market.QuoteAsync(_symbol, _side, _quantity);
            });
        }

        /// <summary>Places the ticket's order; the gateway answers when the order is on disk in the durable queue.</summary>
        private async Task PlaceAsync(Side side)
        {
            await RunAsync(async () =>
            {
                if (_desk is not { } desk)
                {
                    return;
                }
                _side = side;
                var order = new NewOrder
                {
                    // Unique per account: milliseconds since 2026-01-01.
                    ClOrdId = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - 1_767_225_600_000L,
                    Symbol = _symbol,
                    Side = side,
                    Quantity = _quantity
                };
                await desk.PlaceOrderAsync(order);
                _quote = null;
            });
        }

        /// <summary>Runs a UI action, showing its error.</summary>
        private async Task RunAsync(Func<Task> action)
        {
            _error = null;
            try
            {
                await action();
            }
            catch (Exception ex)
            {
                _error = Errors.Message(ex);
            }
        }

        /// <summary>The last sequence number this browser showed for the account (localStorage), 0 if none.</summary>
        private async Task<long> LoadSeenAsync()
        {
            string? value = await Js.InvokeAsync<string?>("localStorage.getItem", SeenKey);
            return long.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out long seq) ? seq : 0;
        }

        /// <summary>Remembers the last sequence number shown.</summary>
        private async Task SaveSeenAsync(long seq)
        {
            await Js.InvokeVoidAsync("localStorage.setItem", SeenKey, seq.ToString(CultureInfo.InvariantCulture));
        }

        /// <summary>The localStorage key of the account's last seen sequence number.</summary>
        private string SeenKey => $"wsl-desk:{_user}:seen";

        /// <summary>A price with the instrument's decimals.</summary>
        private string Format(string symbol, decimal price)
        {
            for (int i = 0; i < _instruments.Length; i++)
            {
                if (_instruments[i].Symbol == symbol)
                {
                    return price.ToString("F" + _instruments[i].Decimals, CultureInfo.InvariantCulture);
                }
            }
            return price.ToString(CultureInfo.InvariantCulture);
        }

        /// <summary>Stops the loops; the link stays with the session (signing out closes it).</summary>
        public ValueTask DisposeAsync()
        {
            _stop.Cancel();
            Detach();
            _stop.Dispose();
            return ValueTask.CompletedTask;
        }
    }
}
