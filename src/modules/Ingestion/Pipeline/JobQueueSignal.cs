using System.Threading.Channels;

namespace RecipeExtractor.Modules.Ingestion.Pipeline;

/// <summary>
/// Wakes the worker when a job is submitted, so it doesn't wait for the next poll.
/// The database is the real queue; this is only a doorbell, so losing a ring is harmless.
/// </summary>
internal sealed class JobQueueSignal
{
    private readonly Channel<bool> channel = Channel.CreateBounded<bool>(
        new BoundedChannelOptions(1) { FullMode = BoundedChannelFullMode.DropWrite });

    public void Notify() => channel.Writer.TryWrite(true);

    public async Task WaitAsync(TimeSpan timeout, CancellationToken cancellationToken)
    {
        using var timeoutSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutSource.CancelAfter(timeout);
        try
        {
            await channel.Reader.ReadAsync(timeoutSource.Token);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            // Poll interval elapsed.
        }
    }
}
