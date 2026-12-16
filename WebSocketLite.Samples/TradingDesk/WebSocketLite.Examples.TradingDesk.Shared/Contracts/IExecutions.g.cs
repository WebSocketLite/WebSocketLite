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
    /// The calls that ExecutionsProxy makes on the remote IExecutions service: only the members the service
    /// includes (its own methods and the inherited ones selected by Inherited / RpcInclude / RpcExclude), so a member left
    /// out cannot be called. Implemented by ExecutionsProxy; use it for code that only calls the service, and for test doubles.
    /// </summary>
    public interface IExecutionsRemote
    {
        System.Threading.Tasks.Task<long> RecordAsync(WebSocketLite.Examples.TradingDesk.Shared.Models.ExecutionReport report);

        void RecordOneWay(WebSocketLite.Examples.TradingDesk.Shared.Models.ExecutionReport report);

        System.Collections.Generic.IAsyncEnumerable<WebSocketLite.Examples.TradingDesk.Shared.Models.ExecutionReport> ReplayAsync(string account, long afterSeq, System.Threading.CancellationToken cancellationToken = default);
    }

    /// <summary>
    /// Calls the IExecutions service on the other side of a channel, and raises the XxxReceived events for calls
    /// the other side makes on it. The same proxy works on a socket link and on an in-memory loopback link to an endpoint
    /// in this process (RpcOptions.Loopback), where requests and responses are passed by reference without serialization:
    /// once sent, a request must not be modified by either side, nor a response once returned.
    /// </summary>
    public sealed class ExecutionsProxy : RpcChannel, IRpcProxy, IExecutionsRemote
    {
        /// <summary>The codes of this service's methods in its assembly's contract layout (for reference and logs): the request
        /// of a method has id 2 * code and its response 2 * code + 1, offset by the assembly's start. Codes follow the order of
        /// service and method names, so adding or removing a method can renumber others: both sides must be built from the same contracts.</summary>
        public enum Methods : ushort
        {
            Record = 4,
            Replay = 5,
        }

        public event RecordDelegate? RecordReceived
        {
            add
            {
                // Register first so a push that arrives right after the subscribe is not missed.
                // The subscribe is a one-way send (queued synchronously, no thread hop), sent once per event and
                // again whenever the channel is restored on a new link.
                _recordReceived += value;
                SubscribeEvent("Record");
            }
            remove
            {
                _recordReceived -= value;
                if (_recordReceived is null)
                {
                    UnsubscribeEvent("Record");
                }
            }
        }
        /// <summary>Handlers of incoming Record calls; the proxy subscribes to the call on the peer while this has handlers.</summary>
        private event RecordDelegate? _recordReceived;


        

        public async System.Threading.Tasks.Task<long> RecordAsync(WebSocketLite.Examples.TradingDesk.Shared.Models.ExecutionReport report)
        {
            RecordResponse response = await SendRequestAsync<RecordRequest, RecordResponse>(new RecordRequest(
                report
            ));
            return response.Result;
        }

        public void RecordOneWay(WebSocketLite.Examples.TradingDesk.Shared.Models.ExecutionReport report)
        {
            _ = SendRequestAsync<RecordRequest>(new RecordRequest(
                report
            ));
        }

        /// <summary>Calls Replay and returns its result stream at once: the call runs behind the reader and fails it if it fails. Cancelling <paramref name="cancellationToken"/> stops the stream.</summary>
        public System.Collections.Generic.IAsyncEnumerable<WebSocketLite.Examples.TradingDesk.Shared.Models.ExecutionReport> ReplayAsync(string account, long afterSeq, System.Threading.CancellationToken cancellationToken = default)
        {
            ReplayRequest request = new ReplayRequest(
                account,
                afterSeq
            );
            request.StreamCancellation = cancellationToken;
            var reader = new RpcStreamReader<WebSocketLite.Examples.TradingDesk.Shared.Models.ExecutionReport>(cancellationToken);
            request.ResultStream = reader;
            _ = StartStream<ReplayRequest, ReplayResponse>(request, (RpcMethodFlags)129);
            return reader;
        }

        /// <summary>
        /// Opens the stream as the named session <paramref name="session"/>: after a dropped link, or a restart of this
        /// process or of the server, opening the same name again continues after the last item committed.
        /// </summary>
        public System.Collections.Generic.IAsyncEnumerable<WebSocketLite.Examples.TradingDesk.Shared.Models.ExecutionReport> ReplayAsync(string account, long afterSeq, WebSocketLite.Shared.RpcStreamSession session, System.Threading.CancellationToken cancellationToken = default)
        {
            ReplayRequest request = new ReplayRequest(
                account,
                afterSeq
            );
            request.StreamCancellation = cancellationToken;
            var reader = new RpcStreamReader<WebSocketLite.Examples.TradingDesk.Shared.Models.ExecutionReport>(session, cancellationToken);
            request.ResultStream = reader;
            request.CallSession = session;
            _ = StartStream<ReplayRequest, ReplayResponse>(request, (RpcMethodFlags)129);
            return reader;
        }

        /// <summary>Dispatches an incoming notification or call to its event; other requests go to the base class.</summary>
        public override bool AcceptRequestReceived(RpcRequestEventArgs e)
        {
            switch (e.Request)
            {
                case RecordRequest request:
                {
                    var handler = _recordReceived;
                    if (handler is not null)
                    {
                        RecordEventArgs e2 = new RecordEventArgs(this, request, (RecordResponse?)e.Response, e.CancellationToken);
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
    /// Hosts the IExecutions service on any endpoint: an RpcServer, an RpcClient, or both sides at once.
    /// <c>sender</c> in each method is the channel the call arrived on; <c>sender.Peer</c> is the connection, which
    /// can open proxies back to the caller. <see cref="Channels"/> holds the ExecutionsProxy channels peers opened to this side.
    /// On a loopback link (RpcOptions.Loopback) the request a method receives is the caller's own object and the value it
    /// returns reaches the caller by reference: do not modify a request, or a returned value, once it is sent.
    /// </summary>
    public abstract class ExecutionsBase : IRpcRequestHandler
    {
        /// <summary>The ExecutionsProxy channels peers opened to this side, as a copy-on-write array: read it without a lock.</summary>
        protected ExecutionsProxy[] Channels { get; private set; } = [];
        /// <summary>The channels, changed under <see cref="_channelsLock"/>; <see cref="Channels"/> is rebuilt from it.</summary>
        private readonly List<ExecutionsProxy> _channels = new List<ExecutionsProxy>();
        /// <summary>Guards <see cref="_channels"/>.</summary>
        private readonly object _channelsLock = new object();

        /// <summary>The endpoint this service is hosted on.</summary>
        protected IRpcEndpoint Endpoint { get; }

        /// <summary>Hosts the service on <paramref name="endpoint"/> and starts tracking the channels its peers open.</summary>
        public ExecutionsBase(IRpcEndpoint endpoint)
        {
            Endpoint = endpoint;
            endpoint.PeerConnected += Endpoint_PeerConnected;
            endpoint.PeerDisconnected += Endpoint_PeerDisconnected;
        }

        Type? IRpcRequestHandler.ChannelType => typeof(ExecutionsProxy);

        Type[] IRpcRequestHandler.SupportedRequests => _supportedRequests;
        /// <summary>The request types this service handles.</summary>
        private static readonly Type[] _supportedRequests = [
            typeof(RecordRequest),
            typeof(ReplayRequest)
        ];

        IRpcResponse? IRpcRequestHandler.ProcessRequest(RpcRequestContext context)
        {
            var channel = context.GetChannel<ExecutionsProxy>();
            if (channel is null)
            {
                return null;
            }

            switch (context.Request)
            {
                case RecordRequest rx:
                {
                    return new RecordResponse(Record(channel, rx, context.CancellationToken));
                }
            }

            return null;
        }

        async Task<IRpcResponse?> IRpcRequestHandler.ProcessRequestAsync(RpcRequestContext context)
        {
            var channel = context.GetChannel<ExecutionsProxy>();
            if (channel is null)
            {
                return null;
            }

            switch (context.Request)
            {
                case RecordRequest rx:
                {
                    var task = RecordAsync(channel, rx, context.CancellationToken);
                    if (task != null)
                    {
                        return new RecordResponse(await task);
                    }
                    return null;
                }

                case ReplayRequest rx:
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
                        return new ReplayResponse();
                    }
                    var source = Replay(channel, rx, stream.CancellationToken);
                    if (source is null)
                    {
                        return null;
                    }
                    stream.Start(source);
                    return new ReplayResponse();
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

        /// <summary>Adds an inbound ExecutionsProxy channel to <see cref="Channels"/> and raises <see cref="OnChannelAdded"/>.</summary>
        private void Peer_ChannelReserved(RpcChannel channel)
        {
            // Only channels the remote side opened: those are the callers this service serves and broadcasts to.
            if (channel.IsInbound && channel is ExecutionsProxy proxyChannel)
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
            if (channel.IsInbound && channel is ExecutionsProxy proxyChannel)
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

        /// <summary>Called when a peer opened a ExecutionsProxy channel to this side. Does nothing by default.</summary>
        protected virtual void OnChannelAdded(ExecutionsProxy channel)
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
        protected virtual void OnChannelRemoved(ExecutionsProxy channel)
        {
        }


        /// <summary>Handles Record synchronously. Called when RecordAsync returns null (its default): override one of the two.</summary>
        protected virtual long Record(ExecutionsProxy sender, RecordRequest request, CancellationToken cancellationToken)
        {
            return default(long)!;
        }

        /// <summary>Handles Record asynchronously. Return null (the default) to have Record handle the call instead.</summary>
        protected virtual Task<long>? RecordAsync(ExecutionsProxy sender, RecordRequest request, CancellationToken cancellationToken)
        {
            return null;
        }

        /// <summary>Returns the items of the stream. <paramref name="cancellationToken"/> is cancelled when the consumer stops or the link ends.</summary>
        protected virtual System.Collections.Generic.IAsyncEnumerable<WebSocketLite.Examples.TradingDesk.Shared.Models.ExecutionReport>? Replay(ExecutionsProxy sender, ReplayRequest request, CancellationToken cancellationToken)
        {
            return null;
        }

    }

    [global::MemoryPack.MemoryPackable]
    /// <summary>The request of Record. Once sent it must not be modified by either side: on a loopback link it is passed by reference.</summary>
    public sealed partial class RecordRequest : IRpcRequest
    {
        public readonly WebSocketLite.Examples.TradingDesk.Shared.Models.ExecutionReport Report;

        [global::MemoryPack.MemoryPackConstructor]
        public RecordRequest(WebSocketLite.Examples.TradingDesk.Shared.Models.ExecutionReport report)
        {
            Report = report;
        }

        /// <summary>For logs: the type and every parameter.</summary>
        public override string ToString()
        {
            StringBuilder sb = new();
            sb.Append($"Type: {nameof(RecordRequest)}");
            sb.Append($"; {nameof(Report)}: {Report}");

            return sb.ToString();
        }
    }

    [global::MemoryPack.MemoryPackable]
    /// <summary>The response of Record. Once returned it must not be modified by either side: on a loopback link it is passed by reference.</summary>
    public sealed partial class RecordResponse : IRpcResponse
    {
        public readonly long Result;

        [global::MemoryPack.MemoryPackConstructor]
        public RecordResponse(long result)
        {
            Result = result;
        }

        /// <summary>For logs: the type and every result.</summary>
        public override string ToString()
        {
            StringBuilder sb = new();
            sb.Append($"Type: {nameof(RecordResponse)}");
            sb.Append($"; {nameof(Result)}: {Result}");

            return sb.ToString();
        }
    }

    /// <summary>An incoming Record call raised by ExecutionsProxy.RecordReceived.</summary>
    public sealed class RecordEventArgs
    {
        /// <summary>The channel the call arrived on.</summary>
        public readonly ExecutionsProxy Sender;

        /// <summary>The request.</summary>
        public readonly RecordRequest Request;

        /// <summary>Cancelled when the link ends.</summary>
        public readonly CancellationToken CancellationToken;

        /// <summary>The answer to send back; null sends an empty answer.</summary>
        public RecordResponse? Response;

        /// <summary>The arguments of one incoming call.</summary>
        public RecordEventArgs(ExecutionsProxy sender, RecordRequest request, RecordResponse? response, CancellationToken cancellationToken)
        {
            Sender = sender;
            Request = request;
            Response = response;
            CancellationToken = cancellationToken;
        }
    }

    /// <summary>Handles an incoming Record call (see RecordEventArgs).</summary>
    public delegate void RecordDelegate(RecordEventArgs e);

    [global::MemoryPack.MemoryPackable]
    /// <summary>The request of Replay. Once sent it must not be modified by either side: on a loopback link it is passed by reference.</summary>
    public sealed partial class ReplayRequest : IRpcStreamRequest
    {
        public readonly string Account;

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

        public ReplayRequest(string account, long afterSeq)
        {
            Account = account;
            AfterSeq = afterSeq;
        }

        [global::MemoryPack.MemoryPackConstructor]
        private ReplayRequest(string account, long afterSeq, ushort resultStreamId, byte[]? sessions)
        {
            Account = account;
            AfterSeq = afterSeq;
            ResultStreamId = resultStreamId;
            Sessions = sessions;
        }

        /// <summary>For logs: the type and every parameter.</summary>
        public override string ToString()
        {
            StringBuilder sb = new();
            sb.Append($"Type: {nameof(ReplayRequest)}");
            sb.Append($"; {nameof(Account)}: {Account}");
            sb.Append($"; {nameof(AfterSeq)}: {AfterSeq}");

            return sb.ToString();
        }
    }

    [global::MemoryPack.MemoryPackable]
    /// <summary>The response of Replay. Once returned it must not be modified by either side: on a loopback link it is passed by reference.</summary>
    public sealed partial class ReplayResponse : IRpcResponse
    {

        [global::MemoryPack.MemoryPackConstructor]
        public ReplayResponse()
        {
        }

        /// <summary>The one instance: the response carries nothing, so handlers answer with it instead of allocating one per call.</summary>
        public static readonly ReplayResponse Empty = new();

        /// <summary>For logs: the type and every result.</summary>
        public override string ToString()
        {
            return $"Type: {nameof(ReplayResponse)}";
        }
    }

    /// <summary>An incoming Replay call raised by ExecutionsProxy.ReplayReceived.</summary>
    public sealed class ReplayEventArgs
    {
        /// <summary>The channel the call arrived on.</summary>
        public readonly ExecutionsProxy Sender;

        /// <summary>The request.</summary>
        public readonly ReplayRequest Request;

        /// <summary>Cancelled when the link ends.</summary>
        public readonly CancellationToken CancellationToken;

        /// <summary>The answer to send back; null sends an empty answer.</summary>
        public ReplayResponse? Response;

        /// <summary>The arguments of one incoming call.</summary>
        public ReplayEventArgs(ExecutionsProxy sender, ReplayRequest request, ReplayResponse? response, CancellationToken cancellationToken)
        {
            Sender = sender;
            Request = request;
            Response = response;
            CancellationToken = cancellationToken;
        }
    }

    /// <summary>Handles an incoming Replay call (see ReplayEventArgs).</summary>
    public delegate void ReplayDelegate(ReplayEventArgs e);
}