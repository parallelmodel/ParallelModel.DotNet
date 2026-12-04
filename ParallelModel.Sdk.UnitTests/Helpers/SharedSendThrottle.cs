using System.Diagnostics;

namespace ParallelModel.Sdk.UnitTests.Helpers
{
    public sealed class SharedSendThrottle
    {
        private readonly TimeSpan minimumInterval;
        private readonly SemaphoreSlim sendSemaphore = new(1, 1);
        private readonly Stopwatch elapsedSinceLastSend = new();

        public SharedSendThrottle(TimeSpan minimumInterval)
        {
            if (minimumInterval < TimeSpan.Zero)
                throw new ArgumentOutOfRangeException(nameof(minimumInterval));

            this.minimumInterval = minimumInterval;
        }

        // The first slot is immediate. Subsequent slots are separated by the
        // configured interval, even when several callers are waiting concurrently.
        public async Task WaitForSendSlotAsync(CancellationToken cancellationToken = default)
        {
            await sendSemaphore.WaitAsync(cancellationToken);
            try
            {
                if (elapsedSinceLastSend.IsRunning)
                {
                    TimeSpan remaining = minimumInterval - elapsedSinceLastSend.Elapsed;
                    while (remaining > TimeSpan.Zero)
                    {
                        await Task.Delay(remaining, cancellationToken);
                        remaining = minimumInterval - elapsedSinceLastSend.Elapsed;
                    }
                }

                cancellationToken.ThrowIfCancellationRequested();
                elapsedSinceLastSend.Restart();
            }
            finally
            {
                sendSemaphore.Release();
            }
        }
    }
}