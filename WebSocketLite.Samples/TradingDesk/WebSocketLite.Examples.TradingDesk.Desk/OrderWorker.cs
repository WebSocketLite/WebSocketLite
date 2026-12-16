// Copyright (c) 2026 Kirill Prokopenko (websocketlite@outlook.com).
// Sample code under the MIT License: use, copy and change it freely, in any project.
// The WebSocketLite packages it uses have their own license. See LICENSE.txt.

using WebSocketLite.Examples.TradingDesk.Shared.Constants;
using WebSocketLite.Examples.TradingDesk.Shared.Contracts;
using WebSocketLite.Examples.TradingDesk.Shared.Models;
using WebSocketLite.Mesh;
using WebSocketLite.Queues;

namespace WebSocketLite.Examples.TradingDesk.Desk
{
    /// <summary>
    /// An execution worker: a competing consumer of the durable queue "orders" on the orders node. For each order it checks
    /// the risk limit, prices it, journals its fills with <see cref="IExecutions.Record"/> and stores them in the database with
    /// <see cref="ITradeStore.Save"/>; the order is acknowledged when both return. A worker that stops or dies while it holds orders gives them back to the queue, and the other worker gets
    /// them (marked redelivered); a fill it journaled or stored already is not written twice (the journal and the table are idempotent per execution id).
    /// </summary>
    internal sealed class OrderWorker
    {
        /// <summary>The worker's agent.</summary>
        private readonly RpcMesh _mesh;
        /// <summary>Prices an order (a firm quote from the market data node).</summary>
        private readonly Func<Order, CancellationToken, ValueTask<decimal>> _price;
        /// <summary>Fills per order (orders smaller than this fill in one).</summary>
        private readonly int _legs;
        /// <summary>Simulated work per order.</summary>
        private readonly TimeSpan _work;

        /// <summary>A worker on <paramref name="mesh"/> that fills each order in <paramref name="legs"/> legs priced by <paramref name="price"/>.</summary>
        internal OrderWorker(RpcMesh mesh, int legs, TimeSpan work, Func<Order, CancellationToken, ValueTask<decimal>> price)
        {
            _mesh = mesh;
            _legs = legs;
            _work = work;
            _price = price;
        }

        /// <summary>Consumes orders until cancelled; reopens the queue when the orders node goes away and comes back.</summary>
        internal async Task RunAsync(CancellationToken cancellationToken)
        {
            string me = _mesh.CallSign;
            while (!cancellationToken.IsCancellationRequested)
            {
                ExecutionsProxy? executions = null;
                TradeStoreProxy? database = null;
                try
                {
                    await _mesh.WaitForAgentAsync("orders", cancellationToken);
                    await _mesh.WaitForAgentAsync("db", cancellationToken);

                    // Both by call sign: a direct link to the orders node (dialed when it isn't a neighbour yet), else the route.
                    executions = await _mesh.GetProxyAsync<ExecutionsProxy>("orders", cancellationToken: cancellationToken);
                    database = await _mesh.GetProxyAsync<TradeStoreProxy>("db", cancellationToken: cancellationToken);
                    await using RpcQueue<Order> orders = await _mesh.GetQueueAsync<Order>("orders", "orders", cancellationToken: cancellationToken);
                    Console.WriteLine($"{me}: taking orders (2 at a time).");

                    // Acknowledged when the handler returns; when it throws, the queue retries the order after its RetryDelay
                    // and dead-letters it after MaxAttempts.
                    ExecutionsProxy journal = executions;
                    TradeStoreProxy table = database;
                    await orders.ConsumeAsync((delivery, ct) => ExecuteAsync(delivery, journal, table, ct), prefetch: 2, cancellationToken: cancellationToken);
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    return;
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"{me}: {ex.GetType().Name}: {ex.Message}. Retrying in 2 s.");
                }
                finally
                {
                    executions?.Dispose();
                    database?.Dispose();
                }

                try
                {
                    await Task.Delay(TimeSpan.FromSeconds(2), cancellationToken);
                }
                catch (OperationCanceledException)
                {
                    return;
                }
            }
        }

        /// <summary>Executes one order: risk check, price, one report per leg, journaled and then stored in the database.</summary>
        private async ValueTask ExecuteAsync(RpcQueueDelivery<Order> delivery, ExecutionsProxy executions, TradeStoreProxy database, CancellationToken cancellationToken)
        {
            Order order = delivery.Message;
            string me = _mesh.CallSign;
            string again = delivery.Redelivered ? $" (attempt {delivery.Attempt}, redelivered)" : string.Empty;
            if (order.Quantity > Limits.MaxOrderQuantity)
            {
                Console.WriteLine($"{me}: {order.Account} {order.ClOrdId} {order.Side} {order.Quantity} {order.Symbol}: over the risk limit{again}");
                throw new InvalidOperationException($"{order.Quantity} is over the risk limit of {Limits.MaxOrderQuantity}.");
            }

            await Task.Delay(_work, cancellationToken);

            int legs = order.Quantity >= _legs ? _legs : 1;
            long done = 0;
            for (int leg = 1; leg <= legs; leg++)
            {
                long quantity = leg == legs ? order.Quantity - done : order.Quantity / legs;
                decimal price = await _price(order, cancellationToken);
                done += quantity;
                var report = new ExecutionReport
                {
                    Account = order.Account,
                    ClOrdId = order.ClOrdId,
                    Leg = leg,
                    Type = done == order.Quantity ? ExecType.Fill : ExecType.PartialFill,
                    Symbol = order.Symbol,
                    Side = order.Side,
                    Quantity = order.Quantity,
                    LastQty = quantity,
                    LastPx = price,
                    CumQty = done,
                    ExecutedBy = me,
                    TransactTimeUtc = DateTime.UtcNow
                };

                // Journaled on disk when this returns; a retry of the same leg gets the same sequence number back.
                long seq = await executions.RecordAsync(report);

                // Stored with the journal's number; a retry finds the row there and adds nothing.
                report.Seq = seq;
                await database.SaveAsync(report);
                Console.WriteLine($"{me}: {order.Account} #{seq} {report.ExecId} {order.Side} {quantity} {order.Symbol} @ {price}{again}");
            }
        }
    }
}
