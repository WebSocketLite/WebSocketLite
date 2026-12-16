// Copyright (c) 2026 Kirill Prokopenko (websocketlite@outlook.com).
// Sample code under the MIT License: use, copy and change it freely, in any project.
// The WebSocketLite packages it uses have their own license. See LICENSE.txt.

using WebSocketLite.Examples.TradingDesk.Shared.Models;
using WebSocketLite.Shared;

namespace WebSocketLite.Examples.TradingDesk.Shared.Contracts
{
    /// <summary>
    /// The trading floor: a mesh group "floor" of every signed-in app. The gateway hosts it (the apps join there); the orders
    /// node hosts it too, only to send: its prints reach the members on the gateway because groups of a mesh agent are
    /// mesh-wide. A user's tabs form the group <c>Groups.User(account)</c>.
    /// The apps keep the floor channel open on every page: the chat and the presence notifications follow the trader around.
    /// </summary>
    [RpcService(Groups = true)]
    public interface IFloor
    {
        // App to gateway.

        /// <summary>
        /// Joins the floor. The channel must carry the sign-in token (checked once per channel). <paramref name="resumed"/> is
        /// false right after a sign-in with the password and true when a tab comes back (reconnect, reload): the others see
        /// "signed in" or "back".
        /// </summary>
        void Join(bool resumed);

        /// <summary>Leaves the floor before signing out, so the others see "signed out" at once (not a lost link).</summary>
        void Leave();

        /// <summary>The traders on the floor now.</summary>
        [return: StringFormatterItemsList]
        string[] Traders();

        /// <summary>Says something to everyone on the floor.</summary>
        void Say([StringFormatterText(80)] string text);

        // Pushed to groups (raised as PrintReceived, ChatReceived, ... on the app's proxy).

        /// <summary>A fill on the tape, sent by the orders node to the whole floor.</summary>
        void Print(TapePrint print);

        /// <summary>A floor chat line.</summary>
        void Chat(string user, [StringFormatterText(80)] string text);

        /// <summary>A trader came or went (sent when their first tab joins or their last tab leaves).</summary>
        void Presence(string user, PresenceChange change);

        /// <summary>A note for every tab of one trader (sent to the user group).</summary>
        void Notice([StringFormatterText(120)] string text);
    }
}
