// Copyright (c) 2026 Kirill Prokopenko (websocketlite@outlook.com).
// Sample code under the MIT License: use, copy and change it freely, in any project.
// The WebSocketLite packages it uses have their own license. See LICENSE.txt.

using System.Globalization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using WebSocketLite.Client;
using WebSocketLite.Examples.TradingDesk.Shared.Contracts;
using WebSocketLite.Examples.TradingDesk.Shared.Models;
using WebSocketLite.Shared;

namespace WebSocketLite.Examples.TradingDesk.App
{
    /// <summary>
    /// The signed-in trader of this tab: the link to the gateway (an <see cref="RpcClient"/> whose endpoint Name is the
    /// account, so the gateway can list the app as its child agent), the token from SignIn and the floor (<see cref="Floor"/>:
    /// chat, presence, tape), which lives as long as the sign-in so the chat follows the trader to every page. The login page
    /// signs in; the layout and the pages call <see cref="OpenAsync"/>. The token is kept in sessionStorage (per tab), so a reload signs in again without the
    /// password until the token expires, and three tabs can hold three different traders.
    /// </summary>
    public sealed class TraderSession : IAsyncDisposable
    {
        /// <summary>sessionStorage key of the saved sign-in.</summary>
        private const string StorageKey = "wsl-desk:session";

        /// <summary>The app's configuration (wwwroot/appsettings.json: where to dial).</summary>
        private readonly IConfiguration _configuration;
        /// <summary>Logging for the client.</summary>
        private readonly ILoggerFactory _loggerFactory;
        /// <summary>Browser storage.</summary>
        private readonly IJSRuntime _js;

        /// <summary>The link to the gateway, or null when signed out.</summary>
        public RpcClient? Client { get; private set; }

        /// <summary>The sign-in, or null when signed out.</summary>
        public SignInResult? SignIn { get; private set; }

        /// <summary>Why the last session ended (shown by the login page), or null.</summary>
        public string? EndedBecause { get; set; }

        /// <summary>True with a link and a sign-in.</summary>
        public bool IsSignedIn => Client is not null && SignIn is not null;

        /// <summary>The floor (chat, presence, tape) once <see cref="OpenAsync"/> succeeded, null before and after sign-out.</summary>
        public TraderFloor? Floor { get; private set; }

        /// <summary>The open in progress or done (one per sign-in), or null.</summary>
        private Task<bool>? _opening;
        /// <summary>True between a password sign-in and the floor join it leads to (the others see "signed in", not "back").</summary>
        private bool _fresh;

        /// <summary>A session for this tab.</summary>
        public TraderSession(IConfiguration configuration, ILoggerFactory loggerFactory, IJSRuntime js)
        {
            _configuration = configuration;
            _loggerFactory = loggerFactory;
            _js = js;
        }

        /// <summary>
        /// Connects as <paramref name="account"/> and signs in with the password (checked by the db node behind the gateway).
        /// Throws with the gateway's message when refused.
        /// </summary>
        public async Task SignInAsync(string account, string password, CancellationToken cancellationToken)
        {
            await SignOutAsync(null);
            RpcClient client = await ConnectAsync(account, cancellationToken);
            try
            {
                // On a channel of its own, without a token; every channel after this one carries the token.
                SignInResult result;
                using (DeskProxy login = await client.GetProxyAsync<DeskProxy>())
                {
                    result = await login.SignInAsync(account, password);
                }
                Client = client;
                SignIn = result;
                EndedBecause = null;
                _fresh = true;
                _opening = null;
                await _js.InvokeVoidAsync("sessionStorage.setItem", StorageKey, Save(result));
            }
            catch (Exception)
            {
                await client.DisposeAsync();
                throw;
            }
        }

        /// <summary>
        /// After a page reload: connects again with the token this tab saved, without the password. False when there is
        /// none or the gateway is not reachable; an expired token shows when the first channel uses it.
        /// </summary>
        public async Task<bool> ResumeAsync(CancellationToken cancellationToken)
        {
            if (IsSignedIn)
            {
                return true;
            }
            string? json = await _js.InvokeAsync<string?>("sessionStorage.getItem", cancellationToken, StorageKey);
            if (Load(json) is not { } saved)
            {
                return false;
            }
            try
            {
                Client = await ConnectAsync(saved.Account, cancellationToken);
            }
            catch (Exception ex)
            {
                EndedBecause = $"Could not reconnect: {ex.Message}";
                return false;
            }
            SignIn = saved;
            return true;
        }

        /// <summary>
        /// Makes the tab ready for a page: resumes the sign-in after a reload, opens the floor and joins it. Shared by the layout
        /// and the page (one open per sign-in). False when the tab is not signed in or the token was refused: the caller goes to
        /// the login page, which shows <see cref="EndedBecause"/>.
        /// </summary>
        public Task<bool> OpenAsync()
        {
            return _opening ??= OpenCoreAsync();
        }

        /// <summary>See <see cref="OpenAsync"/>.</summary>
        private async Task<bool> OpenCoreAsync()
        {
            if (!await ResumeAsync(CancellationToken.None) || Client is not { } client || SignIn is not { } signIn)
            {
                _opening = null;
                return false;
            }
            try
            {
                Floor = await TraderFloor.OpenAsync(client, signIn, resumed: !_fresh);
            }
            catch (Exception ex)
            {
                await SignOutAsync(Errors.IsUnauthorized(ex) ? "Your sign-in expired; sign in again." : Errors.Message(ex));
                return false;
            }
            _fresh = false;
            client.Disconnected += OnDisconnectedAsync;
            client.Reconnected += OnReconnectedAsync;
            return true;
        }

        /// <summary>The link dropped: the client reconnects on its own.</summary>
        private Task OnDisconnectedAsync(DisconnectReason reason)
        {
            Floor?.SetStatus($"Disconnected ({reason}), reconnecting...");
            return Task.CompletedTask;
        }

        /// <summary>The link is back: join the floor again (see <see cref="TraderFloor.RejoinAsync"/>).</summary>
        private Task OnReconnectedAsync()
        {
            return Floor is { } floor ? floor.RejoinAsync() : Task.CompletedTask;
        }

        /// <summary>Closes the link and forgets the sign-in; <paramref name="reason"/> is shown by the login page.</summary>
        public async Task SignOutAsync(string? reason)
        {
            EndedBecause = reason;
            SignIn = null;
            _opening = null;
            if (Floor is { } floor)
            {
                Floor = null;
                try
                {
                    await floor.LeaveAsync();
                }
                catch (Exception)
                {
                    // The others see a lost link instead.
                }
                floor.Dispose();
            }
            if (Client is { } client)
            {
                Client = null;
                client.Disconnected -= OnDisconnectedAsync;
                client.Reconnected -= OnReconnectedAsync;
                await client.DisposeAsync();
            }
            await _js.InvokeVoidAsync("sessionStorage.removeItem", StorageKey);
        }

        /// <summary>Connects to the gateway with endpoint Name = <paramref name="account"/>, hosting the whisper service.</summary>
        private async Task<RpcClient> ConnectAsync(string account, CancellationToken cancellationToken)
        {
            RpcOptions options = RpcConfiguration.Load(_configuration, "gateway");
            options.Name = account;
            var client = new RpcClient(options, null, _loggerFactory, c => [new TraderService(c, OnWhisper)]);
            try
            {
                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                timeout.CancelAfter(TimeSpan.FromSeconds(15));
                await client.ConnectAsync(ConnectionMode.Wait, timeout.Token);
                return client;
            }
            catch (Exception)
            {
                await client.DisposeAsync();
                throw;
            }
        }

        /// <summary>A whisper for the floor's chat (called by the whisper service on the link's dispatch loop).</summary>
        private void OnWhisper(string from, string text)
        {
            Floor?.OnWhisper(from, text);
        }

        /// <summary>Closes the link.</summary>
        public async ValueTask DisposeAsync()
        {
            if (Client is { } client)
            {
                Client = null;
                await client.DisposeAsync();
            }
        }

        /// <summary>The sign-in as this tab keeps it: "account|token|call sign|previous login ticks|display name".</summary>
        private static string Save(SignInResult result)
        {
            string previous = result.PreviousLoginUtc is { } at ? at.Ticks.ToString(CultureInfo.InvariantCulture) : string.Empty;
            return string.Join('|', result.Account, Convert.ToBase64String(result.Token), result.CallSign, previous, result.DisplayName);
        }

        /// <summary>The sign-in saved by <see cref="Save"/>, or null when there is none or it does not parse.</summary>
        private static SignInResult? Load(string? saved)
        {
            string[] parts = saved?.Split('|', 5) ?? [];
            if (parts.Length != 5)
            {
                return null;
            }
            try
            {
                return new SignInResult
                {
                    Account = parts[0],
                    Token = Convert.FromBase64String(parts[1]),
                    CallSign = parts[2],
                    PreviousLoginUtc = parts[3].Length == 0 ? null : new DateTime(long.Parse(parts[3], CultureInfo.InvariantCulture), DateTimeKind.Utc),
                    DisplayName = parts[4]
                };
            }
            catch (FormatException)
            {
                return null;
            }
        }
    }
}
