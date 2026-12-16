// Copyright (c) 2026 Kirill Prokopenko (websocketlite@outlook.com).
// Sample code under the MIT License: use, copy and change it freely, in any project.
// The WebSocketLite packages it uses have their own license. See LICENSE.txt.

namespace WebSocketLite.Examples.TradingDesk.Shared.Infrastructure
{
    /// <summary>
    /// Wakes every waiter at once when something changed (a new journal entry, a price move). A waiter takes <see cref="Next"/>
    /// before it looks at the data, so a change between its look and its wait is never missed. One task per change, not per waiter.
    /// </summary>
    public sealed class Pulse
    {
        /// <summary>Completed by the next <see cref="Fire"/>.</summary>
        private TaskCompletionSource _next = new(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <summary>Completes on the next <see cref="Fire"/>.</summary>
        public Task Next => Volatile.Read(ref _next).Task;

        /// <summary>Wakes everyone waiting on <see cref="Next"/>.</summary>
        public void Fire()
        {
            Interlocked.Exchange(ref _next, new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously)).TrySetResult();
        }
    }
}
