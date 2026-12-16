// Copyright (c) 2026 Kirill Prokopenko (websocketlite@outlook.com).
// Sample code under the MIT License: use, copy and change it freely, in any project.
// The WebSocketLite packages it uses have their own license. See LICENSE.txt.

using WebSocketLite.Examples.TradingDesk.Shared.Models;
using WebSocketLite.Shared;

namespace WebSocketLite.Examples.TradingDesk.Shared.Contracts
{
    /// <summary>
    /// The trader accounts, hosted by the db node (SQLite) and called by the gateway only: the db node is in the network
    /// "backend" alone, so no browser can route to it. The link between them is a plain WebSocket; Verify carries a password,
    /// so it is RequireEncryption and WebSocketLite encrypts it on that hop anyway.
    /// </summary>
    [RpcService]
    public interface IAccounts
    {
        /// <summary>
        /// Checks a trader's password against its salted PBKDF2 hash and records the login. Five wrong passwords in a row
        /// lock the account for a minute. A refusal never says whether the account exists.
        /// </summary>
        [RpcMethod(RpcMethodFlags.RequireEncryption)]
        Task<LoginResult> Verify(string account, [StringFormatterText(mask: true)] string password);
    }
}
