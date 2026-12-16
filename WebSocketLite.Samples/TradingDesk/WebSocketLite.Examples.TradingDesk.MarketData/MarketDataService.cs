// Copyright (c) 2026 Kirill Prokopenko (websocketlite@outlook.com).
// Sample code under the MIT License: use, copy and change it freely, in any project.
// The WebSocketLite packages it uses have their own license. See LICENSE.txt.

using System.Runtime.CompilerServices;
using WebSocketLite.Examples.TradingDesk.Shared.Contracts;
using WebSocketLite.Examples.TradingDesk.Shared.Models;
using WebSocketLite.Shared;

namespace WebSocketLite.Examples.TradingDesk.MarketData
{
    /// <summary>Market data from the book: instruments (compressed), quotes (calls) and ticks (a server stream).</summary>
    public sealed class MarketDataService : MarketDataBase
    {
        /// <summary>The prices.</summary>
        private readonly MarketBook _book;
        /// <summary>This agent's call sign.</summary>
        private readonly string _callSign;

        /// <summary>The service on <paramref name="endpoint"/>.</summary>
        public MarketDataService(IRpcEndpoint endpoint, MarketBook book, string callSign) : base(endpoint)
        {
            _book = book;
            _callSign = callSign;
        }

        /// <summary>About 4 KB of repetitive text: the RequireCompression flag compresses it on every hop, also on links with compression off.</summary>
        protected override Instrument[] Instruments(MarketDataProxy sender, InstrumentsRequest request, CancellationToken cancellationToken)
        {
            return _book.List();
        }

        /// <summary>A firm price for the size.</summary>
        protected override PriceQuote Quote(MarketDataProxy sender, QuoteRequest request, CancellationToken cancellationToken)
        {
            int index = _book.IndexOf(request.Symbol);
            if (index < 0)
            {
                throw new ArgumentException($"Unknown symbol {request.Symbol}.");
            }
            (decimal bid, decimal ask) = _book.Price(index, request.Quantity);
            return new PriceQuote { Symbol = request.Symbol, Bid = bid, Ask = ask, Source = _callSign };
        }

        /// <summary>
        /// One tick per symbol per move, until the reader stops. A slow reader slows this stream down (credit), it never
        /// queues up ticks in memory; the browser gets them relayed through the gateway and the mesh.
        /// </summary>
        protected override async IAsyncEnumerable<PriceTick> Ticks(MarketDataProxy sender, TicksRequest request,
            [EnumeratorCancellation] CancellationToken cancellationToken)
        {
            // Symbols resolved once per stream.
            string[] symbols = request.Symbols;
            int[] indexes = new int[symbols.Length];
            int count = 0;
            for (int i = 0; i < symbols.Length; i++)
            {
                int index = _book.IndexOf(symbols[i]);
                if (index >= 0)
                {
                    indexes[count++] = index;
                }
            }

            while (true)
            {
                Task moved = _book.Moved.Next;
                long seq = _book.Seq;
                for (int i = 0; i < count; i++)
                {
                    (decimal bid, decimal ask) = _book.Price(indexes[i], 0);
                    yield return new PriceTick { Symbol = _book.SymbolAt(indexes[i]), Bid = bid, Ask = ask, Seq = seq };
                }
                await moved.WaitAsync(cancellationToken);
            }
        }
    }
}
