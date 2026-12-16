// Copyright (c) 2026 Kirill Prokopenko (websocketlite@outlook.com).
// Sample code under the MIT License: use, copy and change it freely, in any project.
// The WebSocketLite packages it uses have their own license. See LICENSE.txt.

using WebSocketLite.Examples.TradingDesk.Shared.Contracts;
using WebSocketLite.Examples.TradingDesk.Shared.Models;
using WebSocketLite.Shared;

namespace WebSocketLite.Examples.TradingDesk.Db
{
    /// <summary>The executions service on the db node: the dealing desks store every fill here, over their direct links.</summary>
    public sealed class TradeStoreService : TradeStoreBase
    {
        /// <summary>The table.</summary>
        private readonly TradeStore _store;

        /// <summary>The service on <paramref name="endpoint"/>, over <paramref name="store"/>.</summary>
        public TradeStoreService(IRpcEndpoint endpoint, TradeStore store) : base(endpoint)
        {
            _store = store;
        }

        /// <summary>Writes on the thread pool (a commit waits for the disk), so the link's other calls don't wait behind it.</summary>
        protected override async Task<bool>? SaveAsync(TradeStoreProxy sender, SaveRequest request, CancellationToken cancellationToken)
        {
            ExecutionReport report = request.Report;
            bool added = await Task.Run(() => _store.Save(report), cancellationToken);
            Console.WriteLine(added
                ? $"execution: {report.Account} #{report.Seq} {report.ExecId} {report.Side} {report.LastQty:N0} {report.Symbol} @ {report.LastPx} by {report.ExecutedBy}"
                : $"execution: {report.ExecId} again from {report.ExecutedBy}: stored already");
            return added;
        }
    }
}
