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
    /// The calls that MarketDataProxy makes on the remote IMarketData service: only the members the service
    /// includes (its own methods and the inherited ones selected by Inherited / RpcInclude / RpcExclude), so a member left
    /// out cannot be called. Implemented by MarketDataProxy; use it for code that only calls the service, and for test doubles.
    /// </summary>
    public interface IMarketDataRemote
    {
        System.Threading.Tasks.Task<WebSocketLite.Examples.TradingDesk.Shared.Models.Instrument[]> InstrumentsAsync();

        void InstrumentsOneWay();

        System.Threading.Tasks.Task<WebSocketLite.Examples.TradingDesk.Shared.Models.PriceQuote> QuoteAsync(string symbol, WebSocketLite.Examples.TradingDesk.Shared.Models.Side side, long quantity);

        void QuoteOneWay(string symbol, WebSocketLite.Examples.TradingDesk.Shared.Models.Side side, long quantity);

        System.Collections.Generic.IAsyncEnumerable<WebSocketLite.Examples.TradingDesk.Shared.Models.PriceTick> TicksAsync(string[] symbols, System.Threading.CancellationToken cancellationToken = default);
    }

    /// <summary>
    /// Calls the IMarketData service on the other side of a channel, and raises the XxxReceived events for calls
    /// the other side makes on it. The same proxy works on a socket link and on an in-memory loopback link to an endpoint
    /// in this process (RpcOptions.Loopback), where requests and responses are passed by reference without serialization:
    /// once sent, a request must not be modified by either side, nor a response once returned.
    /// </summary>
    public sealed class MarketDataProxy : RpcChannel, IRpcProxy, IMarketDataRemote
    {
        /// <summary>The codes of this service's methods in its assembly's contract layout (for reference and logs): the request
        /// of a method has id 2 * code and its response 2 * code + 1, offset by the assembly's start. Codes follow the order of
        /// service and method names, so adding or removing a method can renumber others: both sides must be built from the same contracts.</summary>
        public enum Methods : ushort
        {
            Instruments = 14,
            Quote = 15,
            Ticks = 16,
        }

        public event InstrumentsDelegate? InstrumentsReceived
        {
            add
            {
                // Register first so a push that arrives right after the subscribe is not missed.
                // The subscribe is a one-way send (queued synchronously, no thread hop), sent once per event and
                // again whenever the channel is restored on a new link.
                _instrumentsReceived += value;
                SubscribeEvent("Instruments");
            }
            remove
            {
                _instrumentsReceived -= value;
                if (_instrumentsReceived is null)
                {
                    UnsubscribeEvent("Instruments");
                }
            }
        }
        /// <summary>Handlers of incoming Instruments calls; the proxy subscribes to the call on the peer while this has handlers.</summary>
        private event InstrumentsDelegate? _instrumentsReceived;

        public event QuoteDelegate? QuoteReceived
        {
            add
            {
                // Register first so a push that arrives right after the subscribe is not missed.
                // The subscribe is a one-way send (queued synchronously, no thread hop), sent once per event and
                // again whenever the channel is restored on a new link.
                _quoteReceived += value;
                SubscribeEvent("Quote");
            }
            remove
            {
                _quoteReceived -= value;
                if (_quoteReceived is null)
                {
                    UnsubscribeEvent("Quote");
                }
            }
        }
        /// <summary>Handlers of incoming Quote calls; the proxy subscribes to the call on the peer while this has handlers.</summary>
        private event QuoteDelegate? _quoteReceived;


        

        public async System.Threading.Tasks.Task<WebSocketLite.Examples.TradingDesk.Shared.Models.Instrument[]> InstrumentsAsync()
        {
            InstrumentsResponse response = await SendRequestAsync<InstrumentsRequest, InstrumentsResponse>(new InstrumentsRequest(), (RpcMethodFlags)1);
            return response.Result;
        }

        public void InstrumentsOneWay()
        {
            _ = SendRequestAsync<InstrumentsRequest>(new InstrumentsRequest(), (RpcMethodFlags)1);
        }

        public async System.Threading.Tasks.Task<WebSocketLite.Examples.TradingDesk.Shared.Models.PriceQuote> QuoteAsync(string symbol, WebSocketLite.Examples.TradingDesk.Shared.Models.Side side, long quantity)
        {
            QuoteResponse response = await SendRequestAsync<QuoteRequest, QuoteResponse>(new QuoteRequest(
                symbol,
                side,
                quantity
            ));
            return response.Result;
        }

        public void QuoteOneWay(string symbol, WebSocketLite.Examples.TradingDesk.Shared.Models.Side side, long quantity)
        {
            _ = SendRequestAsync<QuoteRequest>(new QuoteRequest(
                symbol,
                side,
                quantity
            ));
        }

        /// <summary>Calls Ticks and returns its result stream at once: the call runs behind the reader and fails it if it fails. Cancelling <paramref name="cancellationToken"/> stops the stream.</summary>
        public System.Collections.Generic.IAsyncEnumerable<WebSocketLite.Examples.TradingDesk.Shared.Models.PriceTick> TicksAsync(string[] symbols, System.Threading.CancellationToken cancellationToken = default)
        {
            TicksRequest request = new TicksRequest(
                symbols
            );
            request.StreamCancellation = cancellationToken;
            var reader = new RpcStreamReader<WebSocketLite.Examples.TradingDesk.Shared.Models.PriceTick>(cancellationToken);
            request.ResultStream = reader;
            _ = StartStream<TicksRequest, TicksResponse>(request, (RpcMethodFlags)128);
            return reader;
        }

        /// <summary>
        /// Opens the stream as the named session <paramref name="session"/>: after a dropped link, or a restart of this
        /// process or of the server, opening the same name again continues after the last item committed.
        /// </summary>
        public System.Collections.Generic.IAsyncEnumerable<WebSocketLite.Examples.TradingDesk.Shared.Models.PriceTick> TicksAsync(string[] symbols, WebSocketLite.Shared.RpcStreamSession session, System.Threading.CancellationToken cancellationToken = default)
        {
            TicksRequest request = new TicksRequest(
                symbols
            );
            request.StreamCancellation = cancellationToken;
            var reader = new RpcStreamReader<WebSocketLite.Examples.TradingDesk.Shared.Models.PriceTick>(session, cancellationToken);
            request.ResultStream = reader;
            request.CallSession = session;
            _ = StartStream<TicksRequest, TicksResponse>(request, (RpcMethodFlags)128);
            return reader;
        }

        /// <summary>Dispatches an incoming notification or call to its event; other requests go to the base class.</summary>
        public override bool AcceptRequestReceived(RpcRequestEventArgs e)
        {
            switch (e.Request)
            {
                case InstrumentsRequest request:
                {
                    var handler = _instrumentsReceived;
                    if (handler is not null)
                    {
                        InstrumentsEventArgs e2 = new InstrumentsEventArgs(this, request, (InstrumentsResponse?)e.Response, e.CancellationToken);
                        handler.Invoke(e2);
                        e.Response = e2.Response;
                    }
                    return true;
                }

                case QuoteRequest request:
                {
                    var handler = _quoteReceived;
                    if (handler is not null)
                    {
                        QuoteEventArgs e2 = new QuoteEventArgs(this, request, (QuoteResponse?)e.Response, e.CancellationToken);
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
    /// Hosts the IMarketData service on any endpoint: an RpcServer, an RpcClient, or both sides at once.
    /// <c>sender</c> in each method is the channel the call arrived on; <c>sender.Peer</c> is the connection, which
    /// can open proxies back to the caller. <see cref="Channels"/> holds the MarketDataProxy channels peers opened to this side.
    /// On a loopback link (RpcOptions.Loopback) the request a method receives is the caller's own object and the value it
    /// returns reaches the caller by reference: do not modify a request, or a returned value, once it is sent.
    /// </summary>
    public abstract class MarketDataBase : IRpcRequestHandler
    {
        /// <summary>The MarketDataProxy channels peers opened to this side, as a copy-on-write array: read it without a lock.</summary>
        protected MarketDataProxy[] Channels { get; private set; } = [];
        /// <summary>The channels, changed under <see cref="_channelsLock"/>; <see cref="Channels"/> is rebuilt from it.</summary>
        private readonly List<MarketDataProxy> _channels = new List<MarketDataProxy>();
        /// <summary>Guards <see cref="_channels"/>.</summary>
        private readonly object _channelsLock = new object();

        /// <summary>The endpoint this service is hosted on.</summary>
        protected IRpcEndpoint Endpoint { get; }

        /// <summary>Hosts the service on <paramref name="endpoint"/> and starts tracking the channels its peers open.</summary>
        public MarketDataBase(IRpcEndpoint endpoint)
        {
            Endpoint = endpoint;
            endpoint.PeerConnected += Endpoint_PeerConnected;
            endpoint.PeerDisconnected += Endpoint_PeerDisconnected;
        }

        Type? IRpcRequestHandler.ChannelType => typeof(MarketDataProxy);

        Type[] IRpcRequestHandler.SupportedRequests => _supportedRequests;
        /// <summary>The request types this service handles.</summary>
        private static readonly Type[] _supportedRequests = [
            typeof(InstrumentsRequest),
            typeof(QuoteRequest),
            typeof(TicksRequest)
        ];

        IRpcResponse? IRpcRequestHandler.ProcessRequest(RpcRequestContext context)
        {
            var channel = context.GetChannel<MarketDataProxy>();
            if (channel is null)
            {
                return null;
            }

            switch (context.Request)
            {
                case InstrumentsRequest rx:
                {
                    return new InstrumentsResponse(Instruments(channel, rx, context.CancellationToken));
                }

                case QuoteRequest rx:
                {
                    return new QuoteResponse(Quote(channel, rx, context.CancellationToken));
                }
            }

            return null;
        }

        async Task<IRpcResponse?> IRpcRequestHandler.ProcessRequestAsync(RpcRequestContext context)
        {
            var channel = context.GetChannel<MarketDataProxy>();
            if (channel is null)
            {
                return null;
            }

            switch (context.Request)
            {
                case InstrumentsRequest rx:
                {
                    var task = InstrumentsAsync(channel, rx, context.CancellationToken);
                    if (task != null)
                    {
                        return new InstrumentsResponse(await task);
                    }
                    return null;
                }

                case QuoteRequest rx:
                {
                    var task = QuoteAsync(channel, rx, context.CancellationToken);
                    if (task != null)
                    {
                        return new QuoteResponse(await task);
                    }
                    return null;
                }

                case TicksRequest rx:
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
                        return new TicksResponse();
                    }
                    var source = Ticks(channel, rx, stream.CancellationToken);
                    if (source is null)
                    {
                        return null;
                    }
                    stream.Start(source);
                    return new TicksResponse();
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

        /// <summary>Adds an inbound MarketDataProxy channel to <see cref="Channels"/> and raises <see cref="OnChannelAdded"/>.</summary>
        private void Peer_ChannelReserved(RpcChannel channel)
        {
            // Only channels the remote side opened: those are the callers this service serves and broadcasts to.
            if (channel.IsInbound && channel is MarketDataProxy proxyChannel)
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
            if (channel.IsInbound && channel is MarketDataProxy proxyChannel)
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

        /// <summary>Called when a peer opened a MarketDataProxy channel to this side. Does nothing by default.</summary>
        protected virtual void OnChannelAdded(MarketDataProxy channel)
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
        protected virtual void OnChannelRemoved(MarketDataProxy channel)
        {
        }


        /// <summary>Handles Instruments synchronously. Called when InstrumentsAsync returns null (its default): override one of the two.</summary>
        protected virtual WebSocketLite.Examples.TradingDesk.Shared.Models.Instrument[] Instruments(MarketDataProxy sender, InstrumentsRequest request, CancellationToken cancellationToken)
        {
            return default(WebSocketLite.Examples.TradingDesk.Shared.Models.Instrument[])!;
        }

        /// <summary>Handles Instruments asynchronously. Return null (the default) to have Instruments handle the call instead.</summary>
        protected virtual Task<WebSocketLite.Examples.TradingDesk.Shared.Models.Instrument[]>? InstrumentsAsync(MarketDataProxy sender, InstrumentsRequest request, CancellationToken cancellationToken)
        {
            return null;
        }

        /// <summary>Handles Quote synchronously. Called when QuoteAsync returns null (its default): override one of the two.</summary>
        protected virtual WebSocketLite.Examples.TradingDesk.Shared.Models.PriceQuote Quote(MarketDataProxy sender, QuoteRequest request, CancellationToken cancellationToken)
        {
            return default(WebSocketLite.Examples.TradingDesk.Shared.Models.PriceQuote)!;
        }

        /// <summary>Handles Quote asynchronously. Return null (the default) to have Quote handle the call instead.</summary>
        protected virtual Task<WebSocketLite.Examples.TradingDesk.Shared.Models.PriceQuote>? QuoteAsync(MarketDataProxy sender, QuoteRequest request, CancellationToken cancellationToken)
        {
            return null;
        }

        /// <summary>Returns the items of the stream. <paramref name="cancellationToken"/> is cancelled when the consumer stops or the link ends.</summary>
        protected virtual System.Collections.Generic.IAsyncEnumerable<WebSocketLite.Examples.TradingDesk.Shared.Models.PriceTick>? Ticks(MarketDataProxy sender, TicksRequest request, CancellationToken cancellationToken)
        {
            return null;
        }

    }

    [global::MemoryPack.MemoryPackable]
    /// <summary>The request of Instruments. Once sent it must not be modified by either side: on a loopback link it is passed by reference.</summary>
    public sealed partial class InstrumentsRequest : IRpcRequest
    {

        [global::MemoryPack.MemoryPackIgnore]
        RpcMethodFlags IRpcRequest.MethodFlags => (RpcMethodFlags)1;

        [global::MemoryPack.MemoryPackConstructor]
        public InstrumentsRequest()
        {
        }

        /// <summary>For logs: the type and every parameter.</summary>
        public override string ToString()
        {
            return $"Type: {nameof(InstrumentsRequest)}";
        }
    }

    [global::MemoryPack.MemoryPackable]
    /// <summary>The response of Instruments. Once returned it must not be modified by either side: on a loopback link it is passed by reference.</summary>
    public sealed partial class InstrumentsResponse : IRpcResponse
    {
        public readonly WebSocketLite.Examples.TradingDesk.Shared.Models.Instrument[] Result;

        private static readonly WebSocketLite.Shared.StringFormatterItemsCountAttribute _resultFormatter = new("(Null)");

        [global::MemoryPack.MemoryPackConstructor]
        public InstrumentsResponse(WebSocketLite.Examples.TradingDesk.Shared.Models.Instrument[] result)
        {
            Result = result;
        }

        /// <summary>For logs: the type and every result.</summary>
        public override string ToString()
        {
            StringBuilder sb = new();
            sb.Append($"Type: {nameof(InstrumentsResponse)}");
            sb.Append($"; {nameof(Result)}: {_resultFormatter.Format(Result)}");

            return sb.ToString();
        }
    }

    /// <summary>An incoming Instruments call raised by MarketDataProxy.InstrumentsReceived.</summary>
    public sealed class InstrumentsEventArgs
    {
        /// <summary>The channel the call arrived on.</summary>
        public readonly MarketDataProxy Sender;

        /// <summary>The request.</summary>
        public readonly InstrumentsRequest Request;

        /// <summary>Cancelled when the link ends.</summary>
        public readonly CancellationToken CancellationToken;

        /// <summary>The answer to send back; null sends an empty answer.</summary>
        public InstrumentsResponse? Response;

        /// <summary>The arguments of one incoming call.</summary>
        public InstrumentsEventArgs(MarketDataProxy sender, InstrumentsRequest request, InstrumentsResponse? response, CancellationToken cancellationToken)
        {
            Sender = sender;
            Request = request;
            Response = response;
            CancellationToken = cancellationToken;
        }
    }

    /// <summary>Handles an incoming Instruments call (see InstrumentsEventArgs).</summary>
    public delegate void InstrumentsDelegate(InstrumentsEventArgs e);

    [global::MemoryPack.MemoryPackable]
    /// <summary>The request of Quote. Once sent it must not be modified by either side: on a loopback link it is passed by reference.</summary>
    public sealed partial class QuoteRequest : IRpcRequest
    {
        public readonly string Symbol;

        public readonly WebSocketLite.Examples.TradingDesk.Shared.Models.Side Side;

        public readonly long Quantity;

        private static readonly WebSocketLite.Shared.StringFormatterN0Attribute _quantityFormatter = new("(Null)");

        [global::MemoryPack.MemoryPackConstructor]
        public QuoteRequest(string symbol, WebSocketLite.Examples.TradingDesk.Shared.Models.Side side, long quantity)
        {
            Symbol = symbol;
            Side = side;
            Quantity = quantity;
        }

        /// <summary>For logs: the type and every parameter.</summary>
        public override string ToString()
        {
            StringBuilder sb = new();
            sb.Append($"Type: {nameof(QuoteRequest)}");
            sb.Append($"; {nameof(Symbol)}: {Symbol}");
            sb.Append($"; {nameof(Side)}: {Side}");
            sb.Append($"; {nameof(Quantity)}: {_quantityFormatter.Format(Quantity)}");

            return sb.ToString();
        }
    }

    [global::MemoryPack.MemoryPackable]
    /// <summary>The response of Quote. Once returned it must not be modified by either side: on a loopback link it is passed by reference.</summary>
    public sealed partial class QuoteResponse : IRpcResponse
    {
        public readonly WebSocketLite.Examples.TradingDesk.Shared.Models.PriceQuote Result;

        [global::MemoryPack.MemoryPackConstructor]
        public QuoteResponse(WebSocketLite.Examples.TradingDesk.Shared.Models.PriceQuote result)
        {
            Result = result;
        }

        /// <summary>For logs: the type and every result.</summary>
        public override string ToString()
        {
            StringBuilder sb = new();
            sb.Append($"Type: {nameof(QuoteResponse)}");
            sb.Append($"; {nameof(Result)}: {Result}");

            return sb.ToString();
        }
    }

    /// <summary>An incoming Quote call raised by MarketDataProxy.QuoteReceived.</summary>
    public sealed class QuoteEventArgs
    {
        /// <summary>The channel the call arrived on.</summary>
        public readonly MarketDataProxy Sender;

        /// <summary>The request.</summary>
        public readonly QuoteRequest Request;

        /// <summary>Cancelled when the link ends.</summary>
        public readonly CancellationToken CancellationToken;

        /// <summary>The answer to send back; null sends an empty answer.</summary>
        public QuoteResponse? Response;

        /// <summary>The arguments of one incoming call.</summary>
        public QuoteEventArgs(MarketDataProxy sender, QuoteRequest request, QuoteResponse? response, CancellationToken cancellationToken)
        {
            Sender = sender;
            Request = request;
            Response = response;
            CancellationToken = cancellationToken;
        }
    }

    /// <summary>Handles an incoming Quote call (see QuoteEventArgs).</summary>
    public delegate void QuoteDelegate(QuoteEventArgs e);

    [global::MemoryPack.MemoryPackable]
    /// <summary>The request of Ticks. Once sent it must not be modified by either side: on a loopback link it is passed by reference.</summary>
    public sealed partial class TicksRequest : IRpcStreamRequest
    {
        public readonly string[] Symbols;

        private static readonly WebSocketLite.Shared.StringFormatterItemsListAttribute _symbolsFormatter = new("; ", "(Empty)", "(Null)", 4);

        [global::MemoryPack.MemoryPackIgnore]
        RpcMethodFlags IRpcRequest.MethodFlags => (RpcMethodFlags)128;

        /// <summary>The result stream: the reader the proxy returned, or on the receiving side the producer end the handler's items go to.</summary>
        [global::MemoryPack.MemoryPackIgnore]
        public IRpcStreamResult<WebSocketLite.Examples.TradingDesk.Shared.Models.PriceTick>? ResultStream;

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
            ResultStreamId = context.OpenResult<WebSocketLite.Examples.TradingDesk.Shared.Models.PriceTick>(ResultStream);
            Sessions = context.EndSessions(out Session);
        }

        void IRpcStreamRequest.BindStreams(ref RpcStreamContext context)
        {
            context.BeginSessions(Sessions);
            ResultStream = context.BindResult<WebSocketLite.Examples.TradingDesk.Shared.Models.PriceTick>(ResultStreamId);
            Session = context.EndSessions();
        }

        void IRpcStreamRequest.EndStreams(RpcFailedResponse? failure)
        {
            if (RpcStreams.EndResult<WebSocketLite.Examples.TradingDesk.Shared.Models.PriceTick>(ResultStream, this, failure))
            {
                return;
            }
            ((IRpcStreamRequest)this).EndInputs();
        }

        void IRpcStreamRequest.EndInputs()
        {
        }

        public TicksRequest(string[] symbols)
        {
            Symbols = symbols;
        }

        [global::MemoryPack.MemoryPackConstructor]
        private TicksRequest(string[] symbols, ushort resultStreamId, byte[]? sessions)
        {
            Symbols = symbols;
            ResultStreamId = resultStreamId;
            Sessions = sessions;
        }

        /// <summary>For logs: the type and every parameter.</summary>
        public override string ToString()
        {
            StringBuilder sb = new();
            sb.Append($"Type: {nameof(TicksRequest)}");
            sb.Append($"; {nameof(Symbols)}: {_symbolsFormatter.Format(Symbols)}");

            return sb.ToString();
        }
    }

    [global::MemoryPack.MemoryPackable]
    /// <summary>The response of Ticks. Once returned it must not be modified by either side: on a loopback link it is passed by reference.</summary>
    public sealed partial class TicksResponse : IRpcResponse
    {

        [global::MemoryPack.MemoryPackConstructor]
        public TicksResponse()
        {
        }

        /// <summary>The one instance: the response carries nothing, so handlers answer with it instead of allocating one per call.</summary>
        public static readonly TicksResponse Empty = new();

        /// <summary>For logs: the type and every result.</summary>
        public override string ToString()
        {
            return $"Type: {nameof(TicksResponse)}";
        }
    }

    /// <summary>An incoming Ticks call raised by MarketDataProxy.TicksReceived.</summary>
    public sealed class TicksEventArgs
    {
        /// <summary>The channel the call arrived on.</summary>
        public readonly MarketDataProxy Sender;

        /// <summary>The request.</summary>
        public readonly TicksRequest Request;

        /// <summary>Cancelled when the link ends.</summary>
        public readonly CancellationToken CancellationToken;

        /// <summary>The answer to send back; null sends an empty answer.</summary>
        public TicksResponse? Response;

        /// <summary>The arguments of one incoming call.</summary>
        public TicksEventArgs(MarketDataProxy sender, TicksRequest request, TicksResponse? response, CancellationToken cancellationToken)
        {
            Sender = sender;
            Request = request;
            Response = response;
            CancellationToken = cancellationToken;
        }
    }

    /// <summary>Handles an incoming Ticks call (see TicksEventArgs).</summary>
    public delegate void TicksDelegate(TicksEventArgs e);
}