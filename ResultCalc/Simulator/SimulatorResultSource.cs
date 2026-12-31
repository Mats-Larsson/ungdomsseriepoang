using ResultCalc.Contract;
using ResultCalc.Model;

namespace ResultCalc.Simulator;

internal sealed class SimulatorResultSource : IResultSource
{
    private readonly SimulatedParticipant[] simulatedParticipants;
    internal CancellationTokenSource TokenSource { get; } = new();
    private bool isDisposed;
    private TimeSpan currentTimeOfDay = TimeSpan.Zero;
    public int SpeedMultiplier { get; }
    private TimeSpan MinTime { get; }
    private TimeSpan MaxTime { get; }
    public TimeSpan ZeroTime { get; }
    public Task<TimeSpan> GetCurrentTimeOfDayAsync() => Task.FromResult(currentTimeOfDay);

    public Task<string> NewResultPostAsync(Stream body, DateTime timestamp)
    {
        throw new NotImplementedException();
    }

    public SimulatorResultSource(Configuration configuration)
    {
        if (configuration == null) throw new ArgumentNullException(nameof(configuration));

        TestData testData = new(configuration.NumTeams);

        SpeedMultiplier = configuration.SpeedMultiplier;

        MinTime = testData.TemplateParticipantResults
            .Where(p => p.StartTime.HasValue && p.StartTime.Value != TimeSpan.Zero && p.Status != ParticipantStatus.Ignored)
            .Min(p => p.StartTime!.Value);
        MaxTime = testData.TemplateParticipantResults
            .Where(p => p is { StartTime: not null, Time: not null, Status: not ParticipantStatus.Ignored })
            .Max(p => p.StartTime!.Value.Add(p.Time!.Value));
        ZeroTime = MinTime.Subtract(TimeSpan.FromMinutes(15));

        simulatedParticipants =
            [.. testData.TemplateParticipantResults.Select(r => new SimulatedParticipant(this, r))];

        _ = RunClockAsync();
        foreach (var pr in simulatedParticipants)
        {
            pr.Task = pr.RunAsync();
        }
    }

    private async Task RunClockAsync()
    {
        currentTimeOfDay = ZeroTime;
        while (currentTimeOfDay <= MaxTime)
        {
            currentTimeOfDay = currentTimeOfDay.Add(TimeSpan.FromSeconds(1));
            await Task.Delay(TimeSpan.FromSeconds(1).Divide(SpeedMultiplier), TokenSource.Token).ConfigureAwait(false);
        }
    }

    public bool SupportsPreliminary => true;

    public Task<IList<ParticipantResult>> GetParticipantResultsAsync()
    {
        return Task.FromResult<IList<ParticipantResult>>([.. simulatedParticipants]);
    }

    public void Dispose()
    {
        // The service scope tracks this both as itself and as IResultSource, so it is disposed twice
        if (isDisposed) return;
        isDisposed = true;

        // Stop the clock and the participants, a new simulation may be started in the same process
        TokenSource.Cancel();
        TokenSource.Dispose();
    }
}