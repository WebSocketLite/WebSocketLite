// Copyright (c) 2026 Kirill Prokopenko (websocketlite@outlook.com).
// Sample code under the MIT License: use, copy and change it freely, in any project.
// The WebSocketLite packages it uses have their own license. See LICENSE.txt.

using WebSocketLite.Examples.TradingDesk.Shared.Infrastructure;
using WebSocketLite.Examples.TradingDesk.Shared.Models;

namespace WebSocketLite.Examples.TradingDesk.MarketData
{
    /// <summary>
    /// A simulated market: mid prices that random-walk four times a second. Struct of arrays (symbols, mids, decimals) indexed
    /// by instrument; mids are longs in units of 1e-5 so readers on other threads never see a torn value.
    /// </summary>
    public sealed class MarketBook
    {
        /// <summary>Price unit: mids are stored as multiples of 0.00001.</summary>
        private const decimal Unit = 0.00001m;

        /// <summary>Instrument symbols.</summary>
        private readonly string[] _symbols;
        /// <summary>Instrument descriptions.</summary>
        private readonly string[] _descriptions;
        /// <summary>Decimals per instrument.</summary>
        private readonly int[] _decimals;
        /// <summary>Mid prices in <see cref="Unit"/>s.</summary>
        private readonly long[] _mids;
        /// <summary>Symbol -> index (looked up once per stream or quote, never per tick).</summary>
        private readonly Dictionary<string, int> _index;
        /// <summary>Moves counter.</summary>
        private long _seq;

        /// <summary>The instruments the desk trades.</summary>
        public MarketBook()
        {
            (string Symbol, decimal Mid, int Decimals, string Name)[] list =
            [
                ("EURUSD", 1.0850m, 5, "Euro / US dollar"),
                ("GBPUSD", 1.2700m, 5, "British pound / US dollar"),
                ("USDJPY", 151.20m, 3, "US dollar / Japanese yen"),
                ("USDCHF", 0.8810m, 5, "US dollar / Swiss franc"),
                ("AUDUSD", 0.6580m, 5, "Australian dollar / US dollar"),
                ("USDCAD", 1.3620m, 5, "US dollar / Canadian dollar"),
                ("NZDUSD", 0.6050m, 5, "New Zealand dollar / US dollar"),
                ("EURGBP", 0.8540m, 5, "Euro / British pound"),
                ("EURJPY", 164.10m, 3, "Euro / Japanese yen"),
                ("XAUUSD", 2350.00m, 2, "Gold / US dollar"),
                ("XAGUSD", 28.400m, 3, "Silver / US dollar"),
                ("BTCUSD", 64000.00m, 2, "Bitcoin / US dollar")
            ];
            _symbols = new string[list.Length];
            _descriptions = new string[list.Length];
            _decimals = new int[list.Length];
            _mids = new long[list.Length];
            _index = new Dictionary<string, int>(list.Length, StringComparer.Ordinal);
            for (int i = 0; i < list.Length; i++)
            {
                _symbols[i] = list[i].Symbol;
                _decimals[i] = list[i].Decimals;
                _mids[i] = (long)(list[i].Mid / Unit);
                _index.Add(list[i].Symbol, i);
                _descriptions[i] = $"{list[i].Name}. Spot, T+2 settlement. Traded 24 hours from Sunday 22:00 to Friday 22:00 UTC. "
                    + $"Quoted to {list[i].Decimals} decimals; quotes widen with size above 1,000,000 units. Market orders only on this desk; "
                    + "orders over the desk's risk limit are refused by the execution workers and rejected after three attempts.";
            }
        }

        /// <summary>Fired after every move: tick streams wait on it.</summary>
        public Pulse Moved { get; } = new();

        /// <summary>Moves so far.</summary>
        public long Seq => Volatile.Read(ref _seq);

        /// <summary>The instrument index of <paramref name="symbol"/>, or -1.</summary>
        public int IndexOf(string symbol)
        {
            return _index.TryGetValue(symbol, out int i) ? i : -1;
        }

        /// <summary>The symbol at <paramref name="index"/>.</summary>
        public string SymbolAt(int index)
        {
            return _symbols[index];
        }

        /// <summary>The instrument list.</summary>
        public Instrument[] List()
        {
            var list = new Instrument[_symbols.Length];
            for (int i = 0; i < list.Length; i++)
            {
                list[i] = new Instrument { Symbol = _symbols[i], Description = _descriptions[i], Decimals = _decimals[i], Mid = Mid(i) };
            }
            return list;
        }

        /// <summary>Bid and ask of instrument <paramref name="index"/> for <paramref name="quantity"/> (0: the screen price).</summary>
        public (decimal Bid, decimal Ask) Price(int index, long quantity)
        {
            decimal mid = Mid(index);
            int decimals = _decimals[index];
            // Half a basis point at screen size, wider for size.
            decimal half = mid * 0.00005m * (1m + quantity / 1_000_000m);
            return (Math.Round(mid - half, decimals), Math.Round(mid + half, decimals));
        }

        /// <summary>Random-walks every mid each 250 ms until cancelled.</summary>
        public async Task RunAsync(CancellationToken cancellationToken)
        {
            using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(250));
            try
            {
                while (await timer.WaitForNextTickAsync(cancellationToken))
                {
                    for (int i = 0; i < _mids.Length; i++)
                    {
                        long mid = Volatile.Read(ref _mids[i]);
                        // Up to 1 bp a move.
                        long step = mid / 10_000;
                        Volatile.Write(ref _mids[i], mid + Random.Shared.NextInt64(-step, step + 1));
                    }
                    Interlocked.Increment(ref _seq);
                    Moved.Fire();
                }
            }
            catch (OperationCanceledException)
            {
            }
        }

        /// <summary>The mid of instrument <paramref name="index"/>.</summary>
        private decimal Mid(int index)
        {
            return Volatile.Read(ref _mids[index]) * Unit;
        }
    }
}
