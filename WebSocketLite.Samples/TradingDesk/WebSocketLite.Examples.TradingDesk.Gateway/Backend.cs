// Copyright (c) 2026 Kirill Prokopenko (websocketlite@outlook.com).
// Sample code under the MIT License: use, copy and change it freely, in any project.
// The WebSocketLite packages it uses have their own license. See LICENSE.txt.

using WebSocketLite.Examples.TradingDesk.Shared.Contracts;
using WebSocketLite.Examples.TradingDesk.Shared.Models;
using WebSocketLite.Queues;
using WebSocketLite.Server;

namespace WebSocketLite.Examples.TradingDesk.Gateway
{
    /// <summary>
    /// The gateway's channels to the back end, opened by call sign on first use and shared by every app: the queue
    /// "orders" and the execution journal on the orders node, the accounts on the db node. They go over the gateway's own
    /// plain links (WebSockets); they survive reconnects, and a failure drops them so the next use opens them again.
    /// </summary>
    public sealed class Backend
    {
        /// <summary>The gateway (its Mesh is set after the services are made, so it is read when used).</summary>
        private readonly RpcServer _server;
        /// <summary>One opener at a time.</summary>
        private readonly SemaphoreSlim _gate = new(1, 1);
        /// <summary>The queue, or null until opened.</summary>
        private RpcQueue<Order>? _orders;
        /// <summary>The journal channel, or null until opened.</summary>
        private ExecutionsProxy? _executions;
        /// <summary>The accounts channel to the db node, or null until opened.</summary>
        private AccountsProxy? _accounts;

        /// <summary>Channels of the mesh of <paramref name="server"/>.</summary>
        public Backend(RpcServer server)
        {
            _server = server;
        }

        /// <summary>The durable queue "orders" on the orders node.</summary>
        public async ValueTask<RpcQueue<Order>> OrdersAsync(CancellationToken cancellationToken)
        {
            if (Volatile.Read(ref _orders) is { } orders)
            {
                return orders;
            }
            await _gate.WaitAsync(cancellationToken);
            try
            {
                return _orders ??= await _server.Mesh!.GetQueueAsync<Order>("orders", "orders", cancellationToken: cancellationToken);
            }
            finally
            {
                _gate.Release();
            }
        }

        /// <summary>The execution journal on the orders node.</summary>
        public async ValueTask<ExecutionsProxy> ExecutionsAsync(CancellationToken cancellationToken)
        {
            if (Volatile.Read(ref _executions) is { } executions)
            {
                return executions;
            }
            await _gate.WaitAsync(cancellationToken);
            try
            {
                return _executions ??= await _server.Mesh!.GetProxyAsync<ExecutionsProxy>("orders", cancellationToken: cancellationToken);
            }
            finally
            {
                _gate.Release();
            }
        }

        /// <summary>The trader accounts on the db node (by call sign, over the gateway's plain link to it).</summary>
        public async ValueTask<AccountsProxy> AccountsAsync(CancellationToken cancellationToken)
        {
            if (Volatile.Read(ref _accounts) is { } accounts)
            {
                return accounts;
            }
            await _gate.WaitAsync(cancellationToken);
            try
            {
                return _accounts ??= await _server.Mesh!.GetProxyAsync<AccountsProxy>("db", cancellationToken: cancellationToken);
            }
            finally
            {
                _gate.Release();
            }
        }

        /// <summary>Drops the accounts channel after a failure.</summary>
        public void ResetAccounts(AccountsProxy failed)
        {
            if (Interlocked.CompareExchange(ref _accounts, null, failed) == failed)
            {
                failed.Dispose();
            }
        }

        /// <summary>Drops the queue after a failure (the next order opens it again).</summary>
        public async ValueTask ResetOrdersAsync(RpcQueue<Order> failed)
        {
            if (Interlocked.CompareExchange(ref _orders, null, failed) == failed)
            {
                await failed.DisposeAsync();
            }
        }

        /// <summary>Drops the journal channel after a failure.</summary>
        public void ResetExecutions(ExecutionsProxy failed)
        {
            if (Interlocked.CompareExchange(ref _executions, null, failed) == failed)
            {
                failed.Dispose();
            }
        }
    }
}
