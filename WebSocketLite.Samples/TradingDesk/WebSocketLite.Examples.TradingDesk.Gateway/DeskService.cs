// Copyright (c) 2026 Kirill Prokopenko (websocketlite@outlook.com).
// Sample code under the MIT License: use, copy and change it freely, in any project.
// The WebSocketLite packages it uses have their own license. See LICENSE.txt.

using System.Runtime.CompilerServices;
using WebSocketLite.Examples.TradingDesk.Shared.Contracts;
using WebSocketLite.Examples.TradingDesk.Shared.Infrastructure;
using WebSocketLite.Examples.TradingDesk.Shared.Models;
using WebSocketLite.Queues;
using WebSocketLite.Server;
using WebSocketLite.Shared;

namespace WebSocketLite.Examples.TradingDesk.Gateway
{
    /// <summary>
    /// The apps' trading API. SignIn and PlaceOrder arrive encrypted (inside TLS) and end here: the gateway stamps the account
    /// from the signed-in channel and puts the order on the durable queue over its plain link to the orders node. Reports is
    /// the account's execution report stream, read from the journal on the orders node and passed on.
    /// </summary>
    public sealed class DeskService : DeskBase
    {
        /// <summary>Signs and verifies tokens.</summary>
        private readonly byte[] _key;
        /// <summary>The gateway (its mesh adds the apps as child agents; set after the services are made, so read when used).</summary>
        private readonly RpcServer _server;
        /// <summary>Channels to the orders node.</summary>
        private readonly Backend _backend;
        /// <summary>Notices to a trader's tabs.</summary>
        private readonly FloorService _floor;

        /// <summary>The service on <paramref name="endpoint"/>.</summary>
        public DeskService(RpcServer server, byte[] key, Backend backend, FloorService floor) : base(server)
        {
            _key = key;
            _server = server;
            _backend = backend;
            _floor = floor;
        }

        /// <summary>
        /// Checks the password with the db node (the accounts database) and issues a token. An app whose endpoint Name is the
        /// account becomes the gateway's child agent "gateway/&lt;account&gt;": other apps reach it peer to peer through the gateway.
        /// </summary>
        protected override async Task<SignInResult>? SignInAsync(DeskProxy sender, SignInRequest request, CancellationToken cancellationToken)
        {
            string user = request.User.Trim();
            if (!IsValidName(user) || request.Password.Length is 0 or > 200)
            {
                throw new UnauthorizedAccessException("Wrong account or password.");
            }

            AccountsProxy? accounts = null;
            LoginResult login;
            try
            {
                accounts = await _backend.AccountsAsync(cancellationToken);
                login = await accounts.VerifyAsync(user, request.Password);
            }
            catch (Exception) when (!cancellationToken.IsCancellationRequested)
            {
                if (accounts is not null)
                {
                    _backend.ResetAccounts(accounts);
                }
                throw new InvalidOperationException("The accounts database is not reachable; try again in a moment.");
            }
            if (!login.Ok)
            {
                throw new UnauthorizedAccessException(login.Message);
            }

            string callSign = Auth.Vouch(_server, sender, login.Account);
            Console.WriteLine($"signed in: {login.Account}{(callSign.Length == 0 ? "" : $" as {callSign}")}");
            return new SignInResult
            {
                Account = login.Account,
                Token = Tokens.Issue(_key, login.Account, TimeSpan.FromHours(8)),
                CallSign = callSign,
                DisplayName = login.DisplayName,
                PreviousLoginUtc = login.PreviousLoginUtc
            };
        }

        /// <summary>Publishes the order to the durable queue and answers when it is stored (on disk) on the orders node.</summary>
        protected override async Task<OrderAck>? PlaceOrderAsync(DeskProxy sender, PlaceOrderRequest request, CancellationToken cancellationToken)
        {
            string user = Auth.Authorize(sender, _key);
            NewOrder entry = request.Order;
            if (entry.Quantity <= 0 || string.IsNullOrEmpty(entry.Symbol) || (entry.Side != Side.Buy && entry.Side != Side.Sell))
            {
                throw new ArgumentException("An order needs a symbol, a side and a positive quantity.");
            }

            var order = new Order
            {
                Account = user,
                ClOrdId = entry.ClOrdId,
                Symbol = entry.Symbol,
                Side = entry.Side,
                Quantity = entry.Quantity,
                PlacedUtc = DateTime.UtcNow
            };

            RpcQueue<Order> queue = await _backend.OrdersAsync(cancellationToken);
            try
            {
                // Confirmed once the orders node has it on disk. An order no worker takes within 10 minutes expires and is
                // reported Rejected (the queue dead-letters it as Expired).
                await queue.PublishAsync(order, ttl: TimeSpan.FromMinutes(10));
            }
            catch (Exception)
            {
                await _backend.ResetOrdersAsync(queue);
                throw;
            }

            Console.WriteLine($"queued: {user} {order.ClOrdId} {order.Side} {order.Quantity} {order.Symbol}");
            _floor.Tell(user, $"Order {order.ClOrdId} ({order.Side} {order.Quantity:N0} {order.Symbol}) is queued.");
            return new OrderAck { ClOrdId = order.ClOrdId, QueuedUtc = DateTime.UtcNow };
        }

        /// <summary>The signed-in account's reports after <c>AfterSeq</c>, then live: the journal's stream, passed on item by item.</summary>
        protected override async IAsyncEnumerable<ExecutionReport> Reports(DeskProxy sender, ReportsRequest request,
            [EnumeratorCancellation] CancellationToken cancellationToken)
        {
            string user = Auth.Authorize(sender, _key);
            ExecutionsProxy journal = await _backend.ExecutionsAsync(cancellationToken);
            IAsyncEnumerator<ExecutionReport> replay = journal.ReplayAsync(user, request.AfterSeq, cancellationToken).GetAsyncEnumerator(cancellationToken);
            try
            {
                while (true)
                {
                    try
                    {
                        if (!await replay.MoveNextAsync())
                        {
                            yield break;
                        }
                    }
                    catch (Exception ex) when (ex is not OperationCanceledException)
                    {
                        // The orders node went away (and its stream with it): the app reopens from its last sequence number.
                        _backend.ResetExecutions(journal);
                        throw;
                    }
                    yield return replay.Current;
                }
            }
            finally
            {
                await replay.DisposeAsync();
            }
        }

        /// <summary>1 to 20 letters, digits, '-' or '_'.</summary>
        private static bool IsValidName(string name)
        {
            if (name.Length is 0 or > 20)
            {
                return false;
            }
            foreach (char c in name)
            {
                if (!char.IsAsciiLetterOrDigit(c) && c != '-' && c != '_')
                {
                    return false;
                }
            }
            return true;
        }
    }
}
