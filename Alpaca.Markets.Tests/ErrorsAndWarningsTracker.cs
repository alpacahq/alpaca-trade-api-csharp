namespace Alpaca.Markets.Tests;

internal sealed class ErrorsAndWarningsTracker : IDisposable
{
    // Upper bound only: the wait ends as soon as all events arrive, so keep it large enough for slow CI agents.
    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(5);

    private readonly IStreamingClient _client;

    private readonly (Int32, Int32) _expectedWarnings;

    private readonly (Int32, Int32) _expectedErrors;

    private readonly Barrier _barrier;

    private Int32 _warnings;

    private Int32 _errors;

    public ErrorsAndWarningsTracker(
        IStreamingClient client,
        Int32 expectedWarnings,
        Int32 expectedErrors)
        : this(client, 
            (expectedWarnings, expectedWarnings),
            (expectedErrors, expectedErrors))
    {
    }

    public ErrorsAndWarningsTracker(
        IStreamingClient client,
        (Int32, Int32) expectedWarnings,
        (Int32, Int32) expectedErrors)
    {
        _expectedWarnings = expectedWarnings;
        _expectedErrors = expectedErrors;
        _client = client;

        _barrier = new Barrier(
            expectedErrors.Item2 + expectedWarnings.Item2 + 1);

        _client.OnWarning += handleWarning;
        _client.OnError += handleError;
    }

    public void WaitAllEvents() =>
        Assert.True(_barrier.SignalAndWait(_timeout));

    public void Dispose()
    {
        _barrier.Dispose();

        _client.OnError -= handleError;
        _client.OnWarning -= handleWarning;

        Assert.InRange(_warnings, _expectedWarnings.Item1, _expectedWarnings.Item2);
        Assert.InRange(_errors, _expectedErrors.Item1, _expectedErrors.Item2);
    }

    private void handleError(Exception _)
    {
        // Count first: removing the last participant releases the thread that asserts on counters.
        Interlocked.Increment(ref _errors);
        _barrier.RemoveParticipant();
    }

    private void handleWarning(String _)
    {
        Interlocked.Increment(ref _warnings);
        _barrier.RemoveParticipant();
    }
}
