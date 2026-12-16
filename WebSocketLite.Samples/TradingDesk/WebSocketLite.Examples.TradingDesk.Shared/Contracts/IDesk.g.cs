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
    /// The calls that DeskProxy makes on the remote IDesk service: only the members the service
    /// includes (its own methods and the inherited ones selected by Inherited / RpcInclude / RpcExclude), so a member left
    /// out cannot be called. Implemented by DeskProxy; use it for code that only calls the service, and for test doubles.
    /// </summary>
    public interface IDeskRemote
    {
        System.Threading.Tasks.Task<WebSocketLite.Examples.TradingDesk.Shared.Models.SignInResult> SignInAsync(string user, string password);

        void SignInOneWay(string user, string password);

        System.Threading.Tasks.Task<WebSocketLite.Examples.TradingDesk.Shared.Models.OrderAck> PlaceOrderAsync(WebSocketLite.Examples.TradingDesk.Shared.Models.NewOrder order);

        void PlaceOrderOneWay(WebSocketLite.Examples.TradingDesk.Shared.Models.NewOrder order);

        System.Collections.Generic.IAsyncEnumerable<WebSocketLite.Examples.TradingDesk.Shared.Models.ExecutionReport> ReportsAsync(long afterSeq, System.Threading.CancellationToken cancellationToken = default);
    }

    /// <summary>
    /// Calls the IDesk service on the other side of a channel, and raises the XxxReceived events for calls
    /// the other side makes on it. The same proxy works on a socket link and on an in-memory loopback link to an endpoint
    /// in this process (RpcOptions.Loopback), where requests and responses are passed by reference without serialization:
    /// once sent, a request must not be modified by either side, nor a response once returned.
    /// </summary>
    public sealed class DeskProxy : RpcChannel, IRpcProxy, IDeskRemote
    {
        /// <summary>The codes of this service's methods in its assembly's contract layout (for reference and logs): the request
        /// of a method has id 2 * code and its response 2 * code + 1, offset by the assembly's start. Codes follow the order of
        /// service and method names, so adding or removing a method can renumber others: both sides must be built from the same contracts.</summary>
        public enum Methods : ushort
        {
            PlaceOrder = 1,
            Reports = 2,
            SignIn = 3,
        }

        public event SignInDelegate? SignInReceived
        {
            add
            {
                // Register first so a push that arrives right after the subscribe is not missed.
                // The subscribe is a one-way send (queued synchronously, no thread hop), sent once per event and
                // again whenever the channel is restored on a new link.
                _signInReceived += value;
                SubscribeEvent("SignIn");
            }
            remove
            {
                _signInReceived -= value;
                if (_signInReceived is null)
                {
                    UnsubscribeEvent("SignIn");
                }
            }
        }
        /// <summary>Handlers of incoming SignIn calls; the proxy subscribes to the call on the peer while this has handlers.</summary>
        private event SignInDelegate? _signInReceived;

        public event PlaceOrderDelegate? PlaceOrderReceived
        {
            add
            {
                // Register first so a push that arrives right after the subscribe is not missed.
                // The subscribe is a one-way send (queued synchronously, no thread hop), sent once per event and
                // again whenever the channel is restored on a new link.
                _placeOrderReceived += value;
                SubscribeEvent("PlaceOrder");
            }
            remove
            {
                _placeOrderReceived -= value;
                if (_placeOrderReceived is null)
                {
                    UnsubscribeEvent("PlaceOrder");
                }
            }
        }
        /// <summary>Handlers of incoming PlaceOrder calls; the proxy subscribes to the call on the peer while this has handlers.</summary>
        private event PlaceOrderDelegate? _placeOrderReceived;


        

        public async System.Threading.Tasks.Task<WebSocketLite.Examples.TradingDesk.Shared.Models.SignInResult> SignInAsync(string user, string password)
        {
            SignInResponse response = await SendRequestAsync<SignInRequest, SignInResponse>(new SignInRequest(
                user,
                password
            ), (RpcMethodFlags)4);
            return response.Result;
        }

        public void SignInOneWay(string user, string password)
        {
            _ = SendRequestAsync<SignInRequest>(new SignInRequest(
                user,
                password
            ), (RpcMethodFlags)4);
        }

        public async System.Threading.Tasks.Task<WebSocketLite.Examples.TradingDesk.Shared.Models.OrderAck> PlaceOrderAsync(WebSocketLite.Examples.TradingDesk.Shared.Models.NewOrder order)
        {
            PlaceOrderResponse response = await SendRequestAsync<PlaceOrderRequest, PlaceOrderResponse>(new PlaceOrderRequest(
                order
            ), (RpcMethodFlags)4);
            return response.Result;
        }

        public void PlaceOrderOneWay(WebSocketLite.Examples.TradingDesk.Shared.Models.NewOrder order)
        {
            _ = SendRequestAsync<PlaceOrderRequest>(new PlaceOrderRequest(
                order
            ), (RpcMethodFlags)4);
        }

        /// <summary>Calls Reports and returns its result stream at once: the call runs behind the reader and fails it if it fails. Cancelling <paramref name="cancellationToken"/> stops the stream.</summary>
        public System.Collections.Generic.IAsyncEnumerable<WebSocketLite.Examples.TradingDesk.Shared.Models.ExecutionReport> ReportsAsync(long afterSeq, System.Threading.CancellationToken cancellationToken = default)
        {
            ReportsRequest request = new ReportsRequest(
                afterSeq
            );
            request.StreamCancellation = cancellationToken;
            var reader = new RpcStreamReader<WebSocketLite.Examples.TradingDesk.Shared.Models.ExecutionReport>(cancellationToken);
            request.ResultStream = reader;
            _ = StartStream<ReportsRequest, ReportsResponse>(request, (RpcMethodFlags)129);
            return reader;
        }

        /// <summary>
        /// Opens the stream as the named session <paramref name="session"/>: after a dropped link, or a restart of this
        /// process or of the server, opening the same name again continues after the last item committed.
        /// </summary>
        public System.Collections.Generic.IAsyncEnumerable<WebSocketLite.Examples.TradingDesk.Shared.Models.ExecutionReport> ReportsAsync(long afterSeq, WebSocketLite.Shared.RpcStreamSession session, System.Threading.CancellationToken cancellationToken = default)
        {
            ReportsRequest request = new ReportsRequest(
                afterSeq
            );
            request.StreamCancellation = cancellationToken;
            var reader = new RpcStreamReader<WebSocketLite.Examples.TradingDesk.Shared.Models.ExecutionReport>(session, cancellationToken);
            request.ResultStream = reader;
            request.CallSession = session;
            _ = StartStream<ReportsRequest, ReportsResponse>(request, (RpcMethodFlags)129);
            return reader;
        }

        /// <summary>Dispatches an incoming notification or call to its event; other requests go to the base class.</summary>
        public override bool AcceptRequestReceived(RpcRequestEventArgs e)
        {
            switch (e.Request)
            {
                case SignInRequest request:
                {
                    var handler = _signInReceived;
                    if (handler is not null)
                    {
                        SignInEventArgs e2 = new SignInEventArgs(this, request, (SignInResponse?)e.Response, e.CancellationToken);
                        handler.Invoke(e2);
                        e.Response = e2.Response;
                    }
                    return true;
                }

                case PlaceOrderRequest request:
                {
                    var handler = _placeOrderReceived;
                    if (handler is not null)
                    {
                        PlaceOrderEventArgs e2 = new PlaceOrderEventArgs(this, request, (PlaceOrderResponse?)e.Response, e.CancellationToken);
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
    /// Hosts the IDesk service on any endpoint: an RpcServer, an RpcClient, or both sides at once.
    /// <c>sender</c> in each method is the channel the call arrived on; <c>sender.Peer</c> is the connection, which
    /// can open proxies back to the caller. <see cref="Channels"/> holds the DeskProxy channels peers opened to this side.
    /// On a loopback link (RpcOptions.Loopback) the request a method receives is the caller's own object and the value it
    /// returns reaches the caller by reference: do not modify a request, or a returned value, once it is sent.
    /// </summary>
    public abstract class DeskBase : IRpcRequestHandler
    {
        /// <summary>The DeskProxy channels peers opened to this side, as a copy-on-write array: read it without a lock.</summary>
        protected DeskProxy[] Channels { get; private set; } = [];
        /// <summary>The channels, changed under <see cref="_channelsLock"/>; <see cref="Channels"/> is rebuilt from it.</summary>
        private readonly List<DeskProxy> _channels = new List<DeskProxy>();
        /// <summary>Guards <see cref="_channels"/>.</summary>
        private readonly object _channelsLock = new object();

        /// <summary>The endpoint this service is hosted on.</summary>
        protected IRpcEndpoint Endpoint { get; }

        /// <summary>Hosts the service on <paramref name="endpoint"/> and starts tracking the channels its peers open.</summary>
        public DeskBase(IRpcEndpoint endpoint)
        {
            Endpoint = endpoint;
            endpoint.PeerConnected += Endpoint_PeerConnected;
            endpoint.PeerDisconnected += Endpoint_PeerDisconnected;
        }

        Type? IRpcRequestHandler.ChannelType => typeof(DeskProxy);

        Type[] IRpcRequestHandler.SupportedRequests => _supportedRequests;
        /// <summary>The request types this service handles.</summary>
        private static readonly Type[] _supportedRequests = [
            typeof(SignInRequest),
            typeof(PlaceOrderRequest),
            typeof(ReportsRequest)
        ];

        IRpcResponse? IRpcRequestHandler.ProcessRequest(RpcRequestContext context)
        {
            var channel = context.GetChannel<DeskProxy>();
            if (channel is null)
            {
                return null;
            }

            switch (context.Request)
            {
                case SignInRequest rx:
                {
                    return new SignInResponse(SignIn(channel, rx, context.CancellationToken));
                }

                case PlaceOrderRequest rx:
                {
                    return new PlaceOrderResponse(PlaceOrder(channel, rx, context.CancellationToken));
                }
            }

            return null;
        }

        async Task<IRpcResponse?> IRpcRequestHandler.ProcessRequestAsync(RpcRequestContext context)
        {
            var channel = context.GetChannel<DeskProxy>();
            if (channel is null)
            {
                return null;
            }

            switch (context.Request)
            {
                case SignInRequest rx:
                {
                    var task = SignInAsync(channel, rx, context.CancellationToken);
                    if (task != null)
                    {
                        return new SignInResponse(await task);
                    }
                    return null;
                }

                case PlaceOrderRequest rx:
                {
                    var task = PlaceOrderAsync(channel, rx, context.CancellationToken);
                    if (task != null)
                    {
                        return new PlaceOrderResponse(await task);
                    }
                    return null;
                }

                case ReportsRequest rx:
                {
                    // The result stream: the handler returns the source, the stream sends its items as the consumer asks
                    // for them and ends it when the consumer stops (the token) or the link ends.
                    var stream = rx.ResultStream;
                    if (stream is null)
                    {
                        return null;
                    }
                    if (RpcStreams.Continues(rx.Session))
                    {
                        // A named session's producer that was waiting for its client took the call over.
                        return new ReportsResponse();
                    }
                    var source = Reports(channel, rx, stream.CancellationToken);
                    if (source is null)
                    {
                        return null;
                    }
                    stream.Start(source);
                    return new ReportsResponse();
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

        /// <summary>Adds an inbound DeskProxy channel to <see cref="Channels"/> and raises <see cref="OnChannelAdded"/>.</summary>
        private void Peer_ChannelReserved(RpcChannel channel)
        {
            // Only channels the remote side opened: those are the callers this service serves and broadcasts to.
            if (channel.IsInbound && channel is DeskProxy proxyChannel)
            {
                lock (_channelsLock)
                {
                    _channels.Add(proxyChannel);
                    Channels = _channels.ToArray();
                }

                OnChannelAdded(proxyChannel);
            }
        }

        /// <summary>Removes a released inbound channel from <see cref="Channels"/> and raises <see cref="OnChannelRemoved"/>.</summary>
        private void Peer_ChannelReleased(RpcChannel channel)
        {
            if (channel.IsInbound && channel is DeskProxy proxyChannel)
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
                    OnChannelRemoved(proxyChannel);
                }
            }
        }

        /// <summary>Called when a peer connects to the endpoint. Does nothing by default.</summary>
        protected virtual void OnPeerConnected(RpcPeer peer)
        {
        }

        /// <summary>Called when a peer opened a DeskProxy channel to this side. Does nothing by default.</summary>
        protected virtual void OnChannelAdded(DeskProxy channel)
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
        protected virtual void OnChannelRemoved(DeskProxy channel)
        {
        }


        /// <summary>Handles SignIn synchronously. Called when SignInAsync returns null (its default): override one of the two.</summary>
        protected virtual WebSocketLite.Examples.TradingDesk.Shared.Models.SignInResult SignIn(DeskProxy sender, SignInRequest request, CancellationToken cancellationToken)
        {
            return default(WebSocketLite.Examples.TradingDesk.Shared.Models.SignInResult)!;
        }

        /// <summary>Handles SignIn asynchronously. Return null (the default) to have SignIn handle the call instead.</summary>
        protected virtual Task<WebSocketLite.Examples.TradingDesk.Shared.Models.SignInResult>? SignInAsync(DeskProxy sender, SignInRequest request, CancellationToken cancellationToken)
        {
            return null;
        }

        /// <summary>Handles PlaceOrder synchronously. Called when PlaceOrderAsync returns null (its default): override one of the two.</summary>
        protected virtual WebSocketLite.Examples.TradingDesk.Shared.Models.OrderAck PlaceOrder(DeskProxy sender, PlaceOrderRequest request, CancellationToken cancellationToken)
        {
            return default(WebSocketLite.Examples.TradingDesk.Shared.Models.OrderAck)!;
        }

        /// <summary>Handles PlaceOrder asynchronously. Return null (the default) to have PlaceOrder handle the call instead.</summary>
        protected virtual Task<WebSocketLite.Examples.TradingDesk.Shared.Models.OrderAck>? PlaceOrderAsync(DeskProxy sender, PlaceOrderRequest request, CancellationToken cancellationToken)
        {
            return null;
        }

        /// <summary>Returns the items of the stream. <paramref name="cancellationToken"/> is cancelled when the consumer stops or the link ends.</summary>
        protected virtual System.Collections.Generic.IAsyncEnumerable<WebSocketLite.Examples.TradingDesk.Shared.Models.ExecutionReport>? Reports(DeskProxy sender, ReportsRequest request, CancellationToken cancellationToken)
        {
            return null;
        }

    }

    [global::MemoryPack.MemoryPackable]
    /// <summary>The request of SignIn. Once sent it must not be modified by either side: on a loopback link it is passed by reference.</summary>
    public sealed partial class SignInRequest : IRpcRequest
    {
        public readonly string User;

        public readonly string Password;

        private static readonly WebSocketLite.Shared.StringFormatterTextAttribute _passwordFormatter = new(30, "(Null)", true);

        [global::MemoryPack.MemoryPackIgnore]
        RpcMethodFlags IRpcRequest.MethodFlags => (RpcMethodFlags)4;

        [global::MemoryPack.MemoryPackConstructor]
        public SignInRequest(string user, string password)
        {
            User = user;
            Password = password;
        }

        /// <summary>For logs: the type and every parameter.</summary>
        public override string ToString()
        {
            StringBuilder sb = new();
            sb.Append($"Type: {nameof(SignInRequest)}");
            sb.Append($"; {nameof(User)}: {User}");
            sb.Append($"; {nameof(Password)}: {_passwordFormatter.Format(Password)}");

            return sb.ToString();
        }
    }

    [global::MemoryPack.MemoryPackable]
    /// <summary>The response of SignIn. Once returned it must not be modified by either side: on a loopback link it is passed by reference.</summary>
    public sealed partial class SignInResponse : IRpcResponse
    {
        public readonly WebSocketLite.Examples.TradingDesk.Shared.Models.SignInResult Result;

        [global::MemoryPack.MemoryPackConstructor]
        public SignInResponse(WebSocketLite.Examples.TradingDesk.Shared.Models.SignInResult result)
        {
            Result = result;
        }

        /// <summary>For logs: the type and every result.</summary>
        public override string ToString()
        {
            StringBuilder sb = new();
            sb.Append($"Type: {nameof(SignInResponse)}");
            sb.Append($"; {nameof(Result)}: {Result}");

            return sb.ToString();
        }
    }

    /// <summary>An incoming SignIn call raised by DeskProxy.SignInReceived.</summary>
    public sealed class SignInEventArgs
    {
        /// <summary>The channel the call arrived on.</summary>
        public readonly DeskProxy Sender;

        /// <summary>The request.</summary>
        public readonly SignInRequest Request;

        /// <summary>Cancelled when the link ends.</summary>
        public readonly CancellationToken CancellationToken;

        /// <summary>The answer to send back; null sends an empty answer.</summary>
        public SignInResponse? Response;

        /// <summary>The arguments of one incoming call.</summary>
        public SignInEventArgs(DeskProxy sender, SignInRequest request, SignInResponse? response, CancellationToken cancellationToken)
        {
            Sender = sender;
            Request = request;
            Response = response;
            CancellationToken = cancellationToken;
        }
    }

    /// <summary>Handles an incoming SignIn call (see SignInEventArgs).</summary>
    public delegate void SignInDelegate(SignInEventArgs e);

    [global::MemoryPack.MemoryPackable]
    /// <summary>The request of PlaceOrder. Once sent it must not be modified by either side: on a loopback link it is passed by reference.</summary>
    public sealed partial class PlaceOrderRequest : IRpcRequest
    {
        public readonly WebSocketLite.Examples.TradingDesk.Shared.Models.NewOrder Order;

        [global::MemoryPack.MemoryPackIgnore]
        RpcMethodFlags IRpcRequest.MethodFlags => (RpcMethodFlags)4;

        [global::MemoryPack.MemoryPackConstructor]
        public PlaceOrderRequest(WebSocketLite.Examples.TradingDesk.Shared.Models.NewOrder order)
        {
            Order = order;
        }

        /// <summary>For logs: the type and every parameter.</summary>
        public override string ToString()
        {
            StringBuilder sb = new();
            sb.Append($"Type: {nameof(PlaceOrderRequest)}");
            sb.Append($"; {nameof(Order)}: {Order}");

            return sb.ToString();
        }
    }

    [global::MemoryPack.MemoryPackable]
    /// <summary>The response of PlaceOrder. Once returned it must not be modified by either side: on a loopback link it is passed by reference.</summary>
    public sealed partial class PlaceOrderResponse : IRpcResponse
    {
        public readonly WebSocketLite.Examples.TradingDesk.Shared.Models.OrderAck Result;

        [global::MemoryPack.MemoryPackConstructor]
        public PlaceOrderResponse(WebSocketLite.Examples.TradingDesk.Shared.Models.OrderAck result)
        {
            Result = result;
        }

        /// <summary>For logs: the type and every result.</summary>
        public override string ToString()
        {
            StringBuilder sb = new();
            sb.Append($"Type: {nameof(PlaceOrderResponse)}");
            sb.Append($"; {nameof(Result)}: {Result}");

            return sb.ToString();
        }
    }

    /// <summary>An incoming PlaceOrder call raised by DeskProxy.PlaceOrderReceived.</summary>
    public sealed class PlaceOrderEventArgs
    {
        /// <summary>The channel the call arrived on.</summary>
        public readonly DeskProxy Sender;

        /// <summary>The request.</summary>
        public readonly PlaceOrderRequest Request;

        /// <summary>Cancelled when the link ends.</summary>
        public readonly CancellationToken CancellationToken;

        /// <summary>The answer to send back; null sends an empty answer.</summary>
        public PlaceOrderResponse? Response;

        /// <summary>The arguments of one incoming call.</summary>
        public PlaceOrderEventArgs(DeskProxy sender, PlaceOrderRequest request, PlaceOrderResponse? response, CancellationToken cancellationToken)
        {
            Sender = sender;
            Request = request;
            Response = response;
            CancellationToken = cancellationToken;
        }
    }

    /// <summary>Handles an incoming PlaceOrder call (see PlaceOrderEventArgs).</summary>
    public delegate void PlaceOrderDelegate(PlaceOrderEventArgs e);

    [global::MemoryPack.MemoryPackable]
    /// <summary>The request of Reports. Once sent it must not be modified by either side: on a loopback link it is passed by reference.</summary>
    public sealed partial class ReportsRequest : IRpcStreamRequest
    {
        public readonly long AfterSeq;

        [global::MemoryPack.MemoryPackIgnore]
        RpcMethodFlags IRpcRequest.MethodFlags => (RpcMethodFlags)129;

        /// <summary>The result stream: the reader the proxy returned, or on the receiving side the producer end the handler's items go to.</summary>
        [global::MemoryPack.MemoryPackIgnore]
        public IRpcStreamResult<WebSocketLite.Examples.TradingDesk.Shared.Models.ExecutionReport>? ResultStream;

        /// <summary>The id of the result stream on the call's channel (set by the transport).</summary>
        public ushort ResultStreamId;

        /// <summary>The named session's streams ([StreamId:16][From:8] each, stream parameters first), or null (set by the transport).</summary>
        public byte[]? Sessions;

        /// <summary>Calling side: the named session the call opens (see the proxy's overload with an RpcStreamSession).</summary>
        [global::MemoryPack.MemoryPackIgnore]
        public RpcStreamSession? CallSession;

        /// <summary>Receiving side: the named session the caller opened and where each stream continues (null without one).</summary>
        [global::MemoryPack.MemoryPackIgnore]
        public RpcStreamResume? Session;

        /// <summary>Calling side: stops the stream parameters' producers when cancelled.</summary>
        [global::MemoryPack.MemoryPackIgnore]
        public CancellationToken StreamCancellation;

        private object? _openedStreams;

        [global::MemoryPack.MemoryPackIgnore]
        object? IRpcStreamRequest.OpenedStreams
        {
            get => _openedStreams;
            set => _openedStreams = value;
        }

        void IRpcStreamRequest.OpenStreams(ref RpcStreamContext context)
        {
            context.BeginSessions(CallSession);
            ResultStreamId = context.OpenResult<WebSocketLite.Examples.TradingDesk.Shared.Models.ExecutionReport>(ResultStream);
            Sessions = context.EndSessions(out Session);
        }

        void IRpcStreamRequest.BindStreams(ref RpcStreamContext context)
        {
            context.BeginSessions(Sessions);
            ResultStream = context.BindResult<WebSocketLite.Examples.TradingDesk.Shared.Models.ExecutionReport>(ResultStreamId);
            Session = context.EndSessions();
        }

        void IRpcStreamRequest.EndStreams(RpcFailedResponse? failure)
        {
            if (RpcStreams.EndResult<WebSocketLite.Examples.TradingDesk.Shared.Models.ExecutionReport>(ResultStream, this, failure))
            {
                return;
            }
            ((IRpcStreamRequest)this).EndInputs();
        }

        void IRpcStreamRequest.EndInputs()
        {
        }

        public ReportsRequest(long afterSeq)
        {
            AfterSeq = afterSeq;
        }

        [global::MemoryPack.MemoryPackConstructor]
        private ReportsRequest(long afterSeq, ushort resultStreamId, byte[]? sessions)
        {
            AfterSeq = afterSeq;
            ResultStreamId = resultStreamId;
            Sessions = sessions;
        }

        /// <summary>For logs: the type and every parameter.</summary>
        public override string ToString()
        {
            StringBuilder sb = new();
            sb.Append($"Type: {nameof(ReportsRequest)}");
            sb.Append($"; {nameof(AfterSeq)}: {AfterSeq}");

            return sb.ToString();
        }
    }

    [global::MemoryPack.MemoryPackable]
    /// <summary>The response of Reports. Once returned it must not be modified by either side: on a loopback link it is passed by reference.</summary>
    public sealed partial class ReportsResponse : IRpcResponse
    {

        [global::MemoryPack.MemoryPackConstructor]
        public ReportsResponse()
        {
        }

        /// <summary>The one instance: the response carries nothing, so handlers answer with it instead of allocating one per call.</summary>
        public static readonly ReportsResponse Empty = new();

        /// <summary>For logs: the type and every result.</summary>
        public override string ToString()
        {
            return $"Type: {nameof(ReportsResponse)}";
        }
    }

    /// <summary>An incoming Reports call raised by DeskProxy.ReportsReceived.</summary>
    public sealed class ReportsEventArgs
    {
        /// <summary>The channel the call arrived on.</summary>
        public readonly DeskProxy Sender;

        /// <summary>The request.</summary>
        public readonly ReportsRequest Request;

        /// <summary>Cancelled when the link ends.</summary>
        public readonly CancellationToken CancellationToken;

        /// <summary>The answer to send back; null sends an empty answer.</summary>
        public ReportsResponse? Response;

        /// <summary>The arguments of one incoming call.</summary>
        public ReportsEventArgs(DeskProxy sender, ReportsRequest request, ReportsResponse? response, CancellationToken cancellationToken)
        {
            Sender = sender;
            Request = request;
            Response = response;
            CancellationToken = cancellationToken;
        }
    }

    /// <summary>Handles an incoming Reports call (see ReportsEventArgs).</summary>
    public delegate void ReportsDelegate(ReportsEventArgs e);
}