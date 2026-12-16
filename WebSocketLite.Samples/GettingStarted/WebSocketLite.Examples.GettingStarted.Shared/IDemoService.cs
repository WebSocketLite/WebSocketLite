// Copyright (c) 2026 Kirill Prokopenko (websocketlite@outlook.com).
// Sample code under the MIT License: use, copy and change it freely, in any project.
// The WebSocketLite packages it uses have their own license. See LICENSE.txt.

using Microsoft.Extensions.Logging;
using WebSocketLite.Shared;

namespace WebSocketLite.Examples.GettingStarted.Shared
{
    /// <summary>
    /// The one service of the example. The server implements it (<c>DemoServiceBase</c>); clients call it through
    /// <c>DemoServiceProxy</c>, and the server calls <see cref="Message"/> back on every client (a group send).
    /// </summary>
    [RpcService(Groups = true)]
    public interface IDemoService
    {
        /// <summary>Signs in (any name, password "demo"). Always encrypted, even on a plain link. Returns a greeting, or null when refused.</summary>
        [RpcMethod(RpcMethodFlags.RequireEncryption, LogLevel = LogLevel.Information)]
        string? Authenticate(string userName, [StringFormatterText(mask: true)] string password);

        /// <summary>A chat line: the server passes it to every client as <see cref="Message"/>. Logged at Information.</summary>
        [RpcMethod(LogLevel = LogLevel.Information)]
        void SendMessage([StringFormatterText] string text);

        /// <summary>Server to clients: a chat line from <paramref name="user"/>. Logged at Information.</summary>
        [RpcMethod(LogLevel = LogLevel.Information)]
        void Message(string user, [StringFormatterText] string text);

        /// <summary>The text in upper and lower case.</summary>
        [return: StringFormatterText]
        [return: StringFormatterText]
        [RpcMethod(LogLevel = LogLevel.Information)]
        (string? UpperCase, string? LowerCase) GetUpperLowerCase([StringFormatterText] string text);

        /// <summary>A made-up price for <paramref name="symbol"/>. Never compressed (the answer is small).</summary>
        [RpcMethod(RpcMethodFlags.SkipCompression, LogLevel = LogLevel.Information)]
        [return: StringFormatterText]
        [return: StringFormatterPriceN4]
        [return: StringFormatterDateTimeF2]
        (string Symbol, double Price, DateTime Timestamp) GetPrice([StringFormatterText] string symbol);

        /// <summary>a + b + c.</summary>
        [RpcMethod(LogLevel = LogLevel.Information)]
        int Sum(int a, int b, int c);

        /// <summary>A file as a Blob payload: the bytes skip the serializer and stream in chunks. Returns the bytes received.</summary>
        [RpcMethod(RpcMethodFlags.Blob, LogLevel = LogLevel.Information)]
        long Upload(string fileName, [StringFormatterBytesCount] byte[] data);
    }
}
