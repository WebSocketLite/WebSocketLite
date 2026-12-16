// Copyright (c) 2026 Kirill Prokopenko (websocketlite@outlook.com).
// Sample code under the MIT License: use, copy and change it freely, in any project.
// The WebSocketLite packages it uses have their own license. See LICENSE.txt.

using System.Runtime.InteropServices;
using WebSocketLite.Examples.TradingDesk.Shared.Contracts;
using WebSocketLite.Examples.TradingDesk.Shared.Models;
using WebSocketLite.Server;
using WebSocketLite.Shared;

namespace WebSocketLite.Examples.TradingDesk.Gateway
{
    /// <summary>
    /// The floor on the gateway, where the apps are members. "floor" is a mesh group (this endpoint is a mesh agent): the
    /// orders node sends fills to it from its own copy of the service. Presence comes from the group's Changed event, chat goes
    /// to the group, notices to <c>Groups.User(account)</c> (every tab of one trader). A member whose link drops stays a member
    /// for the grace period and is restored when it reconnects, without joining again.
    /// </summary>
    public sealed class FloorService : FloorBase
    {
        /// <summary>Verifies the tokens.</summary>
        private readonly byte[] _key;
        /// <summary>The gateway's server, for its mesh (set after the services are made).</summary>
        private readonly RpcServer _server;
        /// <summary>The floor group, looked up on first use (see <see cref="Floor"/>).</summary>
        private RpcGroup? _floor;
        /// <summary>Guards <see cref="_counted"/>, <see cref="_tabs"/> and <see cref="_leaving"/> (sign-ins and sign-outs only, not a hot path).</summary>
        private readonly Lock _presenceLock = new();
        /// <summary>The floor members counted in <see cref="_tabs"/>, with their account.</summary>
        private readonly Dictionary<RpcChannel, string> _counted = new();
        /// <summary>Floor tabs per account: presence is announced when the first joins and when the last leaves.</summary>
        private readonly Dictionary<string, int> _tabs = new(StringComparer.Ordinal);
        /// <summary>Members that called Leave: their leaving is a sign-out, not a lost link.</summary>
        private readonly HashSet<RpcChannel> _leaving = new();

        /// <summary>The service on <paramref name="server"/>.</summary>
        public FloorService(RpcServer server, byte[] key) : base(server)
        {
            _server = server;
            _key = key;
            // The network the floor group lives in: "backend", the one the orders node shares (the gateway is in two).
            Groups.Mesh.Network = "backend";
        }

        /// <summary>
        /// The floor group. Looked up on first use, not in the constructor: the service is made before the endpoint has its
        /// mesh, and a group looked up then would be a local one.
        /// </summary>
        private RpcGroup Floor
        {
            get
            {
                if (Volatile.Read(ref _floor) is { } floor)
                {
                    return floor;
                }
                floor = Groups["floor"];
                if (Interlocked.CompareExchange(ref _floor, floor, null) is null)
                {
                    floor.Changed += OnFloorChanged;
                }
                return floor;
            }
        }

        /// <summary>
        /// Joins the channel to the floor (it must carry a valid token). Apps call it again after a reconnect: a membership
        /// survives a dropped link (with the channel's user), and after a gateway restart the app's reconnect names the floor
        /// again (the membership comes back), but the channel's user and the app's child agent are gone. Joining again after a
        /// dropped link changes nothing. The first tab of a trader makes the others see "signed in" (or "back").
        /// </summary>
        protected override void Join(FloorProxy sender, JoinRequest request, CancellationToken cancellationToken)
        {
            string user = Auth.Authorize(sender, _key);
            // Counted before it is added, so Changed (raised by Add, the user already known) finds it counted and the others
            // see "signed in", not "back". Also counts a member the reconnect put back before its user was known.
            Count(sender, user, request.Resumed ? PresenceChange.Back : PresenceChange.SignedIn);
            Floor.Add(sender);
            Auth.Vouch(_server, sender, user);
        }

        /// <summary>Leaves the floor before the app signs out: when it was the trader's last tab, the others see "signed out".</summary>
        protected override void Leave(FloorProxy sender, LeaveRequest request, CancellationToken cancellationToken)
        {
            Auth.Authorize(sender, _key);
            lock (_presenceLock)
            {
                _leaving.Add(sender);
            }
            if (!Floor.Remove(sender))
            {
                // Not a member (left already): nothing will raise Changed.
                lock (_presenceLock)
                {
                    _leaving.Remove(sender);
                }
            }
        }

        /// <summary>The traders with an app on the floor (on this gateway), in name order.</summary>
        protected override string[] Traders(FloorProxy sender, TradersRequest request, CancellationToken cancellationToken)
        {
            Auth.Authorize(sender, _key);
            string[] users;
            lock (_presenceLock)
            {
                users = new string[_tabs.Count];
                _tabs.Keys.CopyTo(users, 0);
            }
            Array.Sort(users, StringComparer.Ordinal);
            return users;
        }

        /// <summary>A chat line to everyone on the floor, the sender included (its echo is its confirmation).</summary>
        protected override void Say(FloorProxy sender, SayRequest request, CancellationToken cancellationToken)
        {
            string user = Auth.Authorize(sender, _key);
            string text = request.Text.Length > 500 ? request.Text[..500] : request.Text;
            ChatOneWay(Floor, user, text);
        }

        /// <summary>A note to every tab of <paramref name="account"/>.</summary>
        public void Tell(string account, string text)
        {
            NoticeOneWay(Groups.User(account), text);
        }

        /// <summary>
        /// Raised outside the group's lock when a member joins or leaves (a lost link removes it; the reconnect puts it back).
        /// Counts the member's tab: presence for the others when the trader's first tab joins or the last one leaves.
        /// </summary>
        private void OnFloorChanged(RpcGroup group, RpcChannel channel, bool joined)
        {
            if (joined)
            {
                // Its user is known when the reconnect brought it back (else Join counts it).
                if (channel.User is { } user)
                {
                    Count(channel, user, PresenceChange.Back);
                }
                return;
            }

            string? left = null;
            PresenceChange change = PresenceChange.Disconnected;
            lock (_presenceLock)
            {
                if (_leaving.Remove(channel))
                {
                    change = PresenceChange.SignedOut;
                }
                if (_counted.Remove(channel, out string? account))
                {
                    ref int tabs = ref CollectionsMarshal.GetValueRefOrNullRef(_tabs, account);
                    if (--tabs == 0)
                    {
                        _tabs.Remove(account);
                        left = account;
                    }
                }
            }
            if (left is not null)
            {
                PresenceOneWay(group, left, change);
            }
        }

        /// <summary>
        /// Counts <paramref name="channel"/> as a tab of <paramref name="user"/> once; the first tab of the trader tells the
        /// floor (the channel too: its own app ignores its own presence).
        /// </summary>
        private void Count(RpcChannel channel, string user, PresenceChange change)
        {
            lock (_presenceLock)
            {
                if (!_counted.TryAdd(channel, user))
                {
                    return;
                }
                ref int tabs = ref CollectionsMarshal.GetValueRefOrAddDefault(_tabs, user, out _);
                if (++tabs != 1)
                {
                    return;
                }
            }
            PresenceOneWay(Floor, user, change);
        }
    }
}
