// Copyright (c) 2026 Kirill Prokopenko (websocketlite@outlook.com).
// Sample code under the MIT License: use, copy and change it freely, in any project.
// The WebSocketLite packages it uses have their own license. See LICENSE.txt.

using WebSocketLite.Examples.TradingDesk.Shared.Infrastructure;
using WebSocketLite.Server;
using WebSocketLite.Shared;

namespace WebSocketLite.Examples.TradingDesk.Gateway
{
    /// <summary>Checks the sign-in token a channel carries, once per channel and token.</summary>
    public static class Auth
    {
        /// <summary>
        /// The user of <paramref name="channel"/>'s token, or <see cref="UnauthorizedAccessException"/>. The first call on a
        /// channel verifies the HMAC and remembers the decision (SetTrust) and the user (SetUser); later calls cost a
        /// reference compare and a clock read: no HMAC, no allocation.
        /// </summary>
        public static string Authorize(RpcChannel channel, byte[] key)
        {
            if (channel.TryGetTrust(out int level) && level == 1 && channel.User is { } known)
            {
                return known;
            }

            byte[]? token = channel.AuthToken;
            bool ok = Tokens.TryVerify(key, token, out TimeSpan validFor);
            // Refusals are remembered briefly too, so a bad token isn't re-checked on every call.
            channel.SetTrust(token, ok ? 1 : 0, Environment.TickCount64 + (long)(ok ? validFor.TotalMilliseconds : 10_000));
            if (!ok)
            {
                throw new UnauthorizedAccessException("Sign in first (the channel has no valid token).");
            }

            string user = Tokens.UserOf(token!);
            channel.SetUser(user);
            return user;
        }

        /// <summary>
        /// Makes the app of <paramref name="user"/> the gateway's child agent "gateway/&lt;user&gt;", so other apps reach it peer
        /// to peer through the gateway. Only when the app's endpoint name is the signed-in user (the name is what identifies a
        /// child), so an app gets only its own. Called at sign-in and again when an app joins the floor after the gateway
        /// restarted (a child list lives in memory). Returns the call sign, or an empty string.
        /// </summary>
        public static string Vouch(RpcServer server, RpcChannel channel, string user)
        {
            if (!string.Equals(channel.Peer.Name, user, StringComparison.Ordinal) || server.Mesh is not { } mesh)
            {
                return string.Empty;
            }
            return mesh.AddChild(user, ["trader"], "Trader app");
        }
    }
}
