#nullable enable

using System.Diagnostics.CodeAnalysis;
using System.Text;
using WebSocketLite;
using WebSocketLite.Client;
using WebSocketLite.Server;
using WebSocketLite.Shared;

namespace WebSocketLite.Examples.GettingStarted.Shared
{
    /// <summary>
    /// The one-way calls of the IDemoService service. Implemented by DemoServiceProxy (one channel) and by
    /// DemoServiceGroupTarget (every member of a group), so code that pushes can take either, and be tested with a double.
    /// </summary>
    public interface IDemoServiceBroadcast
    {
        void SendMessageOneWay(string text);

        void MessageOneWay(string user, string text);
    }

    /// <summary>
    /// The calls that DemoServiceProxy makes on the remote IDemoService service: only the members the service
    /// includes (its own methods and the inherited ones selected by Inherited / RpcInclude / RpcExclude), so a member left
    /// out cannot be called. Implemented by DemoServiceProxy; use it for code that only calls the service, and for test doubles.
    /// </summary>
    public interface IDemoServiceRemote
    {
        System.Threading.Tasks.Task<string?> AuthenticateAsync(string userName, string password);

        void AuthenticateOneWay(string userName, string password);

        System.Threading.Tasks.Task SendMessageAsync(string text);

        void SendMessageOneWay(string text);

        System.Threading.Tasks.Task MessageAsync(string user, string text);

        void MessageOneWay(string user, string text);

        System.Threading.Tasks.Task<(string? UpperCase, string? LowerCase)> GetUpperLowerCaseAsync(string text);

        void GetUpperLowerCaseOneWay(string text);

        System.Threading.Tasks.Task<(string Symbol, double Price, System.DateTime Timestamp)> GetPriceAsync(string symbol);

        void GetPriceOneWay(string symbol);

        System.Threading.Tasks.Task<int> SumAsync(int a, int b, int c);

        void SumOneWay(int a, int b, int c);

        System.Threading.Tasks.Task<long> UploadAsync(string fileName, byte[] data);

        void UploadOneWay(string fileName, byte[] data);
    }

    /// <summary>
    /// Calls the IDemoService service on the other side of a channel, and raises the XxxReceived events for calls
    /// the other side makes on it. The same proxy works on a socket link and on an in-memory loopback link to an endpoint
    /// in this process (RpcOptions.Loopback), where requests and responses are passed by reference without serialization:
    /// once sent, a request must not be modified by either side, nor a response once returned.
    /// </summary>
    public sealed class DemoServiceProxy : RpcChannel, IRpcProxy, IDemoServiceRemote, IDemoServiceBroadcast
    {
        /// <summary>The codes of this service's methods in its assembly's contract layout (for reference and logs): the request
        /// of a method has id 2 * code and its response 2 * code + 1, offset by the assembly's start. Codes follow the order of
        /// service and method names, so adding or removing a method can renumber others: both sides must be built from the same contracts.</summary>
        public enum Methods : ushort
        {
            Authenticate = 0,
            GetPrice = 1,
            GetUpperLowerCase = 2,
            Message = 3,
            SendMessage = 4,
            Sum = 5,
            Upload = 6,
        }

        public event AuthenticateDelegate? AuthenticateReceived
        {
            add
            {
                // Register first so a push that arrives right after the subscribe is not missed.
                // The subscribe is a one-way send (queued synchronously, no thread hop), sent once per event and
                // again whenever the channel is restored on a new link.
                _authenticateReceived += value;
                SubscribeEvent("Authenticate");
            }
            remove
            {
                _authenticateReceived -= value;
                if (_authenticateReceived is null)
                {
                    UnsubscribeEvent("Authenticate");
                }
            }
        }
        /// <summary>Handlers of incoming Authenticate calls; the proxy subscribes to the call on the peer while this has handlers.</summary>
        private event AuthenticateDelegate? _authenticateReceived;

        public event SendMessageDelegate? SendMessageReceived
        {
            add
            {
                // Register first so a push that arrives right after the subscribe is not missed.
                // The subscribe is a one-way send (queued synchronously, no thread hop), sent once per event and
                // again whenever the channel is restored on a new link.
                _sendMessageReceived += value;
                SubscribeEvent("SendMessage");
            }
            remove
            {
                _sendMessageReceived -= value;
                if (_sendMessageReceived is null)
                {
                    UnsubscribeEvent("SendMessage");
                }
            }
        }
        /// <summary>Handlers of incoming SendMessage calls; the proxy subscribes to the call on the peer while this has handlers.</summary>
        private event SendMessageDelegate? _sendMessageReceived;

        public event MessageDelegate? MessageReceived
        {
            add
            {
                // Register first so a push that arrives right after the subscribe is not missed.
                // The subscribe is a one-way send (queued synchronously, no thread hop), sent once per event and
                // again whenever the channel is restored on a new link.
                _messageReceived += value;
                SubscribeEvent("Message");
            }
            remove
            {
                _messageReceived -= value;
                if (_messageReceived is null)
                {
                    UnsubscribeEvent("Message");
                }
            }
        }
        /// <summary>Handlers of incoming Message calls; the proxy subscribes to the call on the peer while this has handlers.</summary>
        private event MessageDelegate? _messageReceived;

        public event GetUpperLowerCaseDelegate? GetUpperLowerCaseReceived
        {
            add
            {
                // Register first so a push that arrives right after the subscribe is not missed.
                // The subscribe is a one-way send (queued synchronously, no thread hop), sent once per event and
                // again whenever the channel is restored on a new link.
                _getUpperLowerCaseReceived += value;
                SubscribeEvent("GetUpperLowerCase");
            }
            remove
            {
                _getUpperLowerCaseReceived -= value;
                if (_getUpperLowerCaseReceived is null)
                {
                    UnsubscribeEvent("GetUpperLowerCase");
                }
            }
        }
        /// <summary>Handlers of incoming GetUpperLowerCase calls; the proxy subscribes to the call on the peer while this has handlers.</summary>
        private event GetUpperLowerCaseDelegate? _getUpperLowerCaseReceived;

        public event GetPriceDelegate? GetPriceReceived
        {
            add
            {
                // Register first so a push that arrives right after the subscribe is not missed.
                // The subscribe is a one-way send (queued synchronously, no thread hop), sent once per event and
                // again whenever the channel is restored on a new link.
                _getPriceReceived += value;
                SubscribeEvent("GetPrice");
            }
            remove
            {
                _getPriceReceived -= value;
                if (_getPriceReceived is null)
                {
                    UnsubscribeEvent("GetPrice");
                }
            }
        }
        /// <summary>Handlers of incoming GetPrice calls; the proxy subscribes to the call on the peer while this has handlers.</summary>
        private event GetPriceDelegate? _getPriceReceived;

        public event SumDelegate? SumReceived
        {
            add
            {
                // Register first so a push that arrives right after the subscribe is not missed.
                // The subscribe is a one-way send (queued synchronously, no thread hop), sent once per event and
                // again whenever the channel is restored on a new link.
                _sumReceived += value;
                SubscribeEvent("Sum");
            }
            remove
            {
                _sumReceived -= value;
                if (_sumReceived is null)
                {
                    UnsubscribeEvent("Sum");
                }
            }
        }
        /// <summary>Handlers of incoming Sum calls; the proxy subscribes to the call on the peer while this has handlers.</summary>
        private event SumDelegate? _sumReceived;

        public event UploadDelegate? UploadReceived
        {
            add
            {
                // Register first so a push that arrives right after the subscribe is not missed.
                // The subscribe is a one-way send (queued synchronously, no thread hop), sent once per event and
                // again whenever the channel is restored on a new link.
                _uploadReceived += value;
                SubscribeEvent("Upload");
            }
            remove
            {
                _uploadReceived -= value;
                if (_uploadReceived is null)
                {
                    UnsubscribeEvent("Upload");
                }
            }
        }
        /// <summary>Handlers of incoming Upload calls; the proxy subscribes to the call on the peer while this has handlers.</summary>
        private event UploadDelegate? _uploadReceived;


        

        public async System.Threading.Tasks.Task<string?> AuthenticateAsync(string userName, string password)
        {
            AuthenticateResponse response = await SendRequestAsync<AuthenticateRequest, AuthenticateResponse>(new AuthenticateRequest(
                userName,
                password
            ), (RpcMethodFlags)4);
            return response.Result;
        }

        public void AuthenticateOneWay(string userName, string password)
        {
            _ = SendRequestAsync<AuthenticateRequest>(new AuthenticateRequest(
                userName,
                password
            ), (RpcMethodFlags)4);
        }

        public async System.Threading.Tasks.Task SendMessageAsync(string text)
        {
            await SendRequestAsync<SendMessageRequest, SendMessageResponse>(new SendMessageRequest(
                text
            ));
        }

        public void SendMessageOneWay(string text)
        {
            _ = SendRequestAsync<SendMessageRequest>(new SendMessageRequest(
                text
            ));
        }

        public async System.Threading.Tasks.Task MessageAsync(string user, string text)
        {
            await SendRequestAsync<MessageRequest, MessageResponse>(new MessageRequest(
                user,
                text
            ));
        }

        public void MessageOneWay(string user, string text)
        {
            _ = SendRequestAsync<MessageRequest>(new MessageRequest(
                user,
                text
            ));
        }

        public async System.Threading.Tasks.Task<(string? UpperCase, string? LowerCase)> GetUpperLowerCaseAsync(string text)
        {
            GetUpperLowerCaseResponse response = await SendRequestAsync<GetUpperLowerCaseRequest, GetUpperLowerCaseResponse>(new GetUpperLowerCaseRequest(
                text
            ));
            return (response.UpperCase, response.LowerCase);
        }

        public void GetUpperLowerCaseOneWay(string text)
        {
            _ = SendRequestAsync<GetUpperLowerCaseRequest>(new GetUpperLowerCaseRequest(
                text
            ));
        }

        public async System.Threading.Tasks.Task<(string Symbol, double Price, System.DateTime Timestamp)> GetPriceAsync(string symbol)
        {
            GetPriceResponse response = await SendRequestAsync<GetPriceRequest, GetPriceResponse>(new GetPriceRequest(
                symbol
            ), (RpcMethodFlags)2);
            return (response.Symbol, response.Price, response.Timestamp);
        }

        public void GetPriceOneWay(string symbol)
        {
            _ = SendRequestAsync<GetPriceRequest>(new GetPriceRequest(
                symbol
            ), (RpcMethodFlags)2);
        }

        public async System.Threading.Tasks.Task<int> SumAsync(int a, int b, int c)
        {
            SumResponse response = await SendRequestAsync<SumRequest, SumResponse>(new SumRequest(
                a,
                b,
                c
            ));
            return response.Result;
        }

        public void SumOneWay(int a, int b, int c)
        {
            _ = SendRequestAsync<SumRequest>(new SumRequest(
                a,
                b,
                c
            ));
        }

        public async System.Threading.Tasks.Task<long> UploadAsync(string fileName, byte[] data)
        {
            UploadResponse response = await SendRequestAsync<UploadRequest, UploadResponse>(new UploadRequest(
                fileName,
                data
            ), (RpcMethodFlags)64);
            return response.Result;
        }

        public void UploadOneWay(string fileName, byte[] data)
        {
            _ = SendRequestAsync<UploadRequest>(new UploadRequest(
                fileName,
                data
            ), (RpcMethodFlags)64);
        }

        /// <summary>Dispatches an incoming notification or call to its event; other requests go to the base class.</summary>
        public override bool AcceptRequestReceived(RpcRequestEventArgs e)
        {
            switch (e.Request)
            {
                case AuthenticateRequest request:
                {
                    var handler = _authenticateReceived;
                    if (handler is not null)
                    {
                        AuthenticateEventArgs e2 = new AuthenticateEventArgs(this, request, (AuthenticateResponse?)e.Response, e.CancellationToken);
                        handler.Invoke(e2);
                        e.Response = e2.Response;
                    }
                    return true;
                }

                case SendMessageRequest request:
                {
                    var handler = _sendMessageReceived;
                    if (handler is not null)
                    {
                        SendMessageEventArgs e2 = new SendMessageEventArgs(this, request, (SendMessageResponse?)e.Response, e.CancellationToken);
                        handler.Invoke(e2);
                        e.Response = e2.Response;
                    }
                    return true;
                }

                case MessageRequest request:
                {
                    var handler = _messageReceived;
                    if (handler is not null)
                    {
                        MessageEventArgs e2 = new MessageEventArgs(this, request, (MessageResponse?)e.Response, e.CancellationToken);
                        handler.Invoke(e2);
                        e.Response = e2.Response;
                    }
                    return true;
                }

                case GetUpperLowerCaseRequest request:
                {
                    var handler = _getUpperLowerCaseReceived;
                    if (handler is not null)
                    {
                        GetUpperLowerCaseEventArgs e2 = new GetUpperLowerCaseEventArgs(this, request, (GetUpperLowerCaseResponse?)e.Response, e.CancellationToken);
                        handler.Invoke(e2);
                        e.Response = e2.Response;
                    }
                    return true;
                }

                case GetPriceRequest request:
                {
                    var handler = _getPriceReceived;
                    if (handler is not null)
                    {
                        GetPriceEventArgs e2 = new GetPriceEventArgs(this, request, (GetPriceResponse?)e.Response, e.CancellationToken);
                        handler.Invoke(e2);
                        e.Response = e2.Response;
                    }
                    return true;
                }

                case SumRequest request:
                {
                    var handler = _sumReceived;
                    if (handler is not null)
                    {
                        SumEventArgs e2 = new SumEventArgs(this, request, (SumResponse?)e.Response, e.CancellationToken);
                        handler.Invoke(e2);
                        e.Response = e2.Response;
                    }
                    return true;
                }

                case UploadRequest request:
                {
                    var handler = _uploadReceived;
                    if (handler is not null)
                    {
                        UploadEventArgs e2 = new UploadEventArgs(this, request, (UploadResponse?)e.Response, e.CancellationToken);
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
    /// Hosts the IDemoService service on any endpoint: an RpcServer, an RpcClient, or both sides at once.
    /// <c>sender</c> in each method is the channel the call arrived on; <c>sender.Peer</c> is the connection, which
    /// can open proxies back to the caller. <see cref="Channels"/> holds the DemoServiceProxy channels peers opened to this side.
    /// On a loopback link (RpcOptions.Loopback) the request a method receives is the caller's own object and the value it
    /// returns reaches the caller by reference: do not modify a request, or a returned value, once it is sent.
    /// </summary>
    public abstract class DemoServiceBase : IRpcRequestHandler
    {
        /// <summary>The DemoServiceProxy channels peers opened to this side, as a copy-on-write array: read it without a lock.</summary>
        protected DemoServiceProxy[] Channels { get; private set; } = [];
        /// <summary>The channels, changed under <see cref="_channelsLock"/>; <see cref="Channels"/> is rebuilt from it.</summary>
        private readonly List<DemoServiceProxy> _channels = new List<DemoServiceProxy>();
        /// <summary>Guards <see cref="_channels"/>.</summary>
        private readonly object _channelsLock = new object();

        /// <summary>The endpoint this service is hosted on.</summary>
        protected IRpcEndpoint Endpoint { get; }

        /// <summary>
        /// The groups of this service (explicit by name, All, per user, filters and groups derived from them, and across the
        /// mesh with Groups.Mesh), kept current as its channels open, close, change user, drop with their link and come back
        /// with a reconnect.
        /// Pass a group to the group overloads, e.g. <c>SendMessageOneWay(group, ...)</c>.
        /// </summary>
        public RpcGroups Groups { get; }

        /// <summary>Hosts the service on <paramref name="endpoint"/> and starts tracking the channels its peers open.</summary>
        public DemoServiceBase(IRpcEndpoint endpoint)
        {
            Endpoint = endpoint;
            Groups = new RpcGroups(typeof(DemoServiceProxy), endpoint);
            endpoint.PeerConnected += Endpoint_PeerConnected;
            endpoint.PeerDisconnected += Endpoint_PeerDisconnected;
        }

        Type? IRpcRequestHandler.ChannelType => typeof(DemoServiceProxy);

        Type[] IRpcRequestHandler.SupportedRequests => _supportedRequests;
        /// <summary>The request types this service handles.</summary>
        private static readonly Type[] _supportedRequests = [
            typeof(AuthenticateRequest),
            typeof(SendMessageRequest),
            typeof(MessageRequest),
            typeof(GetUpperLowerCaseRequest),
            typeof(GetPriceRequest),
            typeof(SumRequest),
            typeof(UploadRequest)
        ];

        IRpcResponse? IRpcRequestHandler.ProcessRequest(RpcRequestContext context)
        {
            var channel = context.GetChannel<DemoServiceProxy>();
            if (channel is null)
            {
                return null;
            }

            switch (context.Request)
            {
                case AuthenticateRequest rx:
                {
                    return new AuthenticateResponse(Authenticate(channel, rx, context.CancellationToken));
                }

                case SendMessageRequest rx:
                {
                    SendMessage(channel, rx, context.CancellationToken);
                    return SendMessageResponse.Empty;
                }

                case MessageRequest rx:
                {
                    Message(channel, rx, context.CancellationToken);
                    return MessageResponse.Empty;
                }

                case GetUpperLowerCaseRequest rx:
                {
                    var result = GetUpperLowerCase(channel, rx, context.CancellationToken);
                    return new GetUpperLowerCaseResponse(
                        result.UpperCase,
                        result.LowerCase);
                }

                case GetPriceRequest rx:
                {
                    var result = GetPrice(channel, rx, context.CancellationToken);
                    return new GetPriceResponse(
                        result.Symbol,
                        result.Price,
                        result.Timestamp);
                }

                case SumRequest rx:
                {
                    return new SumResponse(Sum(channel, rx, context.CancellationToken));
                }

                case UploadRequest rx:
                {
                    return new UploadResponse(Upload(channel, rx, context.CancellationToken));
                }
            }

            return null;
        }

        async Task<IRpcResponse?> IRpcRequestHandler.ProcessRequestAsync(RpcRequestContext context)
        {
            var channel = context.GetChannel<DemoServiceProxy>();
            if (channel is null)
            {
                return null;
            }

            switch (context.Request)
            {
                case AuthenticateRequest rx:
                {
                    var task = AuthenticateAsync(channel, rx, context.CancellationToken);
                    if (task != null)
                    {
                        return new AuthenticateResponse(await task);
                    }
                    return null;
                }

                case SendMessageRequest rx:
                {
                    var task = SendMessageAsync(channel, rx, context.CancellationToken);
                    if (task != null)
                    {
                        await task;
                        return SendMessageResponse.Empty;
                    }
                    return null;
                }

                case MessageRequest rx:
                {
                    var task = MessageAsync(channel, rx, context.CancellationToken);
                    if (task != null)
                    {
                        await task;
                        return MessageResponse.Empty;
                    }
                    return null;
                }

                case GetUpperLowerCaseRequest rx:
                {
                    var task = GetUpperLowerCaseAsync(channel, rx, context.CancellationToken);
                    if (task != null)
                    {
                        var result = await task;
                        return new GetUpperLowerCaseResponse(
                            result.UpperCase,
                            result.LowerCase);
                    }
                    return null;
                }

                case GetPriceRequest rx:
                {
                    var task = GetPriceAsync(channel, rx, context.CancellationToken);
                    if (task != null)
                    {
                        var result = await task;
                        return new GetPriceResponse(
                            result.Symbol,
                            result.Price,
                            result.Timestamp);
                    }
                    return null;
                }

                case SumRequest rx:
                {
                    var task = SumAsync(channel, rx, context.CancellationToken);
                    if (task != null)
                    {
                        return new SumResponse(await task);
                    }
                    return null;
                }

                case UploadRequest rx:
                {
                    var task = UploadAsync(channel, rx, context.CancellationToken);
                    if (task != null)
                    {
                        return new UploadResponse(await task);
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

        /// <summary>Adds an inbound DemoServiceProxy channel to <see cref="Channels"/> and raises <see cref="OnChannelAdded"/>.</summary>
        private void Peer_ChannelReserved(RpcChannel channel)
        {
            // Only channels the remote side opened: those are the callers this service serves and broadcasts to.
            if (channel.IsInbound && channel is DemoServiceProxy proxyChannel)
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
            if (channel.IsInbound && channel is DemoServiceProxy proxyChannel)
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

        /// <summary>Called when a peer opened a DemoServiceProxy channel to this side. Does nothing by default.</summary>
        protected virtual void OnChannelAdded(DemoServiceProxy channel)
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
        protected virtual void OnChannelRemoved(DemoServiceProxy channel)
        {
        }


        /// <summary>Handles Authenticate synchronously. Called when AuthenticateAsync returns null (its default): override one of the two.</summary>
        protected virtual string? Authenticate(DemoServiceProxy sender, AuthenticateRequest request, CancellationToken cancellationToken)
        {
            return default(string?)!;
        }

        /// <summary>Handles Authenticate asynchronously. Return null (the default) to have Authenticate handle the call instead.</summary>
        protected virtual Task<string?>? AuthenticateAsync(DemoServiceProxy sender, AuthenticateRequest request, CancellationToken cancellationToken)
        {
            return null;
        }

        /// <summary>Handles SendMessage synchronously. Called when SendMessageAsync returns null (its default): override one of the two.</summary>
        protected virtual void SendMessage(DemoServiceProxy sender, SendMessageRequest request, CancellationToken cancellationToken)
        {
        }

        /// <summary>Handles SendMessage asynchronously. Return null (the default) to have SendMessage handle the call instead.</summary>
        protected virtual Task? SendMessageAsync(DemoServiceProxy sender, SendMessageRequest request, CancellationToken cancellationToken)
        {
            return null;
        }

        /// <summary>Handles Message synchronously. Called when MessageAsync returns null (its default): override one of the two.</summary>
        protected virtual void Message(DemoServiceProxy sender, MessageRequest request, CancellationToken cancellationToken)
        {
        }

        /// <summary>Handles Message asynchronously. Return null (the default) to have Message handle the call instead.</summary>
        protected virtual Task? MessageAsync(DemoServiceProxy sender, MessageRequest request, CancellationToken cancellationToken)
        {
            return null;
        }

        /// <summary>Handles GetUpperLowerCase synchronously. Called when GetUpperLowerCaseAsync returns null (its default): override one of the two.</summary>
        protected virtual (string? UpperCase, string? LowerCase) GetUpperLowerCase(DemoServiceProxy sender, GetUpperLowerCaseRequest request, CancellationToken cancellationToken)
        {
            return default((string? UpperCase, string? LowerCase))!;
        }

        /// <summary>Handles GetUpperLowerCase asynchronously. Return null (the default) to have GetUpperLowerCase handle the call instead.</summary>
        protected virtual Task<(string? UpperCase, string? LowerCase)>? GetUpperLowerCaseAsync(DemoServiceProxy sender, GetUpperLowerCaseRequest request, CancellationToken cancellationToken)
        {
            return null;
        }

        /// <summary>Handles GetPrice synchronously. Called when GetPriceAsync returns null (its default): override one of the two.</summary>
        protected virtual (string Symbol, double Price, System.DateTime Timestamp) GetPrice(DemoServiceProxy sender, GetPriceRequest request, CancellationToken cancellationToken)
        {
            return default((string Symbol, double Price, System.DateTime Timestamp))!;
        }

        /// <summary>Handles GetPrice asynchronously. Return null (the default) to have GetPrice handle the call instead.</summary>
        protected virtual Task<(string Symbol, double Price, System.DateTime Timestamp)>? GetPriceAsync(DemoServiceProxy sender, GetPriceRequest request, CancellationToken cancellationToken)
        {
            return null;
        }

        /// <summary>Handles Sum synchronously. Called when SumAsync returns null (its default): override one of the two.</summary>
        protected virtual int Sum(DemoServiceProxy sender, SumRequest request, CancellationToken cancellationToken)
        {
            return default(int)!;
        }

        /// <summary>Handles Sum asynchronously. Return null (the default) to have Sum handle the call instead.</summary>
        protected virtual Task<int>? SumAsync(DemoServiceProxy sender, SumRequest request, CancellationToken cancellationToken)
        {
            return null;
        }

        /// <summary>Handles Upload synchronously. Called when UploadAsync returns null (its default): override one of the two.</summary>
        protected virtual long Upload(DemoServiceProxy sender, UploadRequest request, CancellationToken cancellationToken)
        {
            return default(long)!;
        }

        /// <summary>Handles Upload asynchronously. Return null (the default) to have Upload handle the call instead.</summary>
        protected virtual Task<long>? UploadAsync(DemoServiceProxy sender, UploadRequest request, CancellationToken cancellationToken)
        {
            return null;
        }

        /// <summary>Sends SendMessage one-way to every member of <paramref name="group"/>: serialized once, queued on each member's link.</summary>
        public void SendMessageOneWay(RpcGroupTarget group, string text)
        {
            Groups.Send(group, new SendMessageRequest(
                text
            ), RpcMethodFlags.None);
        }

        /// <summary>Sends Message one-way to every member of <paramref name="group"/>: serialized once, queued on each member's link.</summary>
        public void MessageOneWay(RpcGroupTarget group, string user, string text)
        {
            Groups.Send(group, new MessageRequest(
                user,
                text
            ), RpcMethodFlags.None);
        }

        /// <summary>
        /// Calls Authenticate on every member of <paramref name="group"/> (serialized once, as a group send; on a mesh group, on
        /// every agent with members) and returns one reply per member: its result or its failure. Waits at most
        /// Groups.CallTimeout; members that have not answered by then are reported with a timeout.
        /// </summary>
        public System.Threading.Tasks.Task<RpcGroupReply<string?>[]> AuthenticateAsync(RpcGroupTarget group, string userName, string password, CancellationToken cancellationToken = default)
        {
            return Groups.CallAsync<AuthenticateRequest, AuthenticateResponse, string?>(group, new AuthenticateRequest(
                userName,
                password
            ), static response => response.Result, (RpcMethodFlags)4, cancellationToken);
        }

        /// <summary>
        /// Calls SendMessage on every member of <paramref name="group"/> (serialized once, as a group send; on a mesh group, on
        /// every agent with members) and returns one reply per member: its result or its failure. Waits at most
        /// Groups.CallTimeout; members that have not answered by then are reported with a timeout.
        /// </summary>
        public System.Threading.Tasks.Task<RpcGroupReply<RpcNone>[]> SendMessageAsync(RpcGroupTarget group, string text, CancellationToken cancellationToken = default)
        {
            return Groups.CallAsync<SendMessageRequest, SendMessageResponse, RpcNone>(group, new SendMessageRequest(
                text
            ), static _ => default(RpcNone), RpcMethodFlags.None, cancellationToken);
        }

        /// <summary>
        /// Calls Message on every member of <paramref name="group"/> (serialized once, as a group send; on a mesh group, on
        /// every agent with members) and returns one reply per member: its result or its failure. Waits at most
        /// Groups.CallTimeout; members that have not answered by then are reported with a timeout.
        /// </summary>
        public System.Threading.Tasks.Task<RpcGroupReply<RpcNone>[]> MessageAsync(RpcGroupTarget group, string user, string text, CancellationToken cancellationToken = default)
        {
            return Groups.CallAsync<MessageRequest, MessageResponse, RpcNone>(group, new MessageRequest(
                user,
                text
            ), static _ => default(RpcNone), RpcMethodFlags.None, cancellationToken);
        }

        /// <summary>
        /// Calls GetUpperLowerCase on every member of <paramref name="group"/> (serialized once, as a group send; on a mesh group, on
        /// every agent with members) and returns one reply per member: its result or its failure. Waits at most
        /// Groups.CallTimeout; members that have not answered by then are reported with a timeout.
        /// </summary>
        public System.Threading.Tasks.Task<RpcGroupReply<(string? UpperCase, string? LowerCase)>[]> GetUpperLowerCaseAsync(RpcGroupTarget group, string text, CancellationToken cancellationToken = default)
        {
            return Groups.CallAsync<GetUpperLowerCaseRequest, GetUpperLowerCaseResponse, (string? UpperCase, string? LowerCase)>(group, new GetUpperLowerCaseRequest(
                text
            ), static response => (response.UpperCase, response.LowerCase), RpcMethodFlags.None, cancellationToken);
        }

        /// <summary>
        /// Calls GetPrice on every member of <paramref name="group"/> (serialized once, as a group send; on a mesh group, on
        /// every agent with members) and returns one reply per member: its result or its failure. Waits at most
        /// Groups.CallTimeout; members that have not answered by then are reported with a timeout.
        /// </summary>
        public System.Threading.Tasks.Task<RpcGroupReply<(string Symbol, double Price, System.DateTime Timestamp)>[]> GetPriceAsync(RpcGroupTarget group, string symbol, CancellationToken cancellationToken = default)
        {
            return Groups.CallAsync<GetPriceRequest, GetPriceResponse, (string Symbol, double Price, System.DateTime Timestamp)>(group, new GetPriceRequest(
                symbol
            ), static response => (response.Symbol, response.Price, response.Timestamp), (RpcMethodFlags)2, cancellationToken);
        }

        /// <summary>
        /// Calls Sum on every member of <paramref name="group"/> (serialized once, as a group send; on a mesh group, on
        /// every agent with members) and returns one reply per member: its result or its failure. Waits at most
        /// Groups.CallTimeout; members that have not answered by then are reported with a timeout.
        /// </summary>
        public System.Threading.Tasks.Task<RpcGroupReply<int>[]> SumAsync(RpcGroupTarget group, int a, int b, int c, CancellationToken cancellationToken = default)
        {
            return Groups.CallAsync<SumRequest, SumResponse, int>(group, new SumRequest(
                a,
                b,
                c
            ), static response => response.Result, RpcMethodFlags.None, cancellationToken);
        }

        /// <summary>The members of <paramref name="group"/> as an IDemoServiceBroadcast, for code written against that interface (one channel or a group).</summary>
        public DemoServiceGroupTarget ForGroup(RpcGroupTarget group)
        {
            return new DemoServiceGroupTarget(Groups, group);
        }

    }
    /// <summary>The members of a group of the IDemoService service as an IDemoServiceBroadcast (see DemoServiceBase.ForGroup).</summary>
    public sealed class DemoServiceGroupTarget : IDemoServiceBroadcast
    {
        /// <summary>The groups this target sends through.</summary>
        private readonly RpcGroups _groups;
        /// <summary>The group or per-send target.</summary>
        private readonly RpcGroupTarget _target;

        /// <summary>A target for <paramref name="target"/> of <paramref name="groups"/>; normally made by DemoServiceBase.ForGroup.</summary>
        public DemoServiceGroupTarget(RpcGroups groups, RpcGroupTarget target)
        {
            _groups = groups;
            _target = target;
        }

        /// <summary>The group this target sends to.</summary>
        public RpcGroupTarget Target => _target;

        public void SendMessageOneWay(string text)
        {
            _groups.Send(_target, new SendMessageRequest(
                text
            ), RpcMethodFlags.None);
        }

        public void MessageOneWay(string user, string text)
        {
            _groups.Send(_target, new MessageRequest(
                user,
                text
            ), RpcMethodFlags.None);
        }
    }

    [global::MemoryPack.MemoryPackable]
    /// <summary>The request of Authenticate. Once sent it must not be modified by either side: on a loopback link it is passed by reference.</summary>
    public sealed partial class AuthenticateRequest : IRpcRequest
    {
        public readonly string UserName;

        public readonly string Password;

        private static readonly WebSocketLite.Shared.StringFormatterTextAttribute _passwordFormatter = new(30, "(Null)", true);

        [global::MemoryPack.MemoryPackIgnore]
        RpcMethodFlags IRpcRequest.MethodFlags => (RpcMethodFlags)4;

        [global::MemoryPack.MemoryPackIgnore]
        global::Microsoft.Extensions.Logging.LogLevel IRpcRequest.LogLevel => global::Microsoft.Extensions.Logging.LogLevel.Information;

        [global::MemoryPack.MemoryPackConstructor]
        public AuthenticateRequest(string userName, string password)
        {
            UserName = userName;
            Password = password;
        }

        /// <summary>For logs: the type and every parameter.</summary>
        public override string ToString()
        {
            StringBuilder sb = new();
            sb.Append($"Type: {nameof(AuthenticateRequest)}");
            sb.Append($"; {nameof(UserName)}: {UserName}");
            sb.Append($"; {nameof(Password)}: {_passwordFormatter.Format(Password)}");

            return sb.ToString();
        }
    }

    [global::MemoryPack.MemoryPackable]
    /// <summary>The response of Authenticate. Once returned it must not be modified by either side: on a loopback link it is passed by reference.</summary>
    public sealed partial class AuthenticateResponse : IRpcResponse
    {
        public readonly string? Result;

        [global::MemoryPack.MemoryPackIgnore]
        global::Microsoft.Extensions.Logging.LogLevel IRpcResponse.LogLevel => global::Microsoft.Extensions.Logging.LogLevel.Information;

        [global::MemoryPack.MemoryPackConstructor]
        public AuthenticateResponse(string? result)
        {
            Result = result;
        }

        /// <summary>For logs: the type and every result.</summary>
        public override string ToString()
        {
            StringBuilder sb = new();
            sb.Append($"Type: {nameof(AuthenticateResponse)}");
            sb.Append($"; {nameof(Result)}: {Result}");

            return sb.ToString();
        }
    }

    /// <summary>An incoming Authenticate call raised by DemoServiceProxy.AuthenticateReceived.</summary>
    public sealed class AuthenticateEventArgs
    {
        /// <summary>The channel the call arrived on.</summary>
        public readonly DemoServiceProxy Sender;

        /// <summary>The request.</summary>
        public readonly AuthenticateRequest Request;

        /// <summary>Cancelled when the link ends.</summary>
        public readonly CancellationToken CancellationToken;

        /// <summary>The answer to send back; null sends an empty answer.</summary>
        public AuthenticateResponse? Response;

        /// <summary>The arguments of one incoming call.</summary>
        public AuthenticateEventArgs(DemoServiceProxy sender, AuthenticateRequest request, AuthenticateResponse? response, CancellationToken cancellationToken)
        {
            Sender = sender;
            Request = request;
            Response = response;
            CancellationToken = cancellationToken;
        }
    }

    /// <summary>Handles an incoming Authenticate call (see AuthenticateEventArgs).</summary>
    public delegate void AuthenticateDelegate(AuthenticateEventArgs e);

    [global::MemoryPack.MemoryPackable]
    /// <summary>The request of SendMessage. Once sent it must not be modified by either side: on a loopback link it is passed by reference.</summary>
    public sealed partial class SendMessageRequest : IRpcRequest
    {
        public readonly string Text;

        private static readonly WebSocketLite.Shared.StringFormatterTextAttribute _textFormatter = new(30, "(Null)", false);

        [global::MemoryPack.MemoryPackIgnore]
        global::Microsoft.Extensions.Logging.LogLevel IRpcRequest.LogLevel => global::Microsoft.Extensions.Logging.LogLevel.Information;

        [global::MemoryPack.MemoryPackConstructor]
        public SendMessageRequest(string text)
        {
            Text = text;
        }

        /// <summary>For logs: the type and every parameter.</summary>
        public override string ToString()
        {
            StringBuilder sb = new();
            sb.Append($"Type: {nameof(SendMessageRequest)}");
            sb.Append($"; {nameof(Text)}: {_textFormatter.Format(Text)}");

            return sb.ToString();
        }
    }

    [global::MemoryPack.MemoryPackable]
    /// <summary>The response of SendMessage. Once returned it must not be modified by either side: on a loopback link it is passed by reference.</summary>
    public sealed partial class SendMessageResponse : IRpcResponse
    {

        [global::MemoryPack.MemoryPackIgnore]
        global::Microsoft.Extensions.Logging.LogLevel IRpcResponse.LogLevel => global::Microsoft.Extensions.Logging.LogLevel.Information;

        [global::MemoryPack.MemoryPackConstructor]
        public SendMessageResponse()
        {
        }

        /// <summary>The one instance: the response carries nothing, so handlers answer with it instead of allocating one per call.</summary>
        public static readonly SendMessageResponse Empty = new();

        /// <summary>For logs: the type and every result.</summary>
        public override string ToString()
        {
            return $"Type: {nameof(SendMessageResponse)}";
        }
    }

    /// <summary>An incoming SendMessage call raised by DemoServiceProxy.SendMessageReceived.</summary>
    public sealed class SendMessageEventArgs
    {
        /// <summary>The channel the call arrived on.</summary>
        public readonly DemoServiceProxy Sender;

        /// <summary>The request.</summary>
        public readonly SendMessageRequest Request;

        /// <summary>Cancelled when the link ends.</summary>
        public readonly CancellationToken CancellationToken;

        /// <summary>The answer to send back; null sends an empty answer.</summary>
        public SendMessageResponse? Response;

        /// <summary>The arguments of one incoming call.</summary>
        public SendMessageEventArgs(DemoServiceProxy sender, SendMessageRequest request, SendMessageResponse? response, CancellationToken cancellationToken)
        {
            Sender = sender;
            Request = request;
            Response = response;
            CancellationToken = cancellationToken;
        }
    }

    /// <summary>Handles an incoming SendMessage call (see SendMessageEventArgs).</summary>
    public delegate void SendMessageDelegate(SendMessageEventArgs e);

    [global::MemoryPack.MemoryPackable]
    /// <summary>The request of Message. Once sent it must not be modified by either side: on a loopback link it is passed by reference.</summary>
    public sealed partial class MessageRequest : IRpcRequest
    {
        public readonly string User;

        public readonly string Text;

        private static readonly WebSocketLite.Shared.StringFormatterTextAttribute _textFormatter = new(30, "(Null)", false);

        [global::MemoryPack.MemoryPackIgnore]
        global::Microsoft.Extensions.Logging.LogLevel IRpcRequest.LogLevel => global::Microsoft.Extensions.Logging.LogLevel.Information;

        [global::MemoryPack.MemoryPackConstructor]
        public MessageRequest(string user, string text)
        {
            User = user;
            Text = text;
        }

        /// <summary>For logs: the type and every parameter.</summary>
        public override string ToString()
        {
            StringBuilder sb = new();
            sb.Append($"Type: {nameof(MessageRequest)}");
            sb.Append($"; {nameof(User)}: {User}");
            sb.Append($"; {nameof(Text)}: {_textFormatter.Format(Text)}");

            return sb.ToString();
        }
    }

    [global::MemoryPack.MemoryPackable]
    /// <summary>The response of Message. Once returned it must not be modified by either side: on a loopback link it is passed by reference.</summary>
    public sealed partial class MessageResponse : IRpcResponse
    {

        [global::MemoryPack.MemoryPackIgnore]
        global::Microsoft.Extensions.Logging.LogLevel IRpcResponse.LogLevel => global::Microsoft.Extensions.Logging.LogLevel.Information;

        [global::MemoryPack.MemoryPackConstructor]
        public MessageResponse()
        {
        }

        /// <summary>The one instance: the response carries nothing, so handlers answer with it instead of allocating one per call.</summary>
        public static readonly MessageResponse Empty = new();

        /// <summary>For logs: the type and every result.</summary>
        public override string ToString()
        {
            return $"Type: {nameof(MessageResponse)}";
        }
    }

    /// <summary>An incoming Message call raised by DemoServiceProxy.MessageReceived.</summary>
    public sealed class MessageEventArgs
    {
        /// <summary>The channel the call arrived on.</summary>
        public readonly DemoServiceProxy Sender;

        /// <summary>The request.</summary>
        public readonly MessageRequest Request;

        /// <summary>Cancelled when the link ends.</summary>
        public readonly CancellationToken CancellationToken;

        /// <summary>The answer to send back; null sends an empty answer.</summary>
        public MessageResponse? Response;

        /// <summary>The arguments of one incoming call.</summary>
        public MessageEventArgs(DemoServiceProxy sender, MessageRequest request, MessageResponse? response, CancellationToken cancellationToken)
        {
            Sender = sender;
            Request = request;
            Response = response;
            CancellationToken = cancellationToken;
        }
    }

    /// <summary>Handles an incoming Message call (see MessageEventArgs).</summary>
    public delegate void MessageDelegate(MessageEventArgs e);

    [global::MemoryPack.MemoryPackable]
    /// <summary>The request of GetUpperLowerCase. Once sent it must not be modified by either side: on a loopback link it is passed by reference.</summary>
    public sealed partial class GetUpperLowerCaseRequest : IRpcRequest
    {
        public readonly string Text;

        private static readonly WebSocketLite.Shared.StringFormatterTextAttribute _textFormatter = new(30, "(Null)", false);

        [global::MemoryPack.MemoryPackIgnore]
        global::Microsoft.Extensions.Logging.LogLevel IRpcRequest.LogLevel => global::Microsoft.Extensions.Logging.LogLevel.Information;

        [global::MemoryPack.MemoryPackConstructor]
        public GetUpperLowerCaseRequest(string text)
        {
            Text = text;
        }

        /// <summary>For logs: the type and every parameter.</summary>
        public override string ToString()
        {
            StringBuilder sb = new();
            sb.Append($"Type: {nameof(GetUpperLowerCaseRequest)}");
            sb.Append($"; {nameof(Text)}: {_textFormatter.Format(Text)}");

            return sb.ToString();
        }
    }

    [global::MemoryPack.MemoryPackable]
    /// <summary>The response of GetUpperLowerCase. Once returned it must not be modified by either side: on a loopback link it is passed by reference.</summary>
    public sealed partial class GetUpperLowerCaseResponse : IRpcResponse
    {
        public readonly string? UpperCase;

        public readonly string? LowerCase;

        private static readonly WebSocketLite.Shared.StringFormatterTextAttribute _upperCaseFormatter = new(30, "(Null)", false);
        private static readonly WebSocketLite.Shared.StringFormatterTextAttribute _lowerCaseFormatter = new(30, "(Null)", false);

        [global::MemoryPack.MemoryPackIgnore]
        global::Microsoft.Extensions.Logging.LogLevel IRpcResponse.LogLevel => global::Microsoft.Extensions.Logging.LogLevel.Information;

        [global::MemoryPack.MemoryPackConstructor]
        public GetUpperLowerCaseResponse(string? upperCase, string? lowerCase)
        {
            UpperCase = upperCase;
            LowerCase = lowerCase;
        }

        /// <summary>For logs: the type and every result.</summary>
        public override string ToString()
        {
            StringBuilder sb = new();
            sb.Append($"Type: {nameof(GetUpperLowerCaseResponse)}");
            sb.Append($"; {nameof(UpperCase)}: {_upperCaseFormatter.Format(UpperCase)}");
            sb.Append($"; {nameof(LowerCase)}: {_lowerCaseFormatter.Format(LowerCase)}");

            return sb.ToString();
        }
    }

    /// <summary>An incoming GetUpperLowerCase call raised by DemoServiceProxy.GetUpperLowerCaseReceived.</summary>
    public sealed class GetUpperLowerCaseEventArgs
    {
        /// <summary>The channel the call arrived on.</summary>
        public readonly DemoServiceProxy Sender;

        /// <summary>The request.</summary>
        public readonly GetUpperLowerCaseRequest Request;

        /// <summary>Cancelled when the link ends.</summary>
        public readonly CancellationToken CancellationToken;

        /// <summary>The answer to send back; null sends an empty answer.</summary>
        public GetUpperLowerCaseResponse? Response;

        /// <summary>The arguments of one incoming call.</summary>
        public GetUpperLowerCaseEventArgs(DemoServiceProxy sender, GetUpperLowerCaseRequest request, GetUpperLowerCaseResponse? response, CancellationToken cancellationToken)
        {
            Sender = sender;
            Request = request;
            Response = response;
            CancellationToken = cancellationToken;
        }
    }

    /// <summary>Handles an incoming GetUpperLowerCase call (see GetUpperLowerCaseEventArgs).</summary>
    public delegate void GetUpperLowerCaseDelegate(GetUpperLowerCaseEventArgs e);

    [global::MemoryPack.MemoryPackable]
    /// <summary>The request of GetPrice. Once sent it must not be modified by either side: on a loopback link it is passed by reference.</summary>
    public sealed partial class GetPriceRequest : IRpcRequest
    {
        public readonly string Symbol;

        private static readonly WebSocketLite.Shared.StringFormatterTextAttribute _symbolFormatter = new(30, "(Null)", false);

        [global::MemoryPack.MemoryPackIgnore]
        RpcMethodFlags IRpcRequest.MethodFlags => (RpcMethodFlags)2;

        [global::MemoryPack.MemoryPackIgnore]
        global::Microsoft.Extensions.Logging.LogLevel IRpcRequest.LogLevel => global::Microsoft.Extensions.Logging.LogLevel.Information;

        [global::MemoryPack.MemoryPackConstructor]
        public GetPriceRequest(string symbol)
        {
            Symbol = symbol;
        }

        /// <summary>For logs: the type and every parameter.</summary>
        public override string ToString()
        {
            StringBuilder sb = new();
            sb.Append($"Type: {nameof(GetPriceRequest)}");
            sb.Append($"; {nameof(Symbol)}: {_symbolFormatter.Format(Symbol)}");

            return sb.ToString();
        }
    }

    [global::MemoryPack.MemoryPackable]
    /// <summary>The response of GetPrice. Once returned it must not be modified by either side: on a loopback link it is passed by reference.</summary>
    public sealed partial class GetPriceResponse : IRpcResponse
    {
        public readonly string Symbol;

        public readonly double Price;

        public readonly System.DateTime Timestamp;

        private static readonly WebSocketLite.Shared.StringFormatterTextAttribute _symbolFormatter = new(30, "(Null)", false);
        private static readonly WebSocketLite.Shared.StringFormatterPriceN4Attribute _priceFormatter = new("(Null)");
        private static readonly WebSocketLite.Shared.StringFormatterDateTimeF2Attribute _timestampFormatter = new("(Null)");

        [global::MemoryPack.MemoryPackIgnore]
        global::Microsoft.Extensions.Logging.LogLevel IRpcResponse.LogLevel => global::Microsoft.Extensions.Logging.LogLevel.Information;

        [global::MemoryPack.MemoryPackConstructor]
        public GetPriceResponse(string symbol, double price, System.DateTime timestamp)
        {
            Symbol = symbol;
            Price = price;
            Timestamp = timestamp;
        }

        /// <summary>For logs: the type and every result.</summary>
        public override string ToString()
        {
            StringBuilder sb = new();
            sb.Append($"Type: {nameof(GetPriceResponse)}");
            sb.Append($"; {nameof(Symbol)}: {_symbolFormatter.Format(Symbol)}");
            sb.Append($"; {nameof(Price)}: {_priceFormatter.Format(Price)}");
            sb.Append($"; {nameof(Timestamp)}: {_timestampFormatter.Format(Timestamp)}");

            return sb.ToString();
        }
    }

    /// <summary>An incoming GetPrice call raised by DemoServiceProxy.GetPriceReceived.</summary>
    public sealed class GetPriceEventArgs
    {
        /// <summary>The channel the call arrived on.</summary>
        public readonly DemoServiceProxy Sender;

        /// <summary>The request.</summary>
        public readonly GetPriceRequest Request;

        /// <summary>Cancelled when the link ends.</summary>
        public readonly CancellationToken CancellationToken;

        /// <summary>The answer to send back; null sends an empty answer.</summary>
        public GetPriceResponse? Response;

        /// <summary>The arguments of one incoming call.</summary>
        public GetPriceEventArgs(DemoServiceProxy sender, GetPriceRequest request, GetPriceResponse? response, CancellationToken cancellationToken)
        {
            Sender = sender;
            Request = request;
            Response = response;
            CancellationToken = cancellationToken;
        }
    }

    /// <summary>Handles an incoming GetPrice call (see GetPriceEventArgs).</summary>
    public delegate void GetPriceDelegate(GetPriceEventArgs e);

    [global::MemoryPack.MemoryPackable]
    /// <summary>The request of Sum. Once sent it must not be modified by either side: on a loopback link it is passed by reference.</summary>
    public sealed partial class SumRequest : IRpcRequest
    {
        public readonly int A;

        public readonly int B;

        public readonly int C;

        [global::MemoryPack.MemoryPackIgnore]
        global::Microsoft.Extensions.Logging.LogLevel IRpcRequest.LogLevel => global::Microsoft.Extensions.Logging.LogLevel.Information;

        [global::MemoryPack.MemoryPackConstructor]
        public SumRequest(int a, int b, int c)
        {
            A = a;
            B = b;
            C = c;
        }

        /// <summary>For logs: the type and every parameter.</summary>
        public override string ToString()
        {
            StringBuilder sb = new();
            sb.Append($"Type: {nameof(SumRequest)}");
            sb.Append($"; {nameof(A)}: {A}");
            sb.Append($"; {nameof(B)}: {B}");
            sb.Append($"; {nameof(C)}: {C}");

            return sb.ToString();
        }
    }

    [global::MemoryPack.MemoryPackable]
    /// <summary>The response of Sum. Once returned it must not be modified by either side: on a loopback link it is passed by reference.</summary>
    public sealed partial class SumResponse : IRpcResponse
    {
        public readonly int Result;

        [global::MemoryPack.MemoryPackIgnore]
        global::Microsoft.Extensions.Logging.LogLevel IRpcResponse.LogLevel => global::Microsoft.Extensions.Logging.LogLevel.Information;

        [global::MemoryPack.MemoryPackConstructor]
        public SumResponse(int result)
        {
            Result = result;
        }

        /// <summary>For logs: the type and every result.</summary>
        public override string ToString()
        {
            StringBuilder sb = new();
            sb.Append($"Type: {nameof(SumResponse)}");
            sb.Append($"; {nameof(Result)}: {Result}");

            return sb.ToString();
        }
    }

    /// <summary>An incoming Sum call raised by DemoServiceProxy.SumReceived.</summary>
    public sealed class SumEventArgs
    {
        /// <summary>The channel the call arrived on.</summary>
        public readonly DemoServiceProxy Sender;

        /// <summary>The request.</summary>
        public readonly SumRequest Request;

        /// <summary>Cancelled when the link ends.</summary>
        public readonly CancellationToken CancellationToken;

        /// <summary>The answer to send back; null sends an empty answer.</summary>
        public SumResponse? Response;

        /// <summary>The arguments of one incoming call.</summary>
        public SumEventArgs(DemoServiceProxy sender, SumRequest request, SumResponse? response, CancellationToken cancellationToken)
        {
            Sender = sender;
            Request = request;
            Response = response;
            CancellationToken = cancellationToken;
        }
    }

    /// <summary>Handles an incoming Sum call (see SumEventArgs).</summary>
    public delegate void SumDelegate(SumEventArgs e);

    [global::MemoryPack.MemoryPackable]
    /// <summary>The request of Upload. Once sent it must not be modified by either side: on a loopback link it is passed by reference.</summary>
    public sealed partial class UploadRequest : IRpcRequest, IRpcBlob
    {
        public readonly string FileName;

        [global::MemoryPack.MemoryPackIgnore]
        public byte[] Data { get; private set; }

        private static readonly WebSocketLite.Shared.StringFormatterBytesCountAttribute _dataFormatter = new("(Null)");

        [global::MemoryPack.MemoryPackIgnore]
        RpcMethodFlags IRpcRequest.MethodFlags => (RpcMethodFlags)64;

        [global::MemoryPack.MemoryPackIgnore]
        global::Microsoft.Extensions.Logging.LogLevel IRpcRequest.LogLevel => global::Microsoft.Extensions.Logging.LogLevel.Information;

        public UploadRequest(string fileName, byte[] data)
        {
            FileName = fileName;
            Data = data ?? System.Array.Empty<byte>();
        }

        /// <summary>The serializer's constructor: the Blob payload is not serialized and is filled in by the transport.</summary>
        [global::MemoryPack.MemoryPackConstructor]
        private UploadRequest(string fileName)
        {
            FileName = fileName;
            Data = System.Array.Empty<byte>();
        }

        System.ReadOnlyMemory<byte> IRpcBlob.Blob => Data;

        void IRpcBlob.SetBlob(byte[] data)
        {
            Data = data;
        }

        /// <summary>For logs: the type and every parameter.</summary>
        public override string ToString()
        {
            StringBuilder sb = new();
            sb.Append($"Type: {nameof(UploadRequest)}");
            sb.Append($"; {nameof(FileName)}: {FileName}");
            sb.Append($"; {nameof(Data)}: {_dataFormatter.Format(Data)}");

            return sb.ToString();
        }
    }

    [global::MemoryPack.MemoryPackable]
    /// <summary>The response of Upload. Once returned it must not be modified by either side: on a loopback link it is passed by reference.</summary>
    public sealed partial class UploadResponse : IRpcResponse
    {
        public readonly long Result;

        [global::MemoryPack.MemoryPackIgnore]
        global::Microsoft.Extensions.Logging.LogLevel IRpcResponse.LogLevel => global::Microsoft.Extensions.Logging.LogLevel.Information;

        [global::MemoryPack.MemoryPackConstructor]
        public UploadResponse(long result)
        {
            Result = result;
        }

        /// <summary>For logs: the type and every result.</summary>
        public override string ToString()
        {
            StringBuilder sb = new();
            sb.Append($"Type: {nameof(UploadResponse)}");
            sb.Append($"; {nameof(Result)}: {Result}");

            return sb.ToString();
        }
    }

    /// <summary>An incoming Upload call raised by DemoServiceProxy.UploadReceived.</summary>
    public sealed class UploadEventArgs
    {
        /// <summary>The channel the call arrived on.</summary>
        public readonly DemoServiceProxy Sender;

        /// <summary>The request.</summary>
        public readonly UploadRequest Request;

        /// <summary>Cancelled when the link ends.</summary>
        public readonly CancellationToken CancellationToken;

        /// <summary>The answer to send back; null sends an empty answer.</summary>
        public UploadResponse? Response;

        /// <summary>The arguments of one incoming call.</summary>
        public UploadEventArgs(DemoServiceProxy sender, UploadRequest request, UploadResponse? response, CancellationToken cancellationToken)
        {
            Sender = sender;
            Request = request;
            Response = response;
            CancellationToken = cancellationToken;
        }
    }

    /// <summary>Handles an incoming Upload call (see UploadEventArgs).</summary>
    public delegate void UploadDelegate(UploadEventArgs e);
}