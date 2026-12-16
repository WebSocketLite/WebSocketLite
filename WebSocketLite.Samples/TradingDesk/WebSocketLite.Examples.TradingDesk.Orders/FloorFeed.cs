// Copyright (c) 2026 Kirill Prokopenko (websocketlite@outlook.com).
// Sample code under the MIT License: use, copy and change it freely, in any project.
// The WebSocketLite packages it uses have their own license. See LICENSE.txt.

using WebSocketLite.Examples.TradingDesk.Shared.Contracts;
using WebSocketLite.Examples.TradingDesk.Shared.Models;
using WebSocketLite.Shared;

namespace WebSocketLite.Examples.TradingDesk.Orders
{
    /// <summary>
    /// The floor service on the orders node, only to send: nobody joins here (no browser reaches this node), but its groups
    /// are mesh groups, so a send to "floor" or to a user reaches the members on the gateway.
    /// </summary>
    public sealed class FloorFeed : FloorBase
    {
        /// <summary>
        /// The group of every signed-in app, looked up on the first fill: the service is made before the endpoint has its mesh,
        /// and a group looked up then would be a local one.
        /// </summary>
        private RpcGroup? _floor;

        /// <summary>The service on <paramref name="endpoint"/>.</summary>
        public FloorFeed(IRpcEndpoint endpoint) : base(endpoint)
        {
            // The same network as the floor on the gateway, so the tags match.
            Groups.Mesh.Network = "backend";
        }

        /// <summary>Puts a fill on the tape: one send, serialized once, to every app on the floor.</summary>
        public void Tape(ExecutionReport report)
        {
            if (report.Type == ExecType.Rejected)
            {
                return;
            }
            PrintOneWay(_floor ??= Groups["floor"], new TapePrint
            {
                Symbol = report.Symbol,
                Side = report.Side,
                Quantity = report.LastQty,
                Price = report.LastPx,
                ExecutedBy = report.ExecutedBy,
                TimeUtc = report.TransactTimeUtc
            });
        }

        /// <summary>A note to every tab of one trader, wherever it is connected.</summary>
        public void Tell(string account, string text)
        {
            NoticeOneWay(Groups.User(account), text);
        }
    }
}
