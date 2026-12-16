// Copyright (c) 2026 Kirill Prokopenko (websocketlite@outlook.com).
// Sample code under the MIT License: use, copy and change it freely, in any project.
// The WebSocketLite packages it uses have their own license. See LICENSE.txt.

using WebSocketLite.Examples.TradingDesk.Shared.Models;
using WebSocketLite.Shared;

namespace WebSocketLite.Examples.TradingDesk.Shared.Contracts
{
    /// <summary>
    /// The trading API of the gateway, called by the browser apps over HTTPS. The link is TLS; the two methods that carry
    /// credentials and orders are encrypted by WebSocketLite as well (RequireEncryption: refused if they ever arrive in
    /// plaintext). They end at the gateway: what the gateway sends on behind it (the order on the queue) travels on plain links.
    /// </summary>
    [RpcService]
    public interface IDesk
    {
        /// <summary>
        /// Signs the trader in with the account's password (checked by the db node) and returns a token for the other
        /// services. The token also signs the app in again after a page reload, without the password.
        /// </summary>
        [RpcMethod(RpcMethodFlags.RequireEncryption)]
        Task<SignInResult> SignIn(string user, [StringFormatterText(mask: true)] string password);

        /// <summary>Places a market order: returns once the order is stored in the durable queue "orders".</summary>
        [RpcMethod(RpcMethodFlags.RequireEncryption)]
        Task<OrderAck> PlaceOrder(NewOrder order);

        /// <summary>
        /// The account's execution reports after sequence number <paramref name="afterSeq"/>: first the ones journaled already
        /// (a replay, packed into few compressed frames), then each new one as it is journaled. Reopen it with the last number
        /// applied after any break: nothing is lost or repeated.
        /// </summary>
        [RpcMethod(RpcMethodFlags.RequireCompression)]
        IAsyncEnumerable<ExecutionReport> Reports(long afterSeq);
    }
}
