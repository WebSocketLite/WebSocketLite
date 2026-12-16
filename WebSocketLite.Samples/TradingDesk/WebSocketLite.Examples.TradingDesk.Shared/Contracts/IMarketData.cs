// Copyright (c) 2026 Kirill Prokopenko (websocketlite@outlook.com).
// Sample code under the MIT License: use, copy and change it freely, in any project.
// The WebSocketLite packages it uses have their own license. See LICENSE.txt.

using WebSocketLite.Examples.TradingDesk.Shared.Models;
using WebSocketLite.Shared;

namespace WebSocketLite.Examples.TradingDesk.Shared.Contracts
{
    /// <summary>
    /// Market data, hosted by the market data node. Browser apps reach it at "@marketdata" through the gateway and the mesh
    /// (the network "market" is open to them); the dealing desks ask it for quotes over direct links.
    /// </summary>
    [RpcService]
    public interface IMarketData
    {
        /// <summary>The instrument list with descriptions: large and repetitive, so it is always compressed, on every hop.</summary>
        [RpcMethod(RpcMethodFlags.RequireCompression)]
        [return: StringFormatterItemsCount]
        Instrument[] Instruments();

        /// <summary>A firm price for a size (a plain call).</summary>
        PriceQuote Quote(string symbol, Side side, [StringFormatterN0] long quantity);

        /// <summary>Live prices of <paramref name="symbols"/> until the caller stops reading (a server stream).</summary>
        IAsyncEnumerable<PriceTick> Ticks([StringFormatterItemsList(maxItemsCount: 4)] string[] symbols);
    }
}
