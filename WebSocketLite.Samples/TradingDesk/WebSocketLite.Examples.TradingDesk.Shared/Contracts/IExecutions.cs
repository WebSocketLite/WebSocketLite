// Copyright (c) 2026 Kirill Prokopenko (websocketlite@outlook.com).
// Sample code under the MIT License: use, copy and change it freely, in any project.
// The WebSocketLite packages it uses have their own license. See LICENSE.txt.

using WebSocketLite.Examples.TradingDesk.Shared.Models;
using WebSocketLite.Shared;

namespace WebSocketLite.Examples.TradingDesk.Shared.Contracts
{
    /// <summary>
    /// The execution journal on the orders node. Only the back end reaches it: the orders node is in the network "backend"
    /// only, which browsers can't route to, so the account parameter can be trusted here.
    /// </summary>
    [RpcService]
    public interface IExecutions
    {
        /// <summary>
        /// Journals a report (to disk, before answering) and returns its sequence number. Idempotent: a report with an
        /// execution id (ClOrdId, Leg) already journaled returns the number it got then, so a worker can retry freely.
        /// </summary>
        long Record(ExecutionReport report);

        /// <summary>The reports of <paramref name="account"/> after <paramref name="afterSeq"/>, then live ones as they are journaled.</summary>
        [RpcMethod(RpcMethodFlags.RequireCompression)]
        IAsyncEnumerable<ExecutionReport> Replay(string account, long afterSeq);
    }
}
