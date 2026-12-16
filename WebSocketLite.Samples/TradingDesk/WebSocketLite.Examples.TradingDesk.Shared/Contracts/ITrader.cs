// Copyright (c) 2026 Kirill Prokopenko (websocketlite@outlook.com).
// Sample code under the MIT License: use, copy and change it freely, in any project.
// The WebSocketLite packages it uses have their own license. See LICENSE.txt.

using WebSocketLite.Shared;

namespace WebSocketLite.Examples.TradingDesk.Shared.Contracts
{
    /// <summary>
    /// Hosted by each browser app: other traders call it app to app at "@gateway/&lt;name&gt;" (the gateway lists every
    /// signed-in app as its child agent and relays the channel). Encrypted end to end between the two browsers.
    /// </summary>
    [RpcService]
    public interface ITrader
    {
        /// <summary>A private message from another trader.</summary>
        [RpcMethod(RpcMethodFlags.RequireEncryption)]
        void Whisper(string from, [StringFormatterText(mask: true)] string text);
    }
}
