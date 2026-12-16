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
    /// The calls that TradeStoreProxy makes on the remote ITradeStore service: only the members the service
    /// includes (its own methods and the inherited ones selected by Inherited / RpcInclude / RpcExclude), so a member left
    /// out cannot be called. Implemented by TradeStoreProxy; use it for code that only calls the service, and for test doubles.
    /// </summary>
    public interface ITradeStoreRemote
    {
        System.Threading.Tasks.Task<bool> SaveAsync(WebSocketLite.Examples.TradingDesk.Shared.Models.ExecutionReport report);

        void SaveOneWay(WebSocketLite.Examples.TradingDesk.Shared.Models.ExecutionReport report);
    }

    /// <summary>
    /// Calls the ITradeStore service on the other side of a channel, and raises the XxxReceived events for calls
    /// the other side makes on it. The same proxy works on a socket link and on an in-memory loopback link to an endpoint
    /// in this process (RpcOptions.Loopback), where requests and responses are passed by reference without serialization:
    /// once sent, a request must not be modified by either side, nor a response once returned.
    /// </summary>
    public sealed class TradeStoreProxy : RpcChannel, IRpcProxy, ITradeStoreRemote
    {
        /// <summary>The codes of this service's methods in its assembly's contract layout (for reference and logs): the request
        /// of a method has id 2 * code and its response 2 * code + 1, offset by the assembly's start. Codes follow the order of
        /// service and method names, so adding or removing a method can renumber others: both sides must be built from the same contracts.</summary>
        public enum Methods : ushort
        {
            Save = 17,
        }

        public event SaveDelegate? SaveReceived
        {
            add
            {
                // Register first so a push that arrives right after the subscribe is not missed.
                // The subscribe is a one-way send (queued synchronously, no thread hop), sent once per event and
                // again whenever the channel is restored on a new link.
                _saveReceived += value;
                SubscribeEvent("Save");
            }
            remove
            {
                _saveReceived -= value;
                if (_saveReceived is null)
                {
                    UnsubscribeEvent("Save");
                }
            }
        }
        /// <summary>Handlers of incoming Save calls; the proxy subscribes to the call on the peer while this has handlers.</summary>
        private event SaveDelegate? _saveReceived;


        

        public async System.Threading.Tasks.Task<bool> SaveAsync(WebSocketLite.Examples.TradingDesk.Shared.Models.ExecutionReport report)
        {
            SaveResponse response = await SendRequestAsync<SaveRequest, SaveResponse>(new SaveRequest(
                report
            ));
            return response.Result;
        }

        public void SaveOneWay(WebSocketLite.Examples.TradingDesk.Shared.Models.ExecutionReport report)
        {
            _ = SendRequestAsync<SaveRequest>(new SaveRequest(
                report
            ));
        }

        /// <summary>Dispatches an incoming notification or call to its event; other requests go to the base class.</summary>
        public override bool AcceptRequestReceived(RpcRequestEventArgs e)
        {
            switch (e.Request)
            {
                case SaveRequest request:
                {
                    var handler = _saveReceived;
                    if (handler is not null)
                    {
                        SaveEventArgs e2 = new SaveEventArgs(this, request, (SaveResponse?)e.Response, e.CancellationToken);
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
    /// Hosts the ITradeStore service on any endpoint: an RpcServer, an RpcClient, or both sides at once.
    /// <c>sender</c> in each method is the channel the call arrived on; <c>sender.Peer</c> is the connection, which
    /// can open proxies back to the caller. <see cref="Channels"/> holds the TradeStoreProxy channels peers opened to this side.
    /// On a loopback link (RpcOptions.Loopback) the request a method receives is the caller's own object and the value it
    /// returns reaches the caller by reference: do not modify a request, or a returned value, once it is sent.
    /// </summary>
    public abstract class TradeStoreBase : IRpcRequestHandler
    {
        /// <summary>The TradeStoreProxy channels peers opened to this side, as a copy-on-write array: read it without a lock.</summary>
        protected TradeStoreProxy[] Channels { get; private set; } = [];
        /// <summary>The channels, changed under <see cref="_channelsLock"/>; <see cref="Channels"/> is rebuilt from it.</summary>
        private readonly List<TradeStoreProxy> _channels = new List<TradeStoreProxy>();
        /// <summary>Guards <see cref="_channels"/>.</summary>
        private readonly object _channelsLock = new object();

        /// <summary>The endpoint this service is hosted on.</summary>
        protected IRpcEndpoint Endpoint { get; }

        /// <summary>Hosts the service on <paramref name="endpoint"/> and starts tracking the channels its peers open.</summary>
        public TradeStoreBase(IRpcEndpoint endpoint)
        {
            Endpoint = endpoint;
            endpoint.PeerConnected += Endpoint_PeerConnected;
            endpoint.PeerDisconnected += Endpoint_PeerDisconnected;
        }

        Type? IRpcRequestHandler.ChannelType => typeof(TradeStoreProxy);

        Type[] IRpcRequestHandler.SupportedRequests => _supportedRequests;
        /// <summary>The request types this service handles.</summary>
        private static readonly Type[] _supportedRequests = [
            typeof(SaveRequest)
        ];

        IRpcResponse? IRpcRequestHandler.ProcessRequest(RpcRequestContext context)
        {
            var channel = context.GetChannel<TradeStoreProxy>();
            if (channel is null)
            {
                return null;
            }

            switch (context.Request)
            {
                case SaveRequest rx:
                {
                    return new SaveResponse(Save(channel, rx, context.CancellationToken));
                }
            }

            return null;
        }

        async Task<IRpcResponse?> IRpcRequestHandler.ProcessRequestAsync(RpcRequestContext context)
        {
            var channel = context.GetChannel<TradeStoreProxy>();
            if (channel is null)
            {
                return null;
            }

            switch (context.Request)
            {
                case SaveRequest rx:
                {
                    var task = SaveAsync(channel, rx, context.CancellationToken);
                    if (task != null)
                    {
                        return new SaveResponse(await task);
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

        /// <summary>Adds an inbound TradeStoreProxy channel to <see cref="Channels"/> and raises <see cref="OnChannelAdded"/>.</summary>
        private void Peer_ChannelReserved(RpcChannel channel)
        {
            // Only channels the remote side opened: those are the callers this service serves and broadcasts to.
            if (channel.IsInbound && channel is TradeStoreProxy proxyChannel)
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
            if (channel.IsInbound && channel is TradeStoreProxy proxyChannel)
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

        /// <summary>Called when a peer opened a TradeStoreProxy channel to this side. Does nothing by default.</summary>
        protected virtual void OnChannelAdded(TradeStoreProxy channel)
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
        protected virtual void OnChannelRemoved(TradeStoreProxy channel)
        {
        }


        /// <summary>Handles Save synchronously. Called when SaveAsync returns null (its default): override one of the two.</summary>
        protected virtual bool Save(TradeStoreProxy sender, SaveRequest request, CancellationToken cancellationToken)
        {
            return default(bool)!;
        }

        /// <summary>Handles Save asynchronously. Return null (the default) to have Save handle the call instead.</summary>
        protected virtual Task<bool>? SaveAsync(TradeStoreProxy sender, SaveRequest request, CancellationToken cancellationToken)
        {
            return null;
        }

    }

    [global::MemoryPack.MemoryPackable]
    /// <summary>The request of Save. Once sent it must not be modified by either side: on a loopback link it is passed by reference.</summary>
    public sealed partial class SaveRequest : IRpcRequest
    {
        public readonly WebSocketLite.Examples.TradingDesk.Shared.Models.ExecutionReport Report;

        [global::MemoryPack.MemoryPackConstructor]
        public SaveRequest(WebSocketLite.Examples.TradingDesk.Shared.Models.ExecutionReport report)
        {
            Report = report;
        }

        /// <summary>For logs: the type and every parameter.</summary>
        public override string ToString()
        {
            StringBuilder sb = new();
            sb.Append($"Type: {nameof(SaveRequest)}");
            sb.Append($"; {nameof(Report)}: {Report}");

            return sb.ToString();
        }
    }

    [global::MemoryPack.MemoryPackable]
    /// <summary>The response of Save. Once returned it must not be modified by either side: on a loopback link it is passed by reference.</summary>
    public sealed partial class SaveResponse : IRpcResponse
    {
        public readonly bool Result;

        [global::MemoryPack.MemoryPackConstructor]
        public SaveResponse(bool result)
        {
            Result = result;
        }

        /// <summary>For logs: the type and every result.</summary>
        public override string ToString()
        {
            StringBuilder sb = new();
            sb.Append($"Type: {nameof(SaveResponse)}");
            sb.Append($"; {nameof(Result)}: {Result}");

            return sb.ToString();
        }
    }

    /// <summary>An incoming Save call raised by TradeStoreProxy.SaveReceived.</summary>
    public sealed class SaveEventArgs
    {
        /// <summary>The channel the call arrived on.</summary>
        public readonly TradeStoreProxy Sender;

        /// <summary>The request.</summary>
        public readonly SaveRequest Request;

        /// <summary>Cancelled when the link ends.</summary>
        public readonly CancellationToken CancellationToken;

        /// <summary>The answer to send back; null sends an empty answer.</summary>
        public SaveResponse? Response;

        /// <summary>The arguments of one incoming call.</summary>
        public SaveEventArgs(TradeStoreProxy sender, SaveRequest request, SaveResponse? response, CancellationToken cancellationToken)
        {
            Sender = sender;
            Request = request;
            Response = response;
            CancellationToken = cancellationToken;
        }
    }

    /// <summary>Handles an incoming Save call (see SaveEventArgs).</summary>
    public delegate void SaveDelegate(SaveEventArgs e);
}