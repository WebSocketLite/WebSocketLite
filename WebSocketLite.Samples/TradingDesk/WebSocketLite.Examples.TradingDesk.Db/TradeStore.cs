// Copyright (c) 2026 Kirill Prokopenko (websocketlite@outlook.com).
// Sample code under the MIT License: use, copy and change it freely, in any project.
// The WebSocketLite packages it uses have their own license. See LICENSE.txt.

using System.Globalization;
using Microsoft.Data.Sqlite;
using WebSocketLite.Examples.TradingDesk.Shared.Models;

namespace WebSocketLite.Examples.TradingDesk.Db
{
    /// <summary>
    /// The executions table, in the same SQLite file as the accounts: one row per fill, keyed by the execution id, so a
    /// retried save changes nothing. Each call opens a pooled connection (SQLite serializes the writes).
    /// </summary>
    public sealed class TradeStore
    {
        /// <summary>The connection string (pooled).</summary>
        private readonly string _connection;

        /// <summary>Opens (and creates, the first time) the table in the database at <paramref name="path"/>.</summary>
        public TradeStore(string path)
        {
            _connection = new SqliteConnectionStringBuilder { DataSource = Path.GetFullPath(path), Pooling = true }.ToString();
            using SqliteConnection db = Open();
            using SqliteCommand create = db.CreateCommand();
            create.CommandText = """
                CREATE TABLE IF NOT EXISTS executions (
                    exec_id     TEXT    NOT NULL PRIMARY KEY,
                    seq         INTEGER NOT NULL,
                    account     TEXT    NOT NULL COLLATE NOCASE,
                    cl_ord_id   INTEGER NOT NULL,
                    leg         INTEGER NOT NULL,
                    type        TEXT    NOT NULL,
                    symbol      TEXT    NOT NULL,
                    side        TEXT    NOT NULL,
                    quantity    INTEGER NOT NULL,
                    last_qty    INTEGER NOT NULL,
                    last_px     TEXT    NOT NULL,
                    cum_qty     INTEGER NOT NULL,
                    executed_by TEXT    NOT NULL,
                    transact_ms INTEGER NOT NULL,
                    stored_ms   INTEGER NOT NULL
                );
                CREATE INDEX IF NOT EXISTS executions_account ON executions (account, seq);
                """;
            create.ExecuteNonQuery();
        }

        /// <summary>The number of stored executions.</summary>
        public long Count
        {
            get
            {
                using SqliteConnection db = Open();
                using SqliteCommand count = db.CreateCommand();
                count.CommandText = "SELECT COUNT(*) FROM executions";
                return (long)count.ExecuteScalar()!;
            }
        }

        /// <summary>Stores <paramref name="report"/> unless its execution id is there already. True when added.</summary>
        public bool Save(ExecutionReport report)
        {
            using SqliteConnection db = Open();
            using SqliteCommand insert = db.CreateCommand();
            insert.CommandText = """
                INSERT OR IGNORE INTO executions (exec_id, seq, account, cl_ord_id, leg, type, symbol, side, quantity, last_qty,
                    last_px, cum_qty, executed_by, transact_ms, stored_ms)
                VALUES ($exec, $seq, $account, $order, $leg, $type, $symbol, $side, $qty, $last, $px, $cum, $by, $at, $now)
                """;
            insert.Parameters.AddWithValue("$exec", report.ExecId);
            insert.Parameters.AddWithValue("$seq", report.Seq);
            insert.Parameters.AddWithValue("$account", report.Account);
            insert.Parameters.AddWithValue("$order", report.ClOrdId);
            insert.Parameters.AddWithValue("$leg", report.Leg);
            insert.Parameters.AddWithValue("$type", report.Type.ToString());
            insert.Parameters.AddWithValue("$symbol", report.Symbol);
            insert.Parameters.AddWithValue("$side", report.Side.ToString());
            insert.Parameters.AddWithValue("$qty", report.Quantity);
            insert.Parameters.AddWithValue("$last", report.LastQty);
            // Decimal as text: exact, and readable in any SQLite browser.
            insert.Parameters.AddWithValue("$px", report.LastPx.ToString(CultureInfo.InvariantCulture));
            insert.Parameters.AddWithValue("$cum", report.CumQty);
            insert.Parameters.AddWithValue("$by", report.ExecutedBy);
            insert.Parameters.AddWithValue("$at", new DateTimeOffset(DateTime.SpecifyKind(report.TransactTimeUtc, DateTimeKind.Utc)).ToUnixTimeMilliseconds());
            insert.Parameters.AddWithValue("$now", DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
            return insert.ExecuteNonQuery() == 1;
        }

        /// <summary>An open pooled connection.</summary>
        private SqliteConnection Open()
        {
            var db = new SqliteConnection(_connection);
            db.Open();
            return db;
        }
    }
}
