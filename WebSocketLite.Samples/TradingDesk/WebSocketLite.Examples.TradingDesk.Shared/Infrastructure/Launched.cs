// Copyright (c) 2026 Kirill Prokopenko (websocketlite@outlook.com).
// Sample code under the MIT License: use, copy and change it freely, in any project.
// The WebSocketLite packages it uses have their own license. See LICENSE.txt.

using System.Diagnostics;
using System.Globalization;

namespace WebSocketLite.Examples.TradingDesk.Shared.Infrastructure
{
    /// <summary>
    /// For the node programs when the launcher starts them: "--parent &lt;pid&gt;" on the command line names the launcher, and
    /// the node stops when it exits (also when it is killed, which Ctrl+C in the launcher's console does not need).
    /// </summary>
    public static class Launched
    {
        /// <summary>The process id given by "--parent", or 0.</summary>
        public static int ParentOf(string[] args)
        {
            for (int i = 0; i + 1 < args.Length; i++)
            {
                if (args[i] == "--parent")
                {
                    return int.Parse(args[i + 1], CultureInfo.InvariantCulture);
                }
            }
            return 0;
        }

        /// <summary>Calls <paramref name="stop"/> once the "--parent" process of <paramref name="args"/> has exited; nothing without one.</summary>
        public static void StopWith(string[] args, Action stop)
        {
            int parent = ParentOf(args);
            if (parent != 0)
            {
                _ = WatchAsync(parent, stop);
            }
        }

        /// <summary>Waits for process <paramref name="id"/> to exit, then calls <paramref name="stop"/>.</summary>
        private static async Task WatchAsync(int id, Action stop)
        {
            try
            {
                using Process parent = Process.GetProcessById(id);
                await parent.WaitForExitAsync().ConfigureAwait(false);
            }
            catch (ArgumentException)
            {
                // Gone already.
            }
            stop();
        }
    }
}
