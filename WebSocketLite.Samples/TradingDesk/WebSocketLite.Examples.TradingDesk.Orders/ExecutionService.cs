// Copyright (c) 2026 Kirill Prokopenko (websocketlite@outlook.com).
// Sample code under the MIT License: use, copy and change it freely, in any project.
// The WebSocketLite packages it uses have their own license. See LICENSE.txt.

using System.Runtime.CompilerServices;
using WebSocketLite.Examples.TradingDesk.Shared.Contracts;
using WebSocketLite.Examples.TradingDesk.Shared.Models;
using WebSocketLite.Shared;

namespace WebSocketLite.Examples.TradingDesk.Orders
{
    /// <summary>
    /// The execution journal as a service: workers record fills, the gateway streams an account's reports to its apps.
    /// Every new fill also goes on the floor tape (a mesh group whose members are on the gateway).
    /// </summary>
    public sealed class ExecutionService : ExecutionsBase
    {
        /// <summary>The journal.</summary>
        private readonly ExecutionJournal _journal;
        /// <summary>Sends to the floor.</summary>
        private readonly FloorFeed _floor;

        /// <summary>The service on <paramref name="endpoint"/>.</summary>
        public ExecutionService(IRpcEndpoint endpoint, ExecutionJournal journal, FloorFeed floor) : base(endpoint)
        {
            _journal = journal;
            _floor = floor;
        }

        /// <summary>Journals a worker's report (idempotent) and prints new fills on the tape.</summary>
        protected override long Record(ExecutionsProxy sender, RecordRequest request, CancellationToken cancellationToken)
        {
            ExecutionReport report = request.Report;
            (long seq, bool added) = _journal.Append(report);
            if (added)
            {
                Console.WriteLine($"journal: {report.Account} #{seq} {report.Type} {report.ExecId} {report.Side} {report.LastQty} {report.Symbol} @ {report.LastPx} by {report.ExecutedBy}");
                _floor.Tape(report);
            }
            else
            {
                Console.WriteLine($"journal: {report.Account} {report.ExecId} again from {report.ExecutedBy}: already #{seq}");
            }
            return seq;
        }

        /// <summary>
        /// The reports of an account after a sequence number, then the live ones. Ends when the reader stops (the token) or the
        /// link ends; the reader reopens it with the last number it applied.
        /// </summary>
        protected override async IAsyncEnumerable<ExecutionReport> Replay(ExecutionsProxy sender, ReplayRequest request,
            [EnumeratorCancellation] CancellationToken cancellationToken)
        {
            AccountBook book = _journal.GetBook(request.Account);
            int next = (int)Math.Max(0, request.AfterSeq);
            while (true)
            {
                // Take the pulse before reading the count: an append in between completes it, so nothing waits too long.
                Task changed = book.Changed.Next;
                int count = book.Count;
                while (next < count)
                {
                    yield return book[next];
                    next++;
                }
                await changed.WaitAsync(cancellationToken);
            }
        }
    }
}
