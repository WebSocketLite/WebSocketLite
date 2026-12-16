// Copyright (c) 2026 Kirill Prokopenko (websocketlite@outlook.com).
// Sample code under the MIT License: use, copy and change it freely, in any project.
// The WebSocketLite packages it uses have their own license. See LICENSE.txt.

using System.Security.Cryptography;
using Microsoft.Data.Sqlite;
using WebSocketLite.Examples.TradingDesk.Shared.Models;

namespace WebSocketLite.Examples.TradingDesk.Db
{
    /// <summary>
    /// The trader accounts in one SQLite file: the account name, a display name, a salted PBKDF2-SHA256 password hash, the
    /// last login and a failure counter with a short lockout. Each call opens a pooled connection, so calls from several
    /// threads need no lock of their own (SQLite serializes the writes).
    /// </summary>
    public sealed class AccountStore
    {
        /// <summary>PBKDF2 iterations for new hashes (stored per row, so raising it later keeps old hashes valid).</summary>
        private const int Iterations = 100_000;
        /// <summary>Bytes of salt and of hash.</summary>
        private const int HashBytes = 32;
        /// <summary>Wrong passwords in a row that lock an account.</summary>
        private const int MaxFailures = 5;
        /// <summary>How long a locked account stays locked.</summary>
        private static readonly TimeSpan LockFor = TimeSpan.FromMinutes(1);
        /// <summary>The answer to an unknown account and to a wrong password alike.</summary>
        private const string Refused = "Wrong account or password.";

        /// <summary>Hashed for unknown accounts, so they take as long as known ones.</summary>
        private static readonly byte[] DummySalt = RandomNumberGenerator.GetBytes(HashBytes);

        /// <summary>The connection string (pooled).</summary>
        private readonly string _connection;

        /// <summary>The database file.</summary>
        public string Path { get; }

        /// <summary>Opens (and creates, the first time) the database at <paramref name="path"/>.</summary>
        public AccountStore(string path)
        {
            Path = System.IO.Path.GetFullPath(path);
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(Path)!);
            _connection = new SqliteConnectionStringBuilder { DataSource = Path, Pooling = true }.ToString();
            using SqliteConnection db = Open();
            using SqliteCommand create = db.CreateCommand();
            create.CommandText = """
                PRAGMA journal_mode = WAL;
                CREATE TABLE IF NOT EXISTS traders (
                    account      TEXT    NOT NULL PRIMARY KEY COLLATE NOCASE,
                    display_name TEXT    NOT NULL,
                    salt         BLOB    NOT NULL,
                    hash         BLOB    NOT NULL,
                    iterations   INTEGER NOT NULL,
                    last_login   INTEGER NULL,
                    failures     INTEGER NOT NULL DEFAULT 0,
                    locked_until INTEGER NOT NULL DEFAULT 0
                );
                """;
            create.ExecuteNonQuery();
        }

        /// <summary>The number of accounts.</summary>
        public long Count
        {
            get
            {
                using SqliteConnection db = Open();
                using SqliteCommand count = db.CreateCommand();
                count.CommandText = "SELECT COUNT(*) FROM traders";
                return (long)count.ExecuteScalar()!;
            }
        }

        /// <summary>Adds the account unless it exists (a seed: an existing account keeps its password). True when added.</summary>
        public bool Seed(string account, string displayName, string password)
        {
            byte[] salt = RandomNumberGenerator.GetBytes(HashBytes);
            using SqliteConnection db = Open();
            using SqliteCommand insert = db.CreateCommand();
            insert.CommandText = """
                INSERT OR IGNORE INTO traders (account, display_name, salt, hash, iterations)
                VALUES ($account, $name, $salt, $hash, $iterations)
                """;
            insert.Parameters.AddWithValue("$account", account);
            insert.Parameters.AddWithValue("$name", displayName);
            insert.Parameters.AddWithValue("$salt", salt);
            insert.Parameters.AddWithValue("$hash", Hash(password, salt, Iterations));
            insert.Parameters.AddWithValue("$iterations", Iterations);
            return insert.ExecuteNonQuery() == 1;
        }

        /// <summary>
        /// Checks <paramref name="password"/> for <paramref name="account"/> (any case) and records the outcome: the login
        /// time on success, a failure (and after <see cref="MaxFailures"/> a lockout) otherwise. CPU-bound (PBKDF2): call it
        /// off the link's dispatch loop.
        /// </summary>
        public LoginResult Verify(string account, string password)
        {
            long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            using SqliteConnection db = Open();
            string stored;
            string displayName;
            byte[] salt;
            byte[] hash;
            int iterations;
            long? lastLogin;
            long failures;
            long lockedUntil;
            using (SqliteCommand select = db.CreateCommand())
            {
                select.CommandText = """
                    SELECT account, display_name, salt, hash, iterations, last_login, failures, locked_until
                    FROM traders WHERE account = $account
                    """;
                select.Parameters.AddWithValue("$account", account);
                using SqliteDataReader row = select.ExecuteReader();
                if (!row.Read())
                {
                    Hash(password, DummySalt, Iterations);
                    return new LoginResult { Message = Refused };
                }
                stored = row.GetString(0);
                displayName = row.GetString(1);
                salt = (byte[])row[2];
                hash = (byte[])row[3];
                iterations = row.GetInt32(4);
                lastLogin = row.IsDBNull(5) ? null : row.GetInt64(5);
                failures = row.GetInt64(6);
                lockedUntil = row.GetInt64(7);
            }

            if (lockedUntil > now)
            {
                return new LoginResult { Message = "Too many wrong passwords: the account is locked for a minute." };
            }

            bool ok = CryptographicOperations.FixedTimeEquals(Hash(password, salt, iterations), hash);
            using SqliteCommand update = db.CreateCommand();
            update.Parameters.AddWithValue("$account", stored);
            if (ok)
            {
                update.CommandText = "UPDATE traders SET last_login = $now, failures = 0, locked_until = 0 WHERE account = $account";
                update.Parameters.AddWithValue("$now", now);
                update.ExecuteNonQuery();
                return new LoginResult
                {
                    Ok = true,
                    Account = stored,
                    DisplayName = displayName,
                    PreviousLoginUtc = lastLogin is { } last ? DateTimeOffset.FromUnixTimeMilliseconds(last).UtcDateTime : null
                };
            }

            bool lockNow = failures + 1 >= MaxFailures;
            update.CommandText = lockNow
                ? "UPDATE traders SET failures = 0, locked_until = $until WHERE account = $account"
                : "UPDATE traders SET failures = failures + 1 WHERE account = $account";
            if (lockNow)
            {
                update.Parameters.AddWithValue("$until", now + (long)LockFor.TotalMilliseconds);
            }
            update.ExecuteNonQuery();
            return new LoginResult { Message = lockNow ? "Too many wrong passwords: the account is locked for a minute." : Refused };
        }

        /// <summary>PBKDF2-SHA256 of the password.</summary>
        private static byte[] Hash(string password, byte[] salt, int iterations)
        {
            return Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, HashBytes);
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
