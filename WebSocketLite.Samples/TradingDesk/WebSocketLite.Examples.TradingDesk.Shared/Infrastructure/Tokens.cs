// Copyright (c) 2026 Kirill Prokopenko (websocketlite@outlook.com).
// Sample code under the MIT License: use, copy and change it freely, in any project.
// The WebSocketLite packages it uses have their own license. See LICENSE.txt.

using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;

namespace WebSocketLite.Examples.TradingDesk.Shared.Infrastructure
{
    /// <summary>
    /// A minimal signed token: [expiry unix seconds:8][user UTF-8][HMAC-SHA256:32]. The gateway issues it at sign-in and the
    /// services that take it verify it with the same key. Use your identity provider's tokens (JWT, certificates) in a real
    /// system; the checking pattern is the same.
    /// </summary>
    public static class Tokens
    {
        /// <summary>HMAC-SHA256 length.</summary>
        private const int MacLength = 32;

        /// <summary>A token for <paramref name="user"/>, valid for <paramref name="validFor"/>.</summary>
        public static byte[] Issue(byte[] key, string user, TimeSpan validFor)
        {
            int userLength = Encoding.UTF8.GetByteCount(user);
            byte[] token = new byte[8 + userLength + MacLength];
            BinaryPrimitives.WriteInt64LittleEndian(token, DateTimeOffset.UtcNow.Add(validFor).ToUnixTimeSeconds());
            Encoding.UTF8.GetBytes(user, token.AsSpan(8, userLength));
            HMACSHA256.HashData(key, token.AsSpan(0, 8 + userLength), token.AsSpan(8 + userLength));
            return token;
        }

        /// <summary>Checks the signature and expiry, and how long the token is still valid.</summary>
        public static bool TryVerify(byte[] key, byte[]? token, out TimeSpan validFor)
        {
            validFor = TimeSpan.Zero;
            if (token is null || token.Length < 8 + MacLength)
            {
                return false;
            }
            int body = token.Length - MacLength;
            Span<byte> mac = stackalloc byte[MacLength];
            HMACSHA256.HashData(key, token.AsSpan(0, body), mac);
            if (!CryptographicOperations.FixedTimeEquals(mac, token.AsSpan(body)))
            {
                return false;
            }
            validFor = DateTimeOffset.FromUnixTimeSeconds(BinaryPrimitives.ReadInt64LittleEndian(token)) - DateTimeOffset.UtcNow;
            return validFor > TimeSpan.Zero;
        }

        /// <summary>When <paramref name="token"/> expires, as it says (unverified: for display; the gateway checks it).</summary>
        public static DateTime ExpiresUtc(byte[] token)
        {
            return DateTimeOffset.FromUnixTimeSeconds(BinaryPrimitives.ReadInt64LittleEndian(token)).UtcDateTime;
        }

        /// <summary>The user of a token that <see cref="TryVerify"/> accepted.</summary>
        public static string UserOf(byte[] token)
        {
            return Encoding.UTF8.GetString(token, 8, token.Length - 8 - MacLength);
        }
    }
}
