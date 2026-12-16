// Copyright (c) 2026 Kirill Prokopenko (websocketlite@outlook.com).
// Sample code under the MIT License: use, copy and change it freely, in any project.
// The WebSocketLite packages it uses have their own license. See LICENSE.txt.

using WebSocketLite.Examples.TradingDesk.Shared.Contracts;
using WebSocketLite.Examples.TradingDesk.Shared.Models;
using WebSocketLite.Shared;

namespace WebSocketLite.Examples.TradingDesk.Db
{
    /// <summary>
    /// The accounts service on the db node. Only agents of the network "backend" reach it (the gateway asks it at every sign-in);
    /// the password arrives encrypted (RequireEncryption) over the plain link.
    /// </summary>
    public sealed class AccountsService : AccountsBase
    {
        /// <summary>The database.</summary>
        private readonly AccountStore _store;

        /// <summary>The service on <paramref name="endpoint"/>, over <paramref name="store"/>.</summary>
        public AccountsService(IRpcEndpoint endpoint, AccountStore store) : base(endpoint)
        {
            _store = store;
        }

        /// <summary>
        /// Checks the password on the thread pool: PBKDF2 takes tens of milliseconds, and the link's other calls (every
        /// sign-in of every app comes over the gateway's one link) should not wait behind it.
        /// </summary>
        protected override async Task<LoginResult>? VerifyAsync(AccountsProxy sender, VerifyRequest request, CancellationToken cancellationToken)
        {
            string account = request.Account.Trim();
            string password = request.Password;
            LoginResult result = await Task.Run(() => _store.Verify(account, password), cancellationToken);
            Console.WriteLine(result.Ok ? $"login: {result.Account}" : $"login refused: {account} ({result.Message})");
            return result;
        }
    }
}
