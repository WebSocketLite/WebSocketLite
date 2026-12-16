// Copyright (c) 2026 Kirill Prokopenko (websocketlite@outlook.com).
// Sample code under the MIT License: use, copy and change it freely, in any project.
// The WebSocketLite packages it uses have their own license. See LICENSE.txt.

using WebSocketLite.Examples.TradingDesk.Shared.Contracts;
using WebSocketLite.Shared;

namespace WebSocketLite.Examples.TradingDesk.App
{
    /// <summary>
    /// Hosted by this app: other traders' apps call it at "@gateway/&lt;this trader&gt;", relayed by the gateway. The handler
    /// runs in the browser.
    /// </summary>
    public sealed class TraderService : TraderBase
    {
        /// <summary>Shows a whisper on the page.</summary>
        private readonly Action<string, string> _onWhisper;

        /// <summary>The service on <paramref name="endpoint"/> (the app's client).</summary>
        public TraderService(IRpcEndpoint endpoint, Action<string, string> onWhisper) : base(endpoint)
        {
            _onWhisper = onWhisper;
        }

        /// <summary>A whisper from another trader's app.</summary>
        protected override void Whisper(TraderProxy sender, WhisperRequest request, CancellationToken cancellationToken)
        {
            _onWhisper(request.From, request.Text);
        }
    }
}
