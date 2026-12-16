// Copyright (c) 2026 Kirill Prokopenko (websocketlite@outlook.com).
// Sample code under the MIT License: use, copy and change it freely, in any project.
// The WebSocketLite packages it uses have their own license. See LICENSE.txt.

using System.Buffers.Binary;
using System.Buffers;
using MemoryPack;
using WebSocketLite.Examples.TradingDesk.Shared.Infrastructure;
using WebSocketLite.Examples.TradingDesk.Shared.Models;

namespace WebSocketLite.Examples.TradingDesk.Orders
{
    /// <summary>
    /// The execution reports of every account, FIX style: each account has its own sequence 1, 2, 3, ... and a report is on
    /// disk (fsync) before it gets its number out, so the numbering survives any restart and a client can always ask for
    /// "everything after N". One append-only file of records [Length:4][MemoryPack report]; a torn last record (a crash in the
    /// middle of a write) is cut off at startup. Kept whole in memory: an example, not a trade store.
    /// </summary>
    public sealed class ExecutionJournal : IDisposable
    {
        /// <summary>Guards appends: one writer at a time, so numbers and file order agree.</summary>
        private readonly object _lock = new();
        /// <summary>Account -> its reports.</summary>
        private readonly Dictionary<string, AccountBook> _books = new(StringComparer.Ordinal);
        /// <summary>The journal file, open for appending.</summary>
        private readonly FileStream _file;
        /// <summary>Reused serialization buffer (under the lock).</summary>
        private readonly ArrayBufferWriter<byte> _buffer = new(512);

        /// <summary>Opens (or creates) the journal in <paramref name="folder"/> and loads it.</summary>
        public ExecutionJournal(string folder)
        {
            Directory.CreateDirectory(folder);
            Path = System.IO.Path.Combine(folder, "executions.journal");
            long good = Load(Path);
            _file = new FileStream(Path, FileMode.OpenOrCreate, FileAccess.Write, FileShare.Read, 4096, FileOptions.None);
            if (_file.Length != good)
            {
                // A torn tail: the last write never finished, so that report was never acknowledged to anyone.
                _file.SetLength(good);
            }
            _file.Seek(0, SeekOrigin.End);
        }

        /// <summary>The journal file.</summary>
        public string Path { get; }

        /// <summary>Accounts with reports.</summary>
        public int Accounts
        {
            get
            {
                lock (_lock)
                {
                    return _books.Count;
                }
            }
        }

        /// <summary>Reports in the journal.</summary>
        public long Total { get; private set; }

        /// <summary>The book of <paramref name="account"/> (empty until it has a report; streams wait on it).</summary>
        public AccountBook GetBook(string account)
        {
            lock (_lock)
            {
                return GetBookLocked(account);
            }
        }

        /// <summary>
        /// Journals <paramref name="report"/> with the account's next sequence number and returns it, or returns the number
        /// it got before when its execution id (ClOrdId, Leg) is journaled already (Added false).
        /// </summary>
        public (long Seq, bool Added) Append(ExecutionReport report)
        {
            AccountBook book;
            lock (_lock)
            {
                book = GetBookLocked(report.Account);
                if (book.TryGetSeq(report.ClOrdId, report.Leg, out long existing))
                {
                    return (existing, false);
                }

                report.Seq = book.Count + 1;
                _buffer.ResetWrittenCount();
                MemoryPackSerializer.Serialize(_buffer, report);
                Span<byte> header = stackalloc byte[4];
                BinaryPrimitives.WriteInt32LittleEndian(header, _buffer.WrittenCount);
                _file.Write(header);
                _file.Write(_buffer.WrittenSpan);
                // On disk before anyone sees the number. One fsync per report keeps the example plain; a busy journal would
                // commit a group of reports per fsync, as the queues do.
                _file.Flush(flushToDisk: true);

                book.Add(report);
                Total++;
            }
            book.Changed.Fire();
            return (report.Seq, true);
        }

        /// <summary>Closes the file.</summary>
        public void Dispose()
        {
            lock (_lock)
            {
                _file.Dispose();
            }
        }

        /// <summary>Caller holds the lock.</summary>
        private AccountBook GetBookLocked(string account)
        {
            if (!_books.TryGetValue(account, out AccountBook? book))
            {
                book = new AccountBook();
                _books.Add(account, book);
            }
            return book;
        }

        /// <summary>Reads the file into the books; returns the length of its whole records.</summary>
        private long Load(string path)
        {
            if (!File.Exists(path))
            {
                return 0;
            }

            byte[] data = File.ReadAllBytes(path);
            int offset = 0;
            while (offset + 4 <= data.Length)
            {
                int length = BinaryPrimitives.ReadInt32LittleEndian(data.AsSpan(offset));
                if (length <= 0 || offset + 4 + length > data.Length)
                {
                    break;
                }

                ExecutionReport? report;
                try
                {
                    report = MemoryPackSerializer.Deserialize<ExecutionReport>(data.AsSpan(offset + 4, length));
                }
                catch (MemoryPackSerializationException)
                {
                    break;
                }
                if (report is null)
                {
                    break;
                }

                GetBookLocked(report.Account).Add(report);
                Total++;
                offset += 4 + length;
            }
            return offset;
        }
    }

    /// <summary>
    /// One account's reports, index = sequence number - 1. Appended under the journal's lock; read without a lock: the array
    /// is published before the count, so a reader that reads the count first always finds the items.
    /// </summary>
    public sealed class AccountBook
    {
        /// <summary>The reports; grows by doubling.</summary>
        private ExecutionReport[] _items = new ExecutionReport[16];
        /// <summary>How many of <see cref="_items"/> are set.</summary>
        private int _count;
        /// <summary>Execution id (ClOrdId, Leg) -> sequence number, for idempotent appends (journal lock).</summary>
        private readonly Dictionary<(long ClOrdId, int Leg), long> _execIds = new();

        /// <summary>Fired after each append: open report streams wait on it.</summary>
        public Pulse Changed { get; } = new();

        /// <summary>The last sequence number.</summary>
        public int Count => Volatile.Read(ref _count);

        /// <summary>The report with sequence number <paramref name="index"/> + 1 (read <see cref="Count"/> first).</summary>
        public ExecutionReport this[int index] => Volatile.Read(ref _items)[index];

        /// <summary>The sequence number of an execution id already journaled (journal lock).</summary>
        internal bool TryGetSeq(long clOrdId, int leg, out long seq)
        {
            return _execIds.TryGetValue((clOrdId, leg), out seq);
        }

        /// <summary>Appends (journal lock, or the loader).</summary>
        internal void Add(ExecutionReport report)
        {
            ExecutionReport[] items = _items;
            int count = _count;
            if (count == items.Length)
            {
                Array.Resize(ref items, count * 2);
                Volatile.Write(ref _items, items);
            }
            items[count] = report;
            _execIds[(report.ClOrdId, report.Leg)] = report.Seq;
            Volatile.Write(ref _count, count + 1);
        }
    }
}
