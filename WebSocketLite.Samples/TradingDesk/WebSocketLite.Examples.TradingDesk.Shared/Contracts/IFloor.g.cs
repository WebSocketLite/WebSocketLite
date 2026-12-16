#nullable enable

using System.Diagnostics.CodeAnalysis;
using System.Text;
using WebSocketLite;
using WebSocketLite.Client;
using WebSocketLite.Server;
using WebSocketLite.Shared;

namespace WebSocketLite.Examples.TradingDesk.Shared.Contracts
{
    /// <summary>
    /// The one-way calls of the IFloor service. Implemented by FloorProxy (one channel) and by
    /// FloorGroupTarget (every member of a group), so code that pushes can take either, and be tested with a double.
    /// </summary>
    public interface IFloorBroadcast
    {
        void JoinOneWay(bool resumed);

        void LeaveOneWay();

        void SayOneWay(string text);

        void PrintOneWay(WebSocketLite.Examples.TradingDesk.Shared.Models.TapePrint print);

        void ChatOneWay(string user, string text);

        void PresenceOneWay(string user, WebSocketLite.Examples.TradingDesk.Shared.Models.PresenceChange change);

        void NoticeOneWay(string text);
    }

    /// <summary>
    /// The calls that FloorProxy makes on the remote IFloor service: only the members the service
    /// includes (its own methods and the inherited ones selected by Inherited / RpcInclude / RpcExclude), so a member left
    /// out cannot be called. Implemented by FloorProxy; use it for code that only calls the service, and for test doubles.
    /// </summary>
    public interface IFloorRemote
    {
        System.Threading.Tasks.Task JoinAsync(bool resumed);

        void JoinOneWay(bool resumed);

        System.Threading.Tasks.Task LeaveAsync();

        void LeaveOneWay();

        System.Threading.Tasks.Task<string[]> TradersAsync();

        void TradersOneWay();

        System.Threading.Tasks.Task SayAsync(string text);

        void SayOneWay(string text);

        System.Threading.Tasks.Task PrintAsync(WebSocketLite.Examples.TradingDesk.Shared.Models.TapePrint print);

        void PrintOneWay(WebSocketLite.Examples.TradingDesk.Shared.Models.TapePrint print);

        System.Threading.Tasks.Task ChatAsync(string user, string text);

        void ChatOneWay(string user, string text);

        System.Threading.Tasks.Task PresenceAsync(string user, WebSocketLite.Examples.TradingDesk.Shared.Models.PresenceChange change);

        void PresenceOneWay(string user, WebSocketLite.Examples.TradingDesk.Shared.Models.PresenceChange change);

        System.Threading.Tasks.Task NoticeAsync(string text);

        void NoticeOneWay(string text);
    }

    /// <summary>
    /// Calls the IFloor service on the other side of a channel, and raises the XxxReceived events for calls
    /// the other side makes on it. The same proxy works on a socket link and on an in-memory loopback link to an endpoint
    /// in this process (RpcOptions.Loopback), where requests and responses are passed by reference without serialization:
    /// once sent, a request must not be modified by either side, nor a response once returned.
    /// </summary>
    public sealed class FloorProxy : RpcChannel, IRpcProxy, IFloorRemote, IFloorBroadcast
    {
        /// <summary>The codes of this service's methods in its assembly's contract layout (for reference and logs): the request
        /// of a method has id 2 * code and its response 2 * code + 1, offset by the assembly's start. Codes follow the order of
        /// service and method names, so adding or removing a method can renumber others: both sides must be built from the same contracts.</summary>
        public enum Methods : ushort
        {
            Chat = 6,
            Join = 7,
            Leave = 8,
            Notice = 9,
            Presence = 10,
            Print = 11,
            Say = 12,
            Traders = 13,
        }

        public event JoinDelegate? JoinReceived
        {
            add
            {
                // Register first so a push that arrives right after the subscribe is not missed.
                // The subscribe is a one-way send (queued synchronously, no thread hop), sent once per event and
                // again whenever the channel is restored on a new link.
                _joinReceived += value;
                SubscribeEvent("Join");
            }
            remove
            {
                _joinReceived -= value;
                if (_joinReceived is null)
                {
                    UnsubscribeEvent("Join");
                }
            }
        }
        /// <summary>Handlers of incoming Join calls; the proxy subscribes to the call on the peer while this has handlers.</summary>
        private event JoinDelegate? _joinReceived;

        public event LeaveDelegate? LeaveReceived
        {
            add
            {
                // Register first so a push that arrives right after the subscribe is not missed.
                // The subscribe is a one-way send (queued synchronously, no thread hop), sent once per event and
                // again whenever the channel is restored on a new link.
                _leaveReceived += value;
                SubscribeEvent("Leave");
            }
            remove
            {
                _leaveReceived -= value;
                if (_leaveReceived is null)
                {
                    UnsubscribeEvent("Leave");
                }
            }
        }
        /// <summary>Handlers of incoming Leave calls; the proxy subscribes to the call on the peer while this has handlers.</summary>
        private event LeaveDelegate? _leaveReceived;

        public event TradersDelegate? TradersReceived
        {
            add
            {
                // Register first so a push that arrives right after the subscribe is not missed.
                // The subscribe is a one-way send (queued synchronously, no thread hop), sent once per event and
                // again whenever the channel is restored on a new link.
                _tradersReceived += value;
                SubscribeEvent("Traders");
            }
            remove
            {
                _tradersReceived -= value;
                if (_tradersReceived is null)
                {
                    UnsubscribeEvent("Traders");
                }
            }
        }
        /// <summary>Handlers of incoming Traders calls; the proxy subscribes to the call on the peer while this has handlers.</summary>
        private event TradersDelegate? _tradersReceived;

        public event SayDelegate? SayReceived
        {
            add
            {
                // Register first so a push that arrives right after the subscribe is not missed.
                // The subscribe is a one-way send (queued synchronously, no thread hop), sent once per event and
                // again whenever the channel is restored on a new link.
                _sayReceived += value;
                SubscribeEvent("Say");
            }
            remove
            {
                _sayReceived -= value;
                if (_sayReceived is null)
                {
                    UnsubscribeEvent("Say");
                }
            }
        }
        /// <summary>Handlers of incoming Say calls; the proxy subscribes to the call on the peer while this has handlers.</summary>
        private event SayDelegate? _sayReceived;

        public event PrintDelegate? PrintReceived
        {
            add
            {
                // Register first so a push that arrives right after the subscribe is not missed.
                // The subscribe is a one-way send (queued synchronously, no thread hop), sent once per event and
                // again whenever the channel is restored on a new link.
                _printReceived += value;
                SubscribeEvent("Print");
            }
            remove
            {
                _printReceived -= value;
                if (_printReceived is null)
                {
                    UnsubscribeEvent("Print");
                }
            }
        }
        /// <summary>Handlers of incoming Print calls; the proxy subscribes to the call on the peer while this has handlers.</summary>
        private event PrintDelegate? _printReceived;

        public event ChatDelegate? ChatReceived
        {
            add
            {
                // Register first so a push that arrives right after the subscribe is not missed.
                // The subscribe is a one-way send (queued synchronously, no thread hop), sent once per event and
                // again whenever the channel is restored on a new link.
                _chatReceived += value;
                SubscribeEvent("Chat");
            }
            remove
            {
                _chatReceived -= value;
                if (_chatReceived is null)
                {
                    UnsubscribeEvent("Chat");
                }
            }
        }
        /// <summary>Handlers of incoming Chat calls; the proxy subscribes to the call on the peer while this has handlers.</summary>
        private event ChatDelegate? _chatReceived;

        public event PresenceDelegate? PresenceReceived
        {
            add
            {
                // Register first so a push that arrives right after the subscribe is not missed.
                // The subscribe is a one-way send (queued synchronously, no thread hop), sent once per event and
                // again whenever the channel is restored on a new link.
                _presenceReceived += value;
                SubscribeEvent("Presence");
            }
            remove
            {
                _presenceReceived -= value;
                if (_presenceReceived is null)
                {
                    UnsubscribeEvent("Presence");
                }
            }
        }
        /// <summary>Handlers of incoming Presence calls; the proxy subscribes to the call on the peer while this has handlers.</summary>
        private event PresenceDelegate? _presenceReceived;

        public event NoticeDelegate? NoticeReceived
        {
            add
            {
                // Register first so a push that arrives right after the subscribe is not missed.
                // The subscribe is a one-way send (queued synchronously, no thread hop), sent once per event and
                // again whenever the channel is restored on a new link.
                _noticeReceived += value;
                SubscribeEvent("Notice");
            }
            remove
            {
                _noticeReceived -= value;
                if (_noticeReceived is null)
                {
                    UnsubscribeEvent("Notice");
                }
            }
        }
        /// <summary>Handlers of incoming Notice calls; the proxy subscribes to the call on the peer while this has handlers.</summary>
        private event NoticeDelegate? _noticeReceived;


        

        public async System.Threading.Tasks.Task JoinAsync(bool resumed)
        {
            await SendRequestAsync<JoinRequest, JoinResponse>(new JoinRequest(
                resumed
            ));
        }

        public void JoinOneWay(bool resumed)
        {
            _ = SendRequestAsync<JoinRequest>(new JoinRequest(
                resumed
            ));
        }

        public async System.Threading.Tasks.Task LeaveAsync()
        {
            await SendRequestAsync<LeaveRequest, LeaveResponse>(new LeaveRequest());
        }

        public void LeaveOneWay()
        {
            _ = SendRequestAsync<LeaveRequest>(new LeaveRequest());
        }

        public async System.Threading.Tasks.Task<string[]> TradersAsync()
        {
            TradersResponse response = await SendRequestAsync<TradersRequest, TradersResponse>(new TradersRequest());
            return response.Result;
        }

        public void TradersOneWay()
        {
            _ = SendRequestAsync<TradersRequest>(new TradersRequest());
        }

        public async System.Threading.Tasks.Task SayAsync(string text)
        {
            await SendRequestAsync<SayRequest, SayResponse>(new SayRequest(
                text
            ));
        }

        public void SayOneWay(string text)
        {
            _ = SendRequestAsync<SayRequest>(new SayRequest(
                text
            ));
        }

        public async System.Threading.Tasks.Task PrintAsync(WebSocketLite.Examples.TradingDesk.Shared.Models.TapePrint print)
        {
            await SendRequestAsync<PrintRequest, PrintResponse>(new PrintRequest(
                print
            ));
        }

        public void PrintOneWay(WebSocketLite.Examples.TradingDesk.Shared.Models.TapePrint print)
        {
            _ = SendRequestAsync<PrintRequest>(new PrintRequest(
                print
            ));
        }

        public async System.Threading.Tasks.Task ChatAsync(string user, string text)
        {
            await SendRequestAsync<ChatRequest, ChatResponse>(new ChatRequest(
                user,
                text
            ));
        }

        public void ChatOneWay(string user, string text)
        {
            _ = SendRequestAsync<ChatRequest>(new ChatRequest(
                user,
                text
            ));
        }

        public async System.Threading.Tasks.Task PresenceAsync(string user, WebSocketLite.Examples.TradingDesk.Shared.Models.PresenceChange change)
        {
            await SendRequestAsync<PresenceRequest, PresenceResponse>(new PresenceRequest(
                user,
                change
            ));
        }

        public void PresenceOneWay(string user, WebSocketLite.Examples.TradingDesk.Shared.Models.PresenceChange change)
        {
            _ = SendRequestAsync<PresenceRequest>(new PresenceRequest(
                user,
                change
            ));
        }

        public async System.Threading.Tasks.Task NoticeAsync(string text)
        {
            await SendRequestAsync<NoticeRequest, NoticeResponse>(new NoticeRequest(
                text
            ));
        }

        public void NoticeOneWay(string text)
        {
            _ = SendRequestAsync<NoticeRequest>(new NoticeRequest(
                text
            ));
        }

        /// <summary>Dispatches an incoming notification or call to its event; other requests go to the base class.</summary>
        public override bool AcceptRequestReceived(RpcRequestEventArgs e)
        {
            switch (e.Request)
            {
                case JoinRequest request:
                {
                    var handler = _joinReceived;
                    if (handler is not null)
                    {
                        JoinEventArgs e2 = new JoinEventArgs(this, request, (JoinResponse?)e.Response, e.CancellationToken);
                        handler.Invoke(e2);
                        e.Response = e2.Response;
                    }
                    return true;
                }

                case LeaveRequest request:
                {
                    var handler = _leaveReceived;
                    if (handler is not null)
                    {
                        LeaveEventArgs e2 = new LeaveEventArgs(this, request, (LeaveResponse?)e.Response, e.CancellationToken);
                        handler.Invoke(e2);
                        e.Response = e2.Response;
                    }
                    return true;
                }

                case TradersRequest request:
                {
                    var handler = _tradersReceived;
                    if (handler is not null)
                    {
                        TradersEventArgs e2 = new TradersEventArgs(this, request, (TradersResponse?)e.Response, e.CancellationToken);
                        handler.Invoke(e2);
                        e.Response = e2.Response;
                    }
                    return true;
                }

                case SayRequest request:
                {
                    var handler = _sayReceived;
                    if (handler is not null)
                    {
                        SayEventArgs e2 = new SayEventArgs(this, request, (SayResponse?)e.Response, e.CancellationToken);
                        handler.Invoke(e2);
                        e.Response = e2.Response;
                    }
                    return true;
                }

                case PrintRequest request:
                {
                    var handler = _printReceived;
                    if (handler is not null)
                    {
                        PrintEventArgs e2 = new PrintEventArgs(this, request, (PrintResponse?)e.Response, e.CancellationToken);
                        handler.Invoke(e2);
                        e.Response = e2.Response;
                    }
                    return true;
                }

                case ChatRequest request:
                {
                    var handler = _chatReceived;
                    if (handler is not null)
                    {
                        ChatEventArgs e2 = new ChatEventArgs(this, request, (ChatResponse?)e.Response, e.CancellationToken);
                        handler.Invoke(e2);
                        e.Response = e2.Response;
                    }
                    return true;
                }

                case PresenceRequest request:
                {
                    var handler = _presenceReceived;
                    if (handler is not null)
                    {
                        PresenceEventArgs e2 = new PresenceEventArgs(this, request, (PresenceResponse?)e.Response, e.CancellationToken);
                        handler.Invoke(e2);
                        e.Response = e2.Response;
                    }
                    return true;
                }

                case NoticeRequest request:
                {
                    var handler = _noticeReceived;
                    if (handler is not null)
                    {
                        NoticeEventArgs e2 = new NoticeEventArgs(this, request, (NoticeResponse?)e.Response, e.CancellationToken);
                        handler.Invoke(e2);
                        e.Response = e2.Response;
                    }
                    return true;
                }
            }

            return base.AcceptRequestReceived(e);
        }
    }

    /// <summary>
    /// Hosts the IFloor service on any endpoint: an RpcServer, an RpcClient, or both sides at once.
    /// <c>sender</c> in each method is the channel the call arrived on; <c>sender.Peer</c> is the connection, which
    /// can open proxies back to the caller. <see cref="Channels"/> holds the FloorProxy channels peers opened to this side.
    /// On a loopback link (RpcOptions.Loopback) the request a method receives is the caller's own object and the value it
    /// returns reaches the caller by reference: do not modify a request, or a returned value, once it is sent.
    /// </summary>
    public abstract class FloorBase : IRpcRequestHandler
    {
        /// <summary>The FloorProxy channels peers opened to this side, as a copy-on-write array: read it without a lock.</summary>
        protected FloorProxy[] Channels { get; private set; } = [];
        /// <summary>The channels, changed under <see cref="_channelsLock"/>; <see cref="Channels"/> is rebuilt from it.</summary>
        private readonly List<FloorProxy> _channels = new List<FloorProxy>();
        /// <summary>Guards <see cref="_channels"/>.</summary>
        private readonly object _channelsLock = new object();

        /// <summary>The endpoint this service is hosted on.</summary>
        protected IRpcEndpoint Endpoint { get; }

        /// <summary>
        /// The groups of this service (explicit by name, All, per user, filters and groups derived from them, and across the
        /// mesh with Groups.Mesh), kept current as its channels open, close, change user, drop with their link and come back
        /// with a reconnect.
        /// Pass a group to the group overloads, e.g. <c>JoinOneWay(group, ...)</c>.
        /// </summary>
        public RpcGroups Groups { get; }

        /// <summary>Hosts the service on <paramref name="endpoint"/> and starts tracking the channels its peers open.</summary>
        public FloorBase(IRpcEndpoint endpoint)
        {
            Endpoint = endpoint;
            Groups = new RpcGroups(typeof(FloorProxy), endpoint);
            endpoint.PeerConnected += Endpoint_PeerConnected;
            endpoint.PeerDisconnected += Endpoint_PeerDisconnected;
        }

        Type? IRpcRequestHandler.ChannelType => typeof(FloorProxy);

        Type[] IRpcRequestHandler.SupportedRequests => _supportedRequests;
        /// <summary>The request types this service handles.</summary>
        private static readonly Type[] _supportedRequests = [
            typeof(JoinRequest),
            typeof(LeaveRequest),
            typeof(TradersRequest),
            typeof(SayRequest),
            typeof(PrintRequest),
            typeof(ChatRequest),
            typeof(PresenceRequest),
            typeof(NoticeRequest)
        ];

        IRpcResponse? IRpcRequestHandler.ProcessRequest(RpcRequestContext context)
        {
            var channel = context.GetChannel<FloorProxy>();
            if (channel is null)
            {
                return null;
            }

            switch (context.Request)
            {
                case JoinRequest rx:
                {
                    Join(channel, rx, context.CancellationToken);
                    return JoinResponse.Empty;
                }

                case LeaveRequest rx:
                {
                    Leave(channel, rx, context.CancellationToken);
                    return LeaveResponse.Empty;
                }

                case TradersRequest rx:
                {
                    return new TradersResponse(Traders(channel, rx, context.CancellationToken));
                }

                case SayRequest rx:
                {
                    Say(channel, rx, context.CancellationToken);
                    return SayResponse.Empty;
                }

                case PrintRequest rx:
                {
                    Print(channel, rx, context.CancellationToken);
                    return PrintResponse.Empty;
                }

                case ChatRequest rx:
                {
                    Chat(channel, rx, context.CancellationToken);
                    return ChatResponse.Empty;
                }

                case PresenceRequest rx:
                {
                    Presence(channel, rx, context.CancellationToken);
                    return PresenceResponse.Empty;
                }

                case NoticeRequest rx:
                {
                    Notice(channel, rx, context.CancellationToken);
                    return NoticeResponse.Empty;
                }
            }

            return null;
        }

        async Task<IRpcResponse?> IRpcRequestHandler.ProcessRequestAsync(RpcRequestContext context)
        {
            var channel = context.GetChannel<FloorProxy>();
            if (channel is null)
            {
                return null;
            }

            switch (context.Request)
            {
                case JoinRequest rx:
                {
                    var task = JoinAsync(channel, rx, context.CancellationToken);
                    if (task != null)
                    {
                        await task;
                        return JoinResponse.Empty;
                    }
                    return null;
                }

                case LeaveRequest rx:
                {
                    var task = LeaveAsync(channel, rx, context.CancellationToken);
                    if (task != null)
                    {
                        await task;
                        return LeaveResponse.Empty;
                    }
                    return null;
                }

                case TradersRequest rx:
                {
                    var task = TradersAsync(channel, rx, context.CancellationToken);
                    if (task != null)
                    {
                        return new TradersResponse(await task);
                    }
                    return null;
                }

                case SayRequest rx:
                {
                    var task = SayAsync(channel, rx, context.CancellationToken);
                    if (task != null)
                    {
                        await task;
                        return SayResponse.Empty;
                    }
                    return null;
                }

                case PrintRequest rx:
                {
                    var task = PrintAsync(channel, rx, context.CancellationToken);
                    if (task != null)
                    {
                        await task;
                        return PrintResponse.Empty;
                    }
                    return null;
                }

                case ChatRequest rx:
                {
                    var task = ChatAsync(channel, rx, context.CancellationToken);
                    if (task != null)
                    {
                        await task;
                        return ChatResponse.Empty;
                    }
                    return null;
                }

                case PresenceRequest rx:
                {
                    var task = PresenceAsync(channel, rx, context.CancellationToken);
                    if (task != null)
                    {
                        await task;
                        return PresenceResponse.Empty;
                    }
                    return null;
                }

                case NoticeRequest rx:
                {
                    var task = NoticeAsync(channel, rx, context.CancellationToken);
                    if (task != null)
                    {
                        await task;
                        return NoticeResponse.Empty;
                    }
                    return null;
                }
            }

            return null;
        }

        /// <summary>Subscribes to the new peer's channels and raises <see cref="OnPeerConnected"/>.</summary>
        private void Endpoint_PeerConnected(RpcPeer peer)
        {
            peer.ChannelReserved += Peer_ChannelReserved;
            peer.ChannelReleased += Peer_ChannelReleased;

            OnPeerConnected(peer);
        }

        /// <summary>Adds an inbound FloorProxy channel to <see cref="Channels"/> and raises <see cref="OnChannelAdded"/>.</summary>
        private void Peer_ChannelReserved(RpcChannel channel)
        {
            // Only channels the remote side opened: those are the callers this service serves and broadcasts to.
            if (channel.IsInbound && channel is FloorProxy proxyChannel)
            {
                lock (_channelsLock)
                {
                    _channels.Add(proxyChannel);
                    Channels = _channels.ToArray();
                }

                Groups.OnChannelAdded(proxyChannel);

                OnChannelAdded(proxyChannel);
            }
        }

        /// <summary>Removes a released inbound channel from <see cref="Channels"/> and raises <see cref="OnChannelRemoved"/>.</summary>
        private void Peer_ChannelReleased(RpcChannel channel)
        {
            if (channel.IsInbound && channel is FloorProxy proxyChannel)
            {
                bool removed;
                lock (_channelsLock)
                {
                    removed = _channels.Remove(proxyChannel);
                    if (removed)
                    {
                        Channels = _channels.ToArray();
                    }
                }

                if (removed)
                {
                    Groups.OnChannelReleased(proxyChannel);
                    OnChannelRemoved(proxyChannel);
                }
            }
        }

        /// <summary>Called when a peer connects to the endpoint. Does nothing by default.</summary>
        protected virtual void OnPeerConnected(RpcPeer peer)
        {
        }

        /// <summary>Called when a peer opened a FloorProxy channel to this side. Does nothing by default.</summary>
        protected virtual void OnChannelAdded(FloorProxy channel)
        {
        }

        /// <summary>Unsubscribes from the peer and raises <see cref="OnPeerDisconnected"/>.</summary>
        private void Endpoint_PeerDisconnected(RpcPeer peer, DisconnectReason reason)
        {
            peer.ChannelReserved -= Peer_ChannelReserved;
            peer.ChannelReleased -= Peer_ChannelReleased;

            OnPeerDisconnected(peer, reason);
        }

        /// <summary>Called when a peer's link ended. Does nothing by default.</summary>
        protected virtual void OnPeerDisconnected(RpcPeer peer, DisconnectReason reason)
        {
        }

        /// <summary>Called when a channel left <see cref="Channels"/> (released or its link lost). Does nothing by default.</summary>
        protected virtual void OnChannelRemoved(FloorProxy channel)
        {
        }


        /// <summary>Handles Join synchronously. Called when JoinAsync returns null (its default): override one of the two.</summary>
        protected virtual void Join(FloorProxy sender, JoinRequest request, CancellationToken cancellationToken)
        {
        }

        /// <summary>Handles Join asynchronously. Return null (the default) to have Join handle the call instead.</summary>
        protected virtual Task? JoinAsync(FloorProxy sender, JoinRequest request, CancellationToken cancellationToken)
        {
            return null;
        }

        /// <summary>Handles Leave synchronously. Called when LeaveAsync returns null (its default): override one of the two.</summary>
        protected virtual void Leave(FloorProxy sender, LeaveRequest request, CancellationToken cancellationToken)
        {
        }

        /// <summary>Handles Leave asynchronously. Return null (the default) to have Leave handle the call instead.</summary>
        protected virtual Task? LeaveAsync(FloorProxy sender, LeaveRequest request, CancellationToken cancellationToken)
        {
            return null;
        }

        /// <summary>Handles Traders synchronously. Called when TradersAsync returns null (its default): override one of the two.</summary>
        protected virtual string[] Traders(FloorProxy sender, TradersRequest request, CancellationToken cancellationToken)
        {
            return default(string[])!;
        }

        /// <summary>Handles Traders asynchronously. Return null (the default) to have Traders handle the call instead.</summary>
        protected virtual Task<string[]>? TradersAsync(FloorProxy sender, TradersRequest request, CancellationToken cancellationToken)
        {
            return null;
        }

        /// <summary>Handles Say synchronously. Called when SayAsync returns null (its default): override one of the two.</summary>
        protected virtual void Say(FloorProxy sender, SayRequest request, CancellationToken cancellationToken)
        {
        }

        /// <summary>Handles Say asynchronously. Return null (the default) to have Say handle the call instead.</summary>
        protected virtual Task? SayAsync(FloorProxy sender, SayRequest request, CancellationToken cancellationToken)
        {
            return null;
        }

        /// <summary>Handles Print synchronously. Called when PrintAsync returns null (its default): override one of the two.</summary>
        protected virtual void Print(FloorProxy sender, PrintRequest request, CancellationToken cancellationToken)
        {
        }

        /// <summary>Handles Print asynchronously. Return null (the default) to have Print handle the call instead.</summary>
        protected virtual Task? PrintAsync(FloorProxy sender, PrintRequest request, CancellationToken cancellationToken)
        {
            return null;
        }

        /// <summary>Handles Chat synchronously. Called when ChatAsync returns null (its default): override one of the two.</summary>
        protected virtual void Chat(FloorProxy sender, ChatRequest request, CancellationToken cancellationToken)
        {
        }

        /// <summary>Handles Chat asynchronously. Return null (the default) to have Chat handle the call instead.</summary>
        protected virtual Task? ChatAsync(FloorProxy sender, ChatRequest request, CancellationToken cancellationToken)
        {
            return null;
        }

        /// <summary>Handles Presence synchronously. Called when PresenceAsync returns null (its default): override one of the two.</summary>
        protected virtual void Presence(FloorProxy sender, PresenceRequest request, CancellationToken cancellationToken)
        {
        }

        /// <summary>Handles Presence asynchronously. Return null (the default) to have Presence handle the call instead.</summary>
        protected virtual Task? PresenceAsync(FloorProxy sender, PresenceRequest request, CancellationToken cancellationToken)
        {
            return null;
        }

        /// <summary>Handles Notice synchronously. Called when NoticeAsync returns null (its default): override one of the two.</summary>
        protected virtual void Notice(FloorProxy sender, NoticeRequest request, CancellationToken cancellationToken)
        {
        }

        /// <summary>Handles Notice asynchronously. Return null (the default) to have Notice handle the call instead.</summary>
        protected virtual Task? NoticeAsync(FloorProxy sender, NoticeRequest request, CancellationToken cancellationToken)
        {
            return null;
        }

        /// <summary>Sends Join one-way to every member of <paramref name="group"/>: serialized once, queued on each member's link.</summary>
        public void JoinOneWay(RpcGroupTarget group, bool resumed)
        {
            Groups.Send(group, new JoinRequest(
                resumed
            ), RpcMethodFlags.None);
        }

        /// <summary>Sends Leave one-way to every member of <paramref name="group"/>: serialized once, queued on each member's link.</summary>
        public void LeaveOneWay(RpcGroupTarget group)
        {
            Groups.Send(group, new LeaveRequest(), RpcMethodFlags.None);
        }

        /// <summary>Sends Say one-way to every member of <paramref name="group"/>: serialized once, queued on each member's link.</summary>
        public void SayOneWay(RpcGroupTarget group, string text)
        {
            Groups.Send(group, new SayRequest(
                text
            ), RpcMethodFlags.None);
        }

        /// <summary>Sends Print one-way to every member of <paramref name="group"/>: serialized once, queued on each member's link.</summary>
        public void PrintOneWay(RpcGroupTarget group, WebSocketLite.Examples.TradingDesk.Shared.Models.TapePrint print)
        {
            Groups.Send(group, new PrintRequest(
                print
            ), RpcMethodFlags.None);
        }

        /// <summary>Sends Chat one-way to every member of <paramref name="group"/>: serialized once, queued on each member's link.</summary>
        public void ChatOneWay(RpcGroupTarget group, string user, string text)
        {
            Groups.Send(group, new ChatRequest(
                user,
                text
            ), RpcMethodFlags.None);
        }

        /// <summary>Sends Presence one-way to every member of <paramref name="group"/>: serialized once, queued on each member's link.</summary>
        public void PresenceOneWay(RpcGroupTarget group, string user, WebSocketLite.Examples.TradingDesk.Shared.Models.PresenceChange change)
        {
            Groups.Send(group, new PresenceRequest(
                user,
                change
            ), RpcMethodFlags.None);
        }

        /// <summary>Sends Notice one-way to every member of <paramref name="group"/>: serialized once, queued on each member's link.</summary>
        public void NoticeOneWay(RpcGroupTarget group, string text)
        {
            Groups.Send(group, new NoticeRequest(
                text
            ), RpcMethodFlags.None);
        }

        /// <summary>
        /// Calls Join on every member of <paramref name="group"/> (serialized once, as a group send; on a mesh group, on
        /// every agent with members) and returns one reply per member: its result or its failure. Waits at most
        /// Groups.CallTimeout; members that have not answered by then are reported with a timeout.
        /// </summary>
        public System.Threading.Tasks.Task<RpcGroupReply<RpcNone>[]> JoinAsync(RpcGroupTarget group, bool resumed, CancellationToken cancellationToken = default)
        {
            return Groups.CallAsync<JoinRequest, JoinResponse, RpcNone>(group, new JoinRequest(
                resumed
            ), static _ => default(RpcNone), RpcMethodFlags.None, cancellationToken);
        }

        /// <summary>
        /// Calls Leave on every member of <paramref name="group"/> (serialized once, as a group send; on a mesh group, on
        /// every agent with members) and returns one reply per member: its result or its failure. Waits at most
        /// Groups.CallTimeout; members that have not answered by then are reported with a timeout.
        /// </summary>
        public System.Threading.Tasks.Task<RpcGroupReply<RpcNone>[]> LeaveAsync(RpcGroupTarget group, CancellationToken cancellationToken = default)
        {
            return Groups.CallAsync<LeaveRequest, LeaveResponse, RpcNone>(group, new LeaveRequest(), static _ => default(RpcNone), RpcMethodFlags.None, cancellationToken);
        }

        /// <summary>
        /// Calls Traders on every member of <paramref name="group"/> (serialized once, as a group send; on a mesh group, on
        /// every agent with members) and returns one reply per member: its result or its failure. Waits at most
        /// Groups.CallTimeout; members that have not answered by then are reported with a timeout.
        /// </summary>
        public System.Threading.Tasks.Task<RpcGroupReply<string[]>[]> TradersAsync(RpcGroupTarget group, CancellationToken cancellationToken = default)
        {
            return Groups.CallAsync<TradersRequest, TradersResponse, string[]>(group, new TradersRequest(), static response => response.Result, RpcMethodFlags.None, cancellationToken);
        }

        /// <summary>
        /// Calls Say on every member of <paramref name="group"/> (serialized once, as a group send; on a mesh group, on
        /// every agent with members) and returns one reply per member: its result or its failure. Waits at most
        /// Groups.CallTimeout; members that have not answered by then are reported with a timeout.
        /// </summary>
        public System.Threading.Tasks.Task<RpcGroupReply<RpcNone>[]> SayAsync(RpcGroupTarget group, string text, CancellationToken cancellationToken = default)
        {
            return Groups.CallAsync<SayRequest, SayResponse, RpcNone>(group, new SayRequest(
                text
            ), static _ => default(RpcNone), RpcMethodFlags.None, cancellationToken);
        }

        /// <summary>
        /// Calls Print on every member of <paramref name="group"/> (serialized once, as a group send; on a mesh group, on
        /// every agent with members) and returns one reply per member: its result or its failure. Waits at most
        /// Groups.CallTimeout; members that have not answered by then are reported with a timeout.
        /// </summary>
        public System.Threading.Tasks.Task<RpcGroupReply<RpcNone>[]> PrintAsync(RpcGroupTarget group, WebSocketLite.Examples.TradingDesk.Shared.Models.TapePrint print, CancellationToken cancellationToken = default)
        {
            return Groups.CallAsync<PrintRequest, PrintResponse, RpcNone>(group, new PrintRequest(
                print
            ), static _ => default(RpcNone), RpcMethodFlags.None, cancellationToken);
        }

        /// <summary>
        /// Calls Chat on every member of <paramref name="group"/> (serialized once, as a group send; on a mesh group, on
        /// every agent with members) and returns one reply per member: its result or its failure. Waits at most
        /// Groups.CallTimeout; members that have not answered by then are reported with a timeout.
        /// </summary>
        public System.Threading.Tasks.Task<RpcGroupReply<RpcNone>[]> ChatAsync(RpcGroupTarget group, string user, string text, CancellationToken cancellationToken = default)
        {
            return Groups.CallAsync<ChatRequest, ChatResponse, RpcNone>(group, new ChatRequest(
                user,
                text
            ), static _ => default(RpcNone), RpcMethodFlags.None, cancellationToken);
        }

        /// <summary>
        /// Calls Presence on every member of <paramref name="group"/> (serialized once, as a group send; on a mesh group, on
        /// every agent with members) and returns one reply per member: its result or its failure. Waits at most
        /// Groups.CallTimeout; members that have not answered by then are reported with a timeout.
        /// </summary>
        public System.Threading.Tasks.Task<RpcGroupReply<RpcNone>[]> PresenceAsync(RpcGroupTarget group, string user, WebSocketLite.Examples.TradingDesk.Shared.Models.PresenceChange change, CancellationToken cancellationToken = default)
        {
            return Groups.CallAsync<PresenceRequest, PresenceResponse, RpcNone>(group, new PresenceRequest(
                user,
                change
            ), static _ => default(RpcNone), RpcMethodFlags.None, cancellationToken);
        }

        /// <summary>
        /// Calls Notice on every member of <paramref name="group"/> (serialized once, as a group send; on a mesh group, on
        /// every agent with members) and returns one reply per member: its result or its failure. Waits at most
        /// Groups.CallTimeout; members that have not answered by then are reported with a timeout.
        /// </summary>
        public System.Threading.Tasks.Task<RpcGroupReply<RpcNone>[]> NoticeAsync(RpcGroupTarget group, string text, CancellationToken cancellationToken = default)
        {
            return Groups.CallAsync<NoticeRequest, NoticeResponse, RpcNone>(group, new NoticeRequest(
                text
            ), static _ => default(RpcNone), RpcMethodFlags.None, cancellationToken);
        }

        /// <summary>The members of <paramref name="group"/> as an IFloorBroadcast, for code written against that interface (one channel or a group).</summary>
        public FloorGroupTarget ForGroup(RpcGroupTarget group)
        {
            return new FloorGroupTarget(Groups, group);
        }

    }
    /// <summary>The members of a group of the IFloor service as an IFloorBroadcast (see FloorBase.ForGroup).</summary>
    public sealed class FloorGroupTarget : IFloorBroadcast
    {
        /// <summary>The groups this target sends through.</summary>
        private readonly RpcGroups _groups;
        /// <summary>The group or per-send target.</summary>
        private readonly RpcGroupTarget _target;

        /// <summary>A target for <paramref name="target"/> of <paramref name="groups"/>; normally made by FloorBase.ForGroup.</summary>
        public FloorGroupTarget(RpcGroups groups, RpcGroupTarget target)
        {
            _groups = groups;
            _target = target;
        }

        /// <summary>The group this target sends to.</summary>
        public RpcGroupTarget Target => _target;

        public void JoinOneWay(bool resumed)
        {
            _groups.Send(_target, new JoinRequest(
                resumed
            ), RpcMethodFlags.None);
        }

        public void LeaveOneWay()
        {
            _groups.Send(_target, new LeaveRequest(), RpcMethodFlags.None);
        }

        public void SayOneWay(string text)
        {
            _groups.Send(_target, new SayRequest(
                text
            ), RpcMethodFlags.None);
        }

        public void PrintOneWay(WebSocketLite.Examples.TradingDesk.Shared.Models.TapePrint print)
        {
            _groups.Send(_target, new PrintRequest(
                print
            ), RpcMethodFlags.None);
        }

        public void ChatOneWay(string user, string text)
        {
            _groups.Send(_target, new ChatRequest(
                user,
                text
            ), RpcMethodFlags.None);
        }

        public void PresenceOneWay(string user, WebSocketLite.Examples.TradingDesk.Shared.Models.PresenceChange change)
        {
            _groups.Send(_target, new PresenceRequest(
                user,
                change
            ), RpcMethodFlags.None);
        }

        public void NoticeOneWay(string text)
        {
            _groups.Send(_target, new NoticeRequest(
                text
            ), RpcMethodFlags.None);
        }
    }

    [global::MemoryPack.MemoryPackable]
    /// <summary>The request of Join. Once sent it must not be modified by either side: on a loopback link it is passed by reference.</summary>
    public sealed partial class JoinRequest : IRpcRequest
    {
        public readonly bool Resumed;

        [global::MemoryPack.MemoryPackConstructor]
        public JoinRequest(bool resumed)
        {
            Resumed = resumed;
        }

        /// <summary>For logs: the type and every parameter.</summary>
        public override string ToString()
        {
            StringBuilder sb = new();
            sb.Append($"Type: {nameof(JoinRequest)}");
            sb.Append($"; {nameof(Resumed)}: {Resumed}");

            return sb.ToString();
        }
    }

    [global::MemoryPack.MemoryPackable]
    /// <summary>The response of Join. Once returned it must not be modified by either side: on a loopback link it is passed by reference.</summary>
    public sealed partial class JoinResponse : IRpcResponse
    {

        [global::MemoryPack.MemoryPackConstructor]
        public JoinResponse()
        {
        }

        /// <summary>The one instance: the response carries nothing, so handlers answer with it instead of allocating one per call.</summary>
        public static readonly JoinResponse Empty = new();

        /// <summary>For logs: the type and every result.</summary>
        public override string ToString()
        {
            return $"Type: {nameof(JoinResponse)}";
        }
    }

    /// <summary>An incoming Join call raised by FloorProxy.JoinReceived.</summary>
    public sealed class JoinEventArgs
    {
        /// <summary>The channel the call arrived on.</summary>
        public readonly FloorProxy Sender;

        /// <summary>The request.</summary>
        public readonly JoinRequest Request;

        /// <summary>Cancelled when the link ends.</summary>
        public readonly CancellationToken CancellationToken;

        /// <summary>The answer to send back; null sends an empty answer.</summary>
        public JoinResponse? Response;

        /// <summary>The arguments of one incoming call.</summary>
        public JoinEventArgs(FloorProxy sender, JoinRequest request, JoinResponse? response, CancellationToken cancellationToken)
        {
            Sender = sender;
            Request = request;
            Response = response;
            CancellationToken = cancellationToken;
        }
    }

    /// <summary>Handles an incoming Join call (see JoinEventArgs).</summary>
    public delegate void JoinDelegate(JoinEventArgs e);

    [global::MemoryPack.MemoryPackable]
    /// <summary>The request of Leave. Once sent it must not be modified by either side: on a loopback link it is passed by reference.</summary>
    public sealed partial class LeaveRequest : IRpcRequest
    {

        [global::MemoryPack.MemoryPackConstructor]
        public LeaveRequest()
        {
        }

        /// <summary>For logs: the type and every parameter.</summary>
        public override string ToString()
        {
            return $"Type: {nameof(LeaveRequest)}";
        }
    }

    [global::MemoryPack.MemoryPackable]
    /// <summary>The response of Leave. Once returned it must not be modified by either side: on a loopback link it is passed by reference.</summary>
    public sealed partial class LeaveResponse : IRpcResponse
    {

        [global::MemoryPack.MemoryPackConstructor]
        public LeaveResponse()
        {
        }

        /// <summary>The one instance: the response carries nothing, so handlers answer with it instead of allocating one per call.</summary>
        public static readonly LeaveResponse Empty = new();

        /// <summary>For logs: the type and every result.</summary>
        public override string ToString()
        {
            return $"Type: {nameof(LeaveResponse)}";
        }
    }

    /// <summary>An incoming Leave call raised by FloorProxy.LeaveReceived.</summary>
    public sealed class LeaveEventArgs
    {
        /// <summary>The channel the call arrived on.</summary>
        public readonly FloorProxy Sender;

        /// <summary>The request.</summary>
        public readonly LeaveRequest Request;

        /// <summary>Cancelled when the link ends.</summary>
        public readonly CancellationToken CancellationToken;

        /// <summary>The answer to send back; null sends an empty answer.</summary>
        public LeaveResponse? Response;

        /// <summary>The arguments of one incoming call.</summary>
        public LeaveEventArgs(FloorProxy sender, LeaveRequest request, LeaveResponse? response, CancellationToken cancellationToken)
        {
            Sender = sender;
            Request = request;
            Response = response;
            CancellationToken = cancellationToken;
        }
    }

    /// <summary>Handles an incoming Leave call (see LeaveEventArgs).</summary>
    public delegate void LeaveDelegate(LeaveEventArgs e);

    [global::MemoryPack.MemoryPackable]
    /// <summary>The request of Traders. Once sent it must not be modified by either side: on a loopback link it is passed by reference.</summary>
    public sealed partial class TradersRequest : IRpcRequest
    {

        [global::MemoryPack.MemoryPackConstructor]
        public TradersRequest()
        {
        }

        /// <summary>For logs: the type and every parameter.</summary>
        public override string ToString()
        {
            return $"Type: {nameof(TradersRequest)}";
        }
    }

    [global::MemoryPack.MemoryPackable]
    /// <summary>The response of Traders. Once returned it must not be modified by either side: on a loopback link it is passed by reference.</summary>
    public sealed partial class TradersResponse : IRpcResponse
    {
        public readonly string[] Result;

        private static readonly WebSocketLite.Shared.StringFormatterItemsListAttribute _resultFormatter = new("; ", "(Empty)", "(Null)", 2147483647);

        [global::MemoryPack.MemoryPackConstructor]
        public TradersResponse(string[] result)
        {
            Result = result;
        }

        /// <summary>For logs: the type and every result.</summary>
        public override string ToString()
        {
            StringBuilder sb = new();
            sb.Append($"Type: {nameof(TradersResponse)}");
            sb.Append($"; {nameof(Result)}: {_resultFormatter.Format(Result)}");

            return sb.ToString();
        }
    }

    /// <summary>An incoming Traders call raised by FloorProxy.TradersReceived.</summary>
    public sealed class TradersEventArgs
    {
        /// <summary>The channel the call arrived on.</summary>
        public readonly FloorProxy Sender;

        /// <summary>The request.</summary>
        public readonly TradersRequest Request;

        /// <summary>Cancelled when the link ends.</summary>
        public readonly CancellationToken CancellationToken;

        /// <summary>The answer to send back; null sends an empty answer.</summary>
        public TradersResponse? Response;

        /// <summary>The arguments of one incoming call.</summary>
        public TradersEventArgs(FloorProxy sender, TradersRequest request, TradersResponse? response, CancellationToken cancellationToken)
        {
            Sender = sender;
            Request = request;
            Response = response;
            CancellationToken = cancellationToken;
        }
    }

    /// <summary>Handles an incoming Traders call (see TradersEventArgs).</summary>
    public delegate void TradersDelegate(TradersEventArgs e);

    [global::MemoryPack.MemoryPackable]
    /// <summary>The request of Say. Once sent it must not be modified by either side: on a loopback link it is passed by reference.</summary>
    public sealed partial class SayRequest : IRpcRequest
    {
        public readonly string Text;

        private static readonly WebSocketLite.Shared.StringFormatterTextAttribute _textFormatter = new(80, "(Null)", false);

        [global::MemoryPack.MemoryPackConstructor]
        public SayRequest(string text)
        {
            Text = text;
        }

        /// <summary>For logs: the type and every parameter.</summary>
        public override string ToString()
        {
            StringBuilder sb = new();
            sb.Append($"Type: {nameof(SayRequest)}");
            sb.Append($"; {nameof(Text)}: {_textFormatter.Format(Text)}");

            return sb.ToString();
        }
    }

    [global::MemoryPack.MemoryPackable]
    /// <summary>The response of Say. Once returned it must not be modified by either side: on a loopback link it is passed by reference.</summary>
    public sealed partial class SayResponse : IRpcResponse
    {

        [global::MemoryPack.MemoryPackConstructor]
        public SayResponse()
        {
        }

        /// <summary>The one instance: the response carries nothing, so handlers answer with it instead of allocating one per call.</summary>
        public static readonly SayResponse Empty = new();

        /// <summary>For logs: the type and every result.</summary>
        public override string ToString()
        {
            return $"Type: {nameof(SayResponse)}";
        }
    }

    /// <summary>An incoming Say call raised by FloorProxy.SayReceived.</summary>
    public sealed class SayEventArgs
    {
        /// <summary>The channel the call arrived on.</summary>
        public readonly FloorProxy Sender;

        /// <summary>The request.</summary>
        public readonly SayRequest Request;

        /// <summary>Cancelled when the link ends.</summary>
        public readonly CancellationToken CancellationToken;

        /// <summary>The answer to send back; null sends an empty answer.</summary>
        public SayResponse? Response;

        /// <summary>The arguments of one incoming call.</summary>
        public SayEventArgs(FloorProxy sender, SayRequest request, SayResponse? response, CancellationToken cancellationToken)
        {
            Sender = sender;
            Request = request;
            Response = response;
            CancellationToken = cancellationToken;
        }
    }

    /// <summary>Handles an incoming Say call (see SayEventArgs).</summary>
    public delegate void SayDelegate(SayEventArgs e);

    [global::MemoryPack.MemoryPackable]
    /// <summary>The request of Print. Once sent it must not be modified by either side: on a loopback link it is passed by reference.</summary>
    public sealed partial class PrintRequest : IRpcRequest
    {
        public readonly WebSocketLite.Examples.TradingDesk.Shared.Models.TapePrint Print;

        [global::MemoryPack.MemoryPackConstructor]
        public PrintRequest(WebSocketLite.Examples.TradingDesk.Shared.Models.TapePrint print)
        {
            Print = print;
        }

        /// <summary>For logs: the type and every parameter.</summary>
        public override string ToString()
        {
            StringBuilder sb = new();
            sb.Append($"Type: {nameof(PrintRequest)}");
            sb.Append($"; {nameof(Print)}: {Print}");

            return sb.ToString();
        }
    }

    [global::MemoryPack.MemoryPackable]
    /// <summary>The response of Print. Once returned it must not be modified by either side: on a loopback link it is passed by reference.</summary>
    public sealed partial class PrintResponse : IRpcResponse
    {

        [global::MemoryPack.MemoryPackConstructor]
        public PrintResponse()
        {
        }

        /// <summary>The one instance: the response carries nothing, so handlers answer with it instead of allocating one per call.</summary>
        public static readonly PrintResponse Empty = new();

        /// <summary>For logs: the type and every result.</summary>
        public override string ToString()
        {
            return $"Type: {nameof(PrintResponse)}";
        }
    }

    /// <summary>An incoming Print call raised by FloorProxy.PrintReceived.</summary>
    public sealed class PrintEventArgs
    {
        /// <summary>The channel the call arrived on.</summary>
        public readonly FloorProxy Sender;

        /// <summary>The request.</summary>
        public readonly PrintRequest Request;

        /// <summary>Cancelled when the link ends.</summary>
        public readonly CancellationToken CancellationToken;

        /// <summary>The answer to send back; null sends an empty answer.</summary>
        public PrintResponse? Response;

        /// <summary>The arguments of one incoming call.</summary>
        public PrintEventArgs(FloorProxy sender, PrintRequest request, PrintResponse? response, CancellationToken cancellationToken)
        {
            Sender = sender;
            Request = request;
            Response = response;
            CancellationToken = cancellationToken;
        }
    }

    /// <summary>Handles an incoming Print call (see PrintEventArgs).</summary>
    public delegate void PrintDelegate(PrintEventArgs e);

    [global::MemoryPack.MemoryPackable]
    /// <summary>The request of Chat. Once sent it must not be modified by either side: on a loopback link it is passed by reference.</summary>
    public sealed partial class ChatRequest : IRpcRequest
    {
        public readonly string User;

        public readonly string Text;

        private static readonly WebSocketLite.Shared.StringFormatterTextAttribute _textFormatter = new(80, "(Null)", false);

        [global::MemoryPack.MemoryPackConstructor]
        public ChatRequest(string user, string text)
        {
            User = user;
            Text = text;
        }

        /// <summary>For logs: the type and every parameter.</summary>
        public override string ToString()
        {
            StringBuilder sb = new();
            sb.Append($"Type: {nameof(ChatRequest)}");
            sb.Append($"; {nameof(User)}: {User}");
            sb.Append($"; {nameof(Text)}: {_textFormatter.Format(Text)}");

            return sb.ToString();
        }
    }

    [global::MemoryPack.MemoryPackable]
    /// <summary>The response of Chat. Once returned it must not be modified by either side: on a loopback link it is passed by reference.</summary>
    public sealed partial class ChatResponse : IRpcResponse
    {

        [global::MemoryPack.MemoryPackConstructor]
        public ChatResponse()
        {
        }

        /// <summary>The one instance: the response carries nothing, so handlers answer with it instead of allocating one per call.</summary>
        public static readonly ChatResponse Empty = new();

        /// <summary>For logs: the type and every result.</summary>
        public override string ToString()
        {
            return $"Type: {nameof(ChatResponse)}";
        }
    }

    /// <summary>An incoming Chat call raised by FloorProxy.ChatReceived.</summary>
    public sealed class ChatEventArgs
    {
        /// <summary>The channel the call arrived on.</summary>
        public readonly FloorProxy Sender;

        /// <summary>The request.</summary>
        public readonly ChatRequest Request;

        /// <summary>Cancelled when the link ends.</summary>
        public readonly CancellationToken CancellationToken;

        /// <summary>The answer to send back; null sends an empty answer.</summary>
        public ChatResponse? Response;

        /// <summary>The arguments of one incoming call.</summary>
        public ChatEventArgs(FloorProxy sender, ChatRequest request, ChatResponse? response, CancellationToken cancellationToken)
        {
            Sender = sender;
            Request = request;
            Response = response;
            CancellationToken = cancellationToken;
        }
    }

    /// <summary>Handles an incoming Chat call (see ChatEventArgs).</summary>
    public delegate void ChatDelegate(ChatEventArgs e);

    [global::MemoryPack.MemoryPackable]
    /// <summary>The request of Presence. Once sent it must not be modified by either side: on a loopback link it is passed by reference.</summary>
    public sealed partial class PresenceRequest : IRpcRequest
    {
        public readonly string User;

        public readonly WebSocketLite.Examples.TradingDesk.Shared.Models.PresenceChange Change;

        [global::MemoryPack.MemoryPackConstructor]
        public PresenceRequest(string user, WebSocketLite.Examples.TradingDesk.Shared.Models.PresenceChange change)
        {
            User = user;
            Change = change;
        }

        /// <summary>For logs: the type and every parameter.</summary>
        public override string ToString()
        {
            StringBuilder sb = new();
            sb.Append($"Type: {nameof(PresenceRequest)}");
            sb.Append($"; {nameof(User)}: {User}");
            sb.Append($"; {nameof(Change)}: {Change}");

            return sb.ToString();
        }
    }

    [global::MemoryPack.MemoryPackable]
    /// <summary>The response of Presence. Once returned it must not be modified by either side: on a loopback link it is passed by reference.</summary>
    public sealed partial class PresenceResponse : IRpcResponse
    {

        [global::MemoryPack.MemoryPackConstructor]
        public PresenceResponse()
        {
        }

        /// <summary>The one instance: the response carries nothing, so handlers answer with it instead of allocating one per call.</summary>
        public static readonly PresenceResponse Empty = new();

        /// <summary>For logs: the type and every result.</summary>
        public override string ToString()
        {
            return $"Type: {nameof(PresenceResponse)}";
        }
    }

    /// <summary>An incoming Presence call raised by FloorProxy.PresenceReceived.</summary>
    public sealed class PresenceEventArgs
    {
        /// <summary>The channel the call arrived on.</summary>
        public readonly FloorProxy Sender;

        /// <summary>The request.</summary>
        public readonly PresenceRequest Request;

        /// <summary>Cancelled when the link ends.</summary>
        public readonly CancellationToken CancellationToken;

        /// <summary>The answer to send back; null sends an empty answer.</summary>
        public PresenceResponse? Response;

        /// <summary>The arguments of one incoming call.</summary>
        public PresenceEventArgs(FloorProxy sender, PresenceRequest request, PresenceResponse? response, CancellationToken cancellationToken)
        {
            Sender = sender;
            Request = request;
            Response = response;
            CancellationToken = cancellationToken;
        }
    }

    /// <summary>Handles an incoming Presence call (see PresenceEventArgs).</summary>
    public delegate void PresenceDelegate(PresenceEventArgs e);

    [global::MemoryPack.MemoryPackable]
    /// <summary>The request of Notice. Once sent it must not be modified by either side: on a loopback link it is passed by reference.</summary>
    public sealed partial class NoticeRequest : IRpcRequest
    {
        public readonly string Text;

        private static readonly WebSocketLite.Shared.StringFormatterTextAttribute _textFormatter = new(120, "(Null)", false);

        [global::MemoryPack.MemoryPackConstructor]
        public NoticeRequest(string text)
        {
            Text = text;
        }

        /// <summary>For logs: the type and every parameter.</summary>
        public override string ToString()
        {
            StringBuilder sb = new();
            sb.Append($"Type: {nameof(NoticeRequest)}");
            sb.Append($"; {nameof(Text)}: {_textFormatter.Format(Text)}");

            return sb.ToString();
        }
    }

    [global::MemoryPack.MemoryPackable]
    /// <summary>The response of Notice. Once returned it must not be modified by either side: on a loopback link it is passed by reference.</summary>
    public sealed partial class NoticeResponse : IRpcResponse
    {

        [global::MemoryPack.MemoryPackConstructor]
        public NoticeResponse()
        {
        }

        /// <summary>The one instance: the response carries nothing, so handlers answer with it instead of allocating one per call.</summary>
        public static readonly NoticeResponse Empty = new();

        /// <summary>For logs: the type and every result.</summary>
        public override string ToString()
        {
            return $"Type: {nameof(NoticeResponse)}";
        }
    }

    /// <summary>An incoming Notice call raised by FloorProxy.NoticeReceived.</summary>
    public sealed class NoticeEventArgs
    {
        /// <summary>The channel the call arrived on.</summary>
        public readonly FloorProxy Sender;

        /// <summary>The request.</summary>
        public readonly NoticeRequest Request;

        /// <summary>Cancelled when the link ends.</summary>
        public readonly CancellationToken CancellationToken;

        /// <summary>The answer to send back; null sends an empty answer.</summary>
        public NoticeResponse? Response;

        /// <summary>The arguments of one incoming call.</summary>
        public NoticeEventArgs(FloorProxy sender, NoticeRequest request, NoticeResponse? response, CancellationToken cancellationToken)
        {
            Sender = sender;
            Request = request;
            Response = response;
            CancellationToken = cancellationToken;
        }
    }

    /// <summary>Handles an incoming Notice call (see NoticeEventArgs).</summary>
    public delegate void NoticeDelegate(NoticeEventArgs e);
}