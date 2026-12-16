// Copyright (c) 2026 Kirill Prokopenko (websocketlite@outlook.com).
// Sample code under the MIT License: use, copy and change it freely, in any project.
// The WebSocketLite packages it uses have their own license. See LICENSE.txt.

using WebSocketLite.Shared;

namespace WebSocketLite.Examples.TradingDesk.App
{
    /// <summary>Errors as the pages show them.</summary>
    public static class Errors
    {
        /// <summary>The message of an error: for a failed call, the message the remote handler threw.</summary>
        public static string Message(Exception ex)
        {
            return ex is RpcResponseException response ? response.Response.ErrorMessage ?? ex.Message : ex.Message;
        }

        /// <summary>Whether a call failed because the gateway refused the channel's token (expired, or signed with another key).</summary>
        public static bool IsUnauthorized(Exception ex)
        {
            return ex is RpcResponseException response
                && response.Response.ErrorType?.Contains(nameof(UnauthorizedAccessException), StringComparison.Ordinal) == true;
        }
    }
}
