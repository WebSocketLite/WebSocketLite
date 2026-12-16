// Copyright (c) 2026 Kirill Prokopenko (websocketlite@outlook.com).
// Sample code under the MIT License: use, copy and change it freely, in any project.
// The WebSocketLite packages it uses have their own license. See LICENSE.txt.

using WebSocketLite.Examples.TradingDesk.Shared.Models;
using WebSocketLite.Shared;

namespace WebSocketLite.Examples.TradingDesk.Shared.Contracts
{
    /// <summary>
    /// The executions table of the desk's database, on the db node. The dealing desks write every fill here once the journal
    /// has given it its sequence number (back office, reporting); only the network "backend" reaches it.
    /// </summary>
    [RpcService]
    public interface ITradeStore
    {
        /// <summary>
        /// Stores an execution (committed before answering). Idempotent by execution id (ClOrdId, Leg): a desk that retries an
        /// order stores nothing twice. True when the row is new.
        /// </summary>
        bool Save(ExecutionReport report);
    }
}
