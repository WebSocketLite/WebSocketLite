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
    /// The calls that TraderProxy makes on the remote ITrader service: only the members the service
    /// includes (its own methods and the inherited ones selected by Inherited / RpcInclude / RpcExclude), so a member left
    /// out cannot be called. Implemented by TraderProxy; use it for code that only calls the service, and for test doubles.
    /// </summary>
    public interface ITraderRemote
    {
        System.Threading.Tasks.Task WhisperAsync(string from, string text);

        void WhisperOneWay(string from, string text);
    }

    /// <summary>
    /// Calls the ITrader service on the other side of a channel, and raises the XxxReceived events for calls
    /// the other side makes on it. The same proxy works on a socket link and on an in-memory loopback link to an endpoint
    /// in this process (RpcOptions.Loopback), where requests and responses are passed by reference without serialization:
    /// once sent, a request must not be modified by either side, nor a response once returned.
    /// </summary>
    public sealed class TraderProxy : RpcChannel, IRpcProxy, ITraderRemote
    {
        /// <summary>The codes of this service's methods in its assembly's contract layout (for reference and logs): the request
        /// of a method has id 2 * code and its response 2 * code + 1, offset by the assembly's start. Codes follow the order of
        /// service and method names, so adding or removing a method can renumber others: both sides must be built from the same contracts.</summary>
        public enum Methods : ushort
        {
            Whisper = 18,
        }

        public event WhisperDelegate? WhisperReceived
        {
            add
            {
                // Register first so a push that arrives right after the subscribe is not missed.
                // The subscribe is a one-way send (queued synchronously, no thread hop), sent once per event and
                // again whenever the channel is restored on a new link.
                _whisperReceived += value;
                SubscribeEvent("Whisper");
            }
            remove
            {
                _whisperReceived -= value;
                if (_whisperReceived is null)
                {
                    UnsubscribeEvent("Whisper");
                }
            }
        }
        /// <summary>Handlers of incoming Whisper calls; the proxy subscribes to the call on the peer while this has handlers.</summary>
        private event WhisperDelegate? _whisperReceived;


        

        public async System.Threading.Tasks.Task WhisperAsync(string from, string text)
        {
            await SendRequestAsync<WhisperRequest, WhisperResponse>(new WhisperRequest(
                from,
                text
            ), (RpcMethodFlags)4);
        }

        public void WhisperOneWay(string from, string text)
        {
            _ = SendRequestAsync<WhisperRequest>(new WhisperRequest(
                from,
                text
            ), (RpcMethodFlags)4);
        }

        /// <summary>Dispatches an incoming notification or call to its event; other requests go to the base class.</summary>
        public override bool AcceptRequestReceived(RpcRequestEventArgs e)
        {
            switch (e.Request)
            {
                case WhisperRequest request:
                {
                    var handler = _whisperReceived;
                    if (handler is not null)
                    {
                        WhisperEventArgs e2 = new WhisperEventArgs(this, request, (WhisperResponse?)e.Response, e.CancellationToken);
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
    /// Hosts the ITrader service on any endpoint: an RpcServer, an RpcClient, or both sides at once.
    /// <c>sender</c> in each method is the channel the call arrived on; <c>sender.Peer</c> is the connection, which
    /// can open proxies back to the caller. <see cref="Channels"/> holds the TraderProxy channels peers opened to this side.
    /// On a loopback link (RpcOptions.Loopback) the request a method receives is the caller's own object and the value it
    /// returns reaches the caller by reference: do not modify a request, or a returned value, once it is sent.
    /// </summary>
    public abstract class TraderBase : IRpcRequestHandler
    {
        /// <summary>The TraderProxy channels peers opened to this side, as a copy-on-write array: read it without a lock.</summary>
        protected TraderProxy[] Channels { get; private set; } = [];
        /// <summary>The channels, changed under <see cref="_channelsLock"/>; <see cref="Channels"/> is rebuilt from it.</summary>
        private readonly List<TraderProxy> _channels = new List<TraderProxy>();
        /// <summary>Guards <see cref="_channels"/>.</summary>
        private readonly object _channelsLock = new object();

        /// <summary>The endpoint this service is hosted on.</summary>
        protected IRpcEndpoint Endpoint { get; }

        /// <summary>Hosts the service on <paramref name="endpoint"/> and starts tracking the channels its peers open.</summary>
        public TraderBase(IRpcEndpoint endpoint)
        {
            Endpoint = endpoint;
            endpoint.PeerConnected += Endpoint_PeerConnected;
            endpoint.PeerDisconnected += Endpoint_PeerDisconnected;
        }

        Type? IRpcRequestHandler.ChannelType => typeof(TraderProxy);

        Type[] IRpcRequestHandler.SupportedRequests => _supportedRequests;
        /// <summary>The request types this service handles.</summary>
        private static readonly Type[] _supportedRequests = [
            typeof(WhisperRequest)
        ];

        IRpcResponse? IRpcRequestHandler.ProcessRequest(RpcRequestContext context)
        {
            var channel = context.GetChannel<TraderProxy>();
            if (channel is null)
            {
                return null;
            }

            switch (context.Request)
            {
                case WhisperRequest rx:
                {
                    Whisper(channel, rx, context.CancellationToken);
                    return WhisperResponse.Empty;
                }
            }

            return null;
        }

        async Task<IRpcResponse?> IRpcRequestHandler.ProcessRequestAsync(RpcRequestContext context)
        {
            var channel = context.GetChannel<TraderProxy>();
            if (channel is null)
            {
                return null;
            }

            switch (context.Request)
            {
                case WhisperRequest rx:
                {
                    var task = WhisperAsync(channel, rx, context.CancellationToken);
                    if (task != null)
                    {
                        await task;
                        return WhisperResponse.Empty;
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

        /// <summary>Adds an inbound TraderProxy channel to <see cref="Channels"/> and raises <see cref="OnChannelAdded"/>.</summary>
        private void Peer_ChannelReserved(RpcChannel channel)
        {
            // Only channels the remote side opened: those are the callers this service serves and broadcasts to.
            if (channel.IsInbound && channel is TraderProxy proxyChannel)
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
            if (channel.IsInbound && channel is TraderProxy proxyChannel)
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

        /// <summary>Called when a peer opened a TraderProxy channel to this side. Does nothing by default.</summary>
        protected virtual void OnChannelAdded(TraderProxy channel)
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
        protected virtual void OnChannelRemoved(TraderProxy channel)
        {
        }


        /// <summary>Handles Whisper synchronously. Called when WhisperAsync returns null (its default): override one of the two.</summary>
        protected virtual void Whisper(TraderProxy sender, WhisperRequest request, CancellationToken cancellationToken)
        {
        }

        /// <summary>Handles Whisper asynchronously. Return null (the default) to have Whisper handle the call instead.</summary>
        protected virtual Task? WhisperAsync(TraderProxy sender, WhisperRequest request, CancellationToken cancellationToken)
        {
            return null;
        }

    }

    [global::MemoryPack.MemoryPackable]
    /// <summary>The request of Whisper. Once sent it must not be modified by either side: on a loopback link it is passed by reference.</summary>
    public sealed partial class WhisperRequest : IRpcRequest
    {
        public readonly string From;

        public readonly string Text;

        private static readonly WebSocketLite.Shared.StringFormatterTextAttribute _textFormatter = new(30, "(Null)", true);

        [global::MemoryPack.MemoryPackIgnore]
        RpcMethodFlags IRpcRequest.MethodFlags => (RpcMethodFlags)4;

        [global::MemoryPack.MemoryPackConstructor]
        public WhisperRequest(string from, string text)
        {
            From = from;
            Text = text;
        }

        /// <summary>For logs: the type and every parameter.</summary>
        public override string ToString()
        {
            StringBuilder sb = new();
            sb.Append($"Type: {nameof(WhisperRequest)}");
            sb.Append($"; {nameof(From)}: {From}");
            sb.Append($"; {nameof(Text)}: {_textFormatter.Format(Text)}");

            return sb.ToString();
        }
    }

    [global::MemoryPack.MemoryPackable]
    /// <summary>The response of Whisper. Once returned it must not be modified by either side: on a loopback link it is passed by reference.</summary>
    public sealed partial class WhisperResponse : IRpcResponse
    {

        [global::MemoryPack.MemoryPackConstructor]
        public WhisperResponse()
        {
        }

        /// <summary>The one instance: the response carries nothing, so handlers answer with it instead of allocating one per call.</summary>
        public static readonly WhisperResponse Empty = new();

        /// <summary>For logs: the type and every result.</summary>
        public override string ToString()
        {
            return $"Type: {nameof(WhisperResponse)}";
        }
    }

    /// <summary>An incoming Whisper call raised by TraderProxy.WhisperReceived.</summary>
    public sealed class WhisperEventArgs
    {
        /// <summary>The channel the call arrived on.</summary>
        public readonly TraderProxy Sender;

        /// <summary>The request.</summary>
        public readonly WhisperRequest Request;

        /// <summary>Cancelled when the link ends.</summary>
        public readonly CancellationToken CancellationToken;

        /// <summary>The answer to send back; null sends an empty answer.</summary>
        public WhisperResponse? Response;

        /// <summary>The arguments of one incoming call.</summary>
        public WhisperEventArgs(TraderProxy sender, WhisperRequest request, WhisperResponse? response, CancellationToken cancellationToken)
        {
            Sender = sender;
            Request = request;
            Response = response;
            CancellationToken = cancellationToken;
        }
    }

    /// <summary>Handles an incoming Whisper call (see WhisperEventArgs).</summary>
    public delegate void WhisperDelegate(WhisperEventArgs e);
}