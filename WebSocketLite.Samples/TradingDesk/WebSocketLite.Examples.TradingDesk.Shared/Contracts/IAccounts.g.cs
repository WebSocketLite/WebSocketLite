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
    /// The calls that AccountsProxy makes on the remote IAccounts service: only the members the service
    /// includes (its own methods and the inherited ones selected by Inherited / RpcInclude / RpcExclude), so a member left
    /// out cannot be called. Implemented by AccountsProxy; use it for code that only calls the service, and for test doubles.
    /// </summary>
    public interface IAccountsRemote
    {
        System.Threading.Tasks.Task<WebSocketLite.Examples.TradingDesk.Shared.Models.LoginResult> VerifyAsync(string account, string password);

        void VerifyOneWay(string account, string password);
    }

    /// <summary>
    /// Calls the IAccounts service on the other side of a channel, and raises the XxxReceived events for calls
    /// the other side makes on it. The same proxy works on a socket link and on an in-memory loopback link to an endpoint
    /// in this process (RpcOptions.Loopback), where requests and responses are passed by reference without serialization:
    /// once sent, a request must not be modified by either side, nor a response once returned.
    /// </summary>
    public sealed class AccountsProxy : RpcChannel, IRpcProxy, IAccountsRemote
    {
        /// <summary>The codes of this service's methods in its assembly's contract layout (for reference and logs): the request
        /// of a method has id 2 * code and its response 2 * code + 1, offset by the assembly's start. Codes follow the order of
        /// service and method names, so adding or removing a method can renumber others: both sides must be built from the same contracts.</summary>
        public enum Methods : ushort
        {
            Verify = 0,
        }

        public event VerifyDelegate? VerifyReceived
        {
            add
            {
                // Register first so a push that arrives right after the subscribe is not missed.
                // The subscribe is a one-way send (queued synchronously, no thread hop), sent once per event and
                // again whenever the channel is restored on a new link.
                _verifyReceived += value;
                SubscribeEvent("Verify");
            }
            remove
            {
                _verifyReceived -= value;
                if (_verifyReceived is null)
                {
                    UnsubscribeEvent("Verify");
                }
            }
        }
        /// <summary>Handlers of incoming Verify calls; the proxy subscribes to the call on the peer while this has handlers.</summary>
        private event VerifyDelegate? _verifyReceived;


        

        public async System.Threading.Tasks.Task<WebSocketLite.Examples.TradingDesk.Shared.Models.LoginResult> VerifyAsync(string account, string password)
        {
            VerifyResponse response = await SendRequestAsync<VerifyRequest, VerifyResponse>(new VerifyRequest(
                account,
                password
            ), (RpcMethodFlags)4);
            return response.Result;
        }

        public void VerifyOneWay(string account, string password)
        {
            _ = SendRequestAsync<VerifyRequest>(new VerifyRequest(
                account,
                password
            ), (RpcMethodFlags)4);
        }

        /// <summary>Dispatches an incoming notification or call to its event; other requests go to the base class.</summary>
        public override bool AcceptRequestReceived(RpcRequestEventArgs e)
        {
            switch (e.Request)
            {
                case VerifyRequest request:
                {
                    var handler = _verifyReceived;
                    if (handler is not null)
                    {
                        VerifyEventArgs e2 = new VerifyEventArgs(this, request, (VerifyResponse?)e.Response, e.CancellationToken);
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
    /// Hosts the IAccounts service on any endpoint: an RpcServer, an RpcClient, or both sides at once.
    /// <c>sender</c> in each method is the channel the call arrived on; <c>sender.Peer</c> is the connection, which
    /// can open proxies back to the caller. <see cref="Channels"/> holds the AccountsProxy channels peers opened to this side.
    /// On a loopback link (RpcOptions.Loopback) the request a method receives is the caller's own object and the value it
    /// returns reaches the caller by reference: do not modify a request, or a returned value, once it is sent.
    /// </summary>
    public abstract class AccountsBase : IRpcRequestHandler
    {
        /// <summary>The AccountsProxy channels peers opened to this side, as a copy-on-write array: read it without a lock.</summary>
        protected AccountsProxy[] Channels { get; private set; } = [];
        /// <summary>The channels, changed under <see cref="_channelsLock"/>; <see cref="Channels"/> is rebuilt from it.</summary>
        private readonly List<AccountsProxy> _channels = new List<AccountsProxy>();
        /// <summary>Guards <see cref="_channels"/>.</summary>
        private readonly object _channelsLock = new object();

        /// <summary>The endpoint this service is hosted on.</summary>
        protected IRpcEndpoint Endpoint { get; }

        /// <summary>Hosts the service on <paramref name="endpoint"/> and starts tracking the channels its peers open.</summary>
        public AccountsBase(IRpcEndpoint endpoint)
        {
            Endpoint = endpoint;
            endpoint.PeerConnected += Endpoint_PeerConnected;
            endpoint.PeerDisconnected += Endpoint_PeerDisconnected;
        }

        Type? IRpcRequestHandler.ChannelType => typeof(AccountsProxy);

        Type[] IRpcRequestHandler.SupportedRequests => _supportedRequests;
        /// <summary>The request types this service handles.</summary>
        private static readonly Type[] _supportedRequests = [
            typeof(VerifyRequest)
        ];

        IRpcResponse? IRpcRequestHandler.ProcessRequest(RpcRequestContext context)
        {
            var channel = context.GetChannel<AccountsProxy>();
            if (channel is null)
            {
                return null;
            }

            switch (context.Request)
            {
                case VerifyRequest rx:
                {
                    return new VerifyResponse(Verify(channel, rx, context.CancellationToken));
                }
            }

            return null;
        }

        async Task<IRpcResponse?> IRpcRequestHandler.ProcessRequestAsync(RpcRequestContext context)
        {
            var channel = context.GetChannel<AccountsProxy>();
            if (channel is null)
            {
                return null;
            }

            switch (context.Request)
            {
                case VerifyRequest rx:
                {
                    var task = VerifyAsync(channel, rx, context.CancellationToken);
                    if (task != null)
                    {
                        return new VerifyResponse(await task);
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

        /// <summary>Adds an inbound AccountsProxy channel to <see cref="Channels"/> and raises <see cref="OnChannelAdded"/>.</summary>
        private void Peer_ChannelReserved(RpcChannel channel)
        {
            // Only channels the remote side opened: those are the callers this service serves and broadcasts to.
            if (channel.IsInbound && channel is AccountsProxy proxyChannel)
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
            if (channel.IsInbound && channel is AccountsProxy proxyChannel)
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

        /// <summary>Called when a peer opened a AccountsProxy channel to this side. Does nothing by default.</summary>
        protected virtual void OnChannelAdded(AccountsProxy channel)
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
        protected virtual void OnChannelRemoved(AccountsProxy channel)
        {
        }


        /// <summary>Handles Verify synchronously. Called when VerifyAsync returns null (its default): override one of the two.</summary>
        protected virtual WebSocketLite.Examples.TradingDesk.Shared.Models.LoginResult Verify(AccountsProxy sender, VerifyRequest request, CancellationToken cancellationToken)
        {
            return default(WebSocketLite.Examples.TradingDesk.Shared.Models.LoginResult)!;
        }

        /// <summary>Handles Verify asynchronously. Return null (the default) to have Verify handle the call instead.</summary>
        protected virtual Task<WebSocketLite.Examples.TradingDesk.Shared.Models.LoginResult>? VerifyAsync(AccountsProxy sender, VerifyRequest request, CancellationToken cancellationToken)
        {
            return null;
        }

    }

    [global::MemoryPack.MemoryPackable]
    /// <summary>The request of Verify. Once sent it must not be modified by either side: on a loopback link it is passed by reference.</summary>
    public sealed partial class VerifyRequest : IRpcRequest
    {
        public readonly string Account;

        public readonly string Password;

        private static readonly WebSocketLite.Shared.StringFormatterTextAttribute _passwordFormatter = new(30, "(Null)", true);

        [global::MemoryPack.MemoryPackIgnore]
        RpcMethodFlags IRpcRequest.MethodFlags => (RpcMethodFlags)4;

        [global::MemoryPack.MemoryPackConstructor]
        public VerifyRequest(string account, string password)
        {
            Account = account;
            Password = password;
        }

        /// <summary>For logs: the type and every parameter.</summary>
        public override string ToString()
        {
            StringBuilder sb = new();
            sb.Append($"Type: {nameof(VerifyRequest)}");
            sb.Append($"; {nameof(Account)}: {Account}");
            sb.Append($"; {nameof(Password)}: {_passwordFormatter.Format(Password)}");

            return sb.ToString();
        }
    }

    [global::MemoryPack.MemoryPackable]
    /// <summary>The response of Verify. Once returned it must not be modified by either side: on a loopback link it is passed by reference.</summary>
    public sealed partial class VerifyResponse : IRpcResponse
    {
        public readonly WebSocketLite.Examples.TradingDesk.Shared.Models.LoginResult Result;

        [global::MemoryPack.MemoryPackConstructor]
        public VerifyResponse(WebSocketLite.Examples.TradingDesk.Shared.Models.LoginResult result)
        {
            Result = result;
        }

        /// <summary>For logs: the type and every result.</summary>
        public override string ToString()
        {
            StringBuilder sb = new();
            sb.Append($"Type: {nameof(VerifyResponse)}");
            sb.Append($"; {nameof(Result)}: {Result}");

            return sb.ToString();
        }
    }

    /// <summary>An incoming Verify call raised by AccountsProxy.VerifyReceived.</summary>
    public sealed class VerifyEventArgs
    {
        /// <summary>The channel the call arrived on.</summary>
        public readonly AccountsProxy Sender;

        /// <summary>The request.</summary>
        public readonly VerifyRequest Request;

        /// <summary>Cancelled when the link ends.</summary>
        public readonly CancellationToken CancellationToken;

        /// <summary>The answer to send back; null sends an empty answer.</summary>
        public VerifyResponse? Response;

        /// <summary>The arguments of one incoming call.</summary>
        public VerifyEventArgs(AccountsProxy sender, VerifyRequest request, VerifyResponse? response, CancellationToken cancellationToken)
        {
            Sender = sender;
            Request = request;
            Response = response;
            CancellationToken = cancellationToken;
        }
    }

    /// <summary>Handles an incoming Verify call (see VerifyEventArgs).</summary>
    public delegate void VerifyDelegate(VerifyEventArgs e);
}