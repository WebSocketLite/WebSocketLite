// Copyright (c) 2026 Kirill Prokopenko (websocketlite@outlook.com).
// Sample code under the MIT License: use, copy and change it freely, in any project.
// The WebSocketLite packages it uses have their own license. See LICENSE.txt.

using WebSocketLite.Client;
using WebSocketLite.Examples.TradingDesk.Shared.Contracts;
using WebSocketLite.Examples.TradingDesk.Shared.Models;

namespace WebSocketLite.Examples.TradingDesk.App
{
    /// <summary>What a chat line is.</summary>
    public enum ChatKind : byte
    {
        /// <summary>A line said to the whole floor.</summary>
        Chat,
        /// <summary>A private line from another trader's app.</summary>
        WhisperIn,
        /// <summary>A private line this trader sent.</summary>
        WhisperOut,
        /// <summary>A note from the desk to this trader's tabs (order queued, rejected).</summary>
        Notice,
        /// <summary>Someone signed in, signed out, lost the link or came back.</summary>
        Presence,
        /// <summary>A note from this app.</summary>
        System
    }

    /// <summary>A chat line: when, what, who (the other trader for whispers), the text.</summary>
    public sealed record ChatLine(DateTime Time, ChatKind Kind, string From, string Text);

    /// <summary>
    /// The trader's floor for the whole visit, not for one page: the floor channel (with the token), the chat, the traders
    /// on the floor, the tape, and whispers to and from other traders' apps. Made by <see cref="TraderSession"/> once the tab
    /// is signed in and kept until sign-out, so the chat dock on every page shows the same lines and nothing is missed while
    /// the trader moves between pages.
    /// </summary>
    public sealed class TraderFloor : IDisposable
    {
        /// <summary>Lines kept in the chat and prints kept in the tape.</summary>
        public const int MaxLines = 100;

        /// <summary>The link to the gateway.</summary>
        private readonly RpcClient _client;
        /// <summary>The floor service on the gateway, on a channel that carries the token.</summary>
        private readonly FloorProxy _floor;
        /// <summary>This trader's account.</summary>
        private readonly string _user;
        /// <summary>The gateway's call sign (the parent of every app's call sign).</summary>
        private readonly string _parent;
        /// <summary>Channels to other traders' apps, by account.</summary>
        private readonly Dictionary<string, TraderProxy> _traderChannels = new(StringComparer.Ordinal);
        /// <summary>The chat, oldest first.</summary>
        private readonly List<ChatLine> _lines = new();
        /// <summary>The tape, newest first.</summary>
        private readonly List<TapePrint> _tape = new();

        /// <summary>The traders on the floor, in name order.</summary>
        public string[] Traders { get; private set; } = [];

        /// <summary>The chat, oldest first.</summary>
        public IReadOnlyList<ChatLine> Lines => _lines;

        /// <summary>The tape, newest first.</summary>
        public IReadOnlyList<TapePrint> Tape => _tape;

        /// <summary>The link state, for the header.</summary>
        public string Status { get; private set; } = string.Empty;

        /// <summary>Whether the chat dock is open (kept across pages).</summary>
        public bool ChatOpen { get; private set; } = true;

        /// <summary>Lines that came while the dock was closed.</summary>
        public int Unread { get; private set; }

        /// <summary>Anything shown changed: chat, traders, tape, status.</summary>
        public event Action? Changed;

        /// <summary>A line worth a pop-up: presence of another trader, a whisper, a notice, or chat while the dock is closed.</summary>
        public event Action<ChatLine>? Notified;

        /// <summary>A floor on an open channel; <see cref="OpenAsync"/> joins it.</summary>
        private TraderFloor(RpcClient client, FloorProxy floor, SignInResult signIn)
        {
            _client = client;
            _floor = floor;
            _user = signIn.Account;
            int slash = signIn.CallSign.IndexOf('/');
            _parent = slash > 0 ? signIn.CallSign[..slash] : "gateway";
            floor.PrintReceived += e => OnPrint(e.Request.Print);
            floor.ChatReceived += e => Add(ChatKind.Chat, e.Request.User, e.Request.Text);
            floor.PresenceReceived += e => OnPresence(e.Request.User, e.Request.Change);
            floor.NoticeReceived += e => Add(ChatKind.Notice, "desk", e.Request.Text);
        }

        /// <summary>
        /// Opens the floor channel with the token and joins (the first call that checks the token, so an expired one throws
        /// here). <paramref name="resumed"/>: the tab came back with its saved token rather than a password sign-in.
        /// </summary>
        public static async Task<TraderFloor> OpenAsync(RpcClient client, SignInResult signIn, bool resumed)
        {
            FloorProxy proxy = await client.GetProxyAsync<FloorProxy>(signIn.Token);
            var floor = new TraderFloor(client, proxy, signIn);
            try
            {
                await proxy.JoinAsync(resumed);
                floor.Traders = await proxy.TradersAsync();
            }
            catch (Exception)
            {
                floor.Dispose();
                throw;
            }
            floor.Status = $"Connected over TLS as {signIn.Account} ({signIn.CallSign})";
            floor.Add(ChatKind.System, "desk", $"Signed in. Other traders reach this app at @{signIn.CallSign}.");
            return floor;
        }

        /// <summary>Says <paramref name="text"/> to the floor, or whispers it to <paramref name="to"/>'s app (peer to peer, relayed by the gateway).</summary>
        public async Task SendAsync(string to, string text)
        {
            if (to.Length == 0)
            {
                // The echo from the floor is the confirmation.
                await _floor.SayAsync(text);
                return;
            }
            if (!_traderChannels.TryGetValue(to, out TraderProxy? trader))
            {
                trader = await _client.GetProxyAsync<TraderProxy>($"@{_parent}/{to}");
                _traderChannels[to] = trader;
            }
            try
            {
                await trader.WhisperAsync(_user, text);
            }
            catch (Exception)
            {
                // The app went away: open a new channel next time.
                _traderChannels.Remove(to);
                trader.Dispose();
                throw;
            }
            Add(ChatKind.WhisperOut, to, text);
        }

        /// <summary>Opens or closes the chat dock; opening clears the unread count.</summary>
        public void SetChatOpen(bool open)
        {
            ChatOpen = open;
            if (open)
            {
                Unread = 0;
            }
            Changed?.Invoke();
        }

        /// <summary>A whisper from another trader's app (the whisper service, on the link's dispatch loop).</summary>
        public void OnWhisper(string from, string text)
        {
            Add(ChatKind.WhisperIn, from, text);
        }

        /// <summary>Shows the link state.</summary>
        public void SetStatus(string status)
        {
            Status = status;
            Changed?.Invoke();
        }

        /// <summary>
        /// After a reconnect: channels, streams and the floor membership were restored. Joins again, a no-op after a dropped
        /// link that puts the app back on the floor (and back as the gateway's child agent) when the gateway restarted.
        /// </summary>
        public async Task RejoinAsync()
        {
            try
            {
                await _floor.JoinAsync(true);
                Traders = await _floor.TradersAsync();
                SetStatus("Reconnected: channels, group memberships and streams restored");
            }
            catch (Exception ex)
            {
                SetStatus($"Reconnected, but joining the floor failed: {Errors.Message(ex)}");
            }
        }

        /// <summary>Leaves the floor before signing out, so the others see "signed out" rather than a lost link.</summary>
        public async Task LeaveAsync()
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(2));
            await _floor.LeaveAsync().WaitAsync(timeout.Token);
        }

        /// <summary>A trader came or went: a line, a pop-up when it is someone else, and the list again.</summary>
        private void OnPresence(string user, PresenceChange change)
        {
            if (user != _user)
            {
                string text = change switch
                {
                    PresenceChange.SignedIn => "signed in",
                    PresenceChange.SignedOut => "signed out",
                    PresenceChange.Disconnected => "lost the connection",
                    _ => "is back"
                };
                Add(ChatKind.Presence, user, text);
            }
            _ = RefreshTradersAsync();
        }

        /// <summary>Asks the floor who is there.</summary>
        private async Task RefreshTradersAsync()
        {
            try
            {
                Traders = await _floor.TradersAsync();
                Changed?.Invoke();
            }
            catch (Exception)
            {
                // The next presence change asks again.
            }
        }

        /// <summary>A fill on the tape.</summary>
        private void OnPrint(TapePrint print)
        {
            _tape.Insert(0, print);
            if (_tape.Count > MaxLines)
            {
                _tape.RemoveAt(_tape.Count - 1);
            }
            Changed?.Invoke();
        }

        /// <summary>Adds a chat line and raises <see cref="Notified"/> for the lines worth a pop-up.</summary>
        private void Add(ChatKind kind, string from, string text)
        {
            var line = new ChatLine(DateTime.Now, kind, from, text);
            _lines.Add(line);
            if (_lines.Count > MaxLines)
            {
                _lines.RemoveAt(0);
            }
            if (!ChatOpen && kind != ChatKind.System)
            {
                Unread++;
            }
            bool popUp = kind is ChatKind.Presence or ChatKind.WhisperIn or ChatKind.Notice
                || (kind == ChatKind.Chat && !ChatOpen && from != _user);
            if (popUp)
            {
                Notified?.Invoke(line);
            }
            Changed?.Invoke();
        }

        /// <summary>Closes the floor channel and the channels to other apps.</summary>
        public void Dispose()
        {
            foreach (TraderProxy trader in _traderChannels.Values)
            {
                trader.Dispose();
            }
            _traderChannels.Clear();
            _floor.Dispose();
            Changed = null;
            Notified = null;
        }
    }
}
