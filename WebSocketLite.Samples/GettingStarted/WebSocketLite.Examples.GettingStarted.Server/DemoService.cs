// Copyright (c) 2026 Kirill Prokopenko (websocketlite@outlook.com).
// Sample code under the MIT License: use, copy and change it freely, in any project.
// The WebSocketLite packages it uses have their own license. See LICENSE.txt.

using WebSocketLite.Examples.GettingStarted.Shared;
using WebSocketLite.Server;

namespace WebSocketLite.Examples.GettingStarted.Server
{
    /// <summary>
    /// The server side of <see cref="IDemoService"/>: one instance serves every client. Each method gets the caller's
    /// channel (<c>sender</c>) and the request; what it returns goes back to the caller.
    /// </summary>
    internal sealed class DemoService : DemoServiceBase
    {
        /// <summary>Hosted by <paramref name="server"/>.</summary>
        public DemoService(RpcServer server)
            : base(server)
        {
        }

        /// <summary>Any name with the password "demo": the name becomes the channel's user.</summary>
        protected override string? Authenticate(DemoServiceProxy sender, AuthenticateRequest request, CancellationToken cancellationToken)
        {
            if (request.Password != "demo" || string.IsNullOrWhiteSpace(request.UserName))
            {
                return null;
            }
            sender.SetUser(request.UserName);
            return $"Welcome, {request.UserName}";
        }

        /// <summary>Passes the line to every client (the sender too) with one group send: serialized once for all of them.</summary>
        protected override void SendMessage(DemoServiceProxy sender, SendMessageRequest request, CancellationToken cancellationToken)
        {
            string user = sender.User ?? throw new UnauthorizedAccessException("Authenticate first.");
            MessageOneWay(Groups.All, user, request.Text);
        }

        /// <summary>Clients do not send it (it goes from the server to them).</summary>
        protected override void Message(DemoServiceProxy sender, MessageRequest request, CancellationToken cancellationToken)
        {
        }

        /// <summary>The text in upper and lower case.</summary>
        protected override (string? UpperCase, string? LowerCase) GetUpperLowerCase(DemoServiceProxy sender, GetUpperLowerCaseRequest request, CancellationToken cancellationToken)
        {
            return (request.Text.ToUpperInvariant(), request.Text.ToLowerInvariant());
        }

        /// <summary>A random price.</summary>
        protected override (string Symbol, double Price, DateTime Timestamp) GetPrice(DemoServiceProxy sender, GetPriceRequest request, CancellationToken cancellationToken)
        {
            return (request.Symbol.ToUpperInvariant(), Math.Round(100 + Random.Shared.NextDouble() * 50, 4), DateTime.Now);
        }

        /// <summary>a + b + c.</summary>
        protected override int Sum(DemoServiceProxy sender, SumRequest request, CancellationToken cancellationToken)
        {
            return request.A + request.B + request.C;
        }

        /// <summary>Counts the bytes (a real server would store them).</summary>
        protected override long Upload(DemoServiceProxy sender, UploadRequest request, CancellationToken cancellationToken)
        {
            return request.Data.LongLength;
        }
    }
}
