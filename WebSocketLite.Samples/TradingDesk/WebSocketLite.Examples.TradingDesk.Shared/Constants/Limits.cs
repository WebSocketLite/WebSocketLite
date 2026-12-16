// Copyright (c) 2026 Kirill Prokopenko (websocketlite@outlook.com).
// Sample code under the MIT License: use, copy and change it freely, in any project.
// The WebSocketLite packages it uses have their own license. See LICENSE.txt.

namespace WebSocketLite.Examples.TradingDesk.Shared.Constants
{
    /// <summary>Trading limits every node agrees on: the desks enforce them, the orders node and the app explain them.</summary>
    public static class Limits
    {
        /// <summary>
        /// The risk limit: an order over this quantity fails the desks' risk check on every attempt, so the queue dead-letters
        /// it and the orders node turns it into a Rejected report.
        /// </summary>
        public const long MaxOrderQuantity = 1_000_000;
    }
}
