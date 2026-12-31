using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using System.Timers;
using Microsoft.Extensions.Logging;
using ResultCalc.Contract;
using ResultCalc.Model;

namespace ResultCalc;

// ReSharper disable CommentTypo
// TODO: Lägg till baspoäng
// TODO: Lägg till export av resultat per klubb och per löpare
// ReSharper restore CommentTypo

internal sealed class ResultService : IResultService, IDisposable
{
    private IList<TeamResult> latestTeamResults = ImmutableList<TeamResult>.Empty;
    private int latestResultsHash;
    private Statistics latestStatistics = new();
    private readonly Configuration configuration;
    private readonly ILogger<ResultService> logger;
    private readonly IPointsCalc pointsCalc;
    private readonly System.Timers.Timer timer;
    private readonly IResultSource resultSource;
    private readonly ITeamService teamService;
    private readonly ClassFilter classFilter;
    private readonly Task initialLoad;
    private volatile bool isDisposed;
    [SuppressMessage("Usage", "CA2213:Disposable fields should be disposed", Justification = "A timer event may still be waiting for it. Holds no unmanaged resources.")]
    private readonly SemaphoreSlim newResultPostSemaphore = new(1, 1);

    public ResultService(Configuration configuration, IResultSource resultSource, ITeamService teamService, ClassFilter classFilter, ILogger<ResultService> logger)
    {
        this.configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
        this.resultSource = resultSource ?? throw new ArgumentNullException(nameof(resultSource));
        this.teamService = teamService ?? throw new ArgumentNullException(nameof(teamService));
        this.classFilter = classFilter ?? throw new ArgumentNullException(nameof(classFilter));
        this.logger = logger ?? throw new ArgumentNullException(nameof(logger));

        pointsCalc = configuration.IsFinal
            ? new PointsCalcFinal(teamService, configuration)
            : new PointsCalcNormal(teamService, configuration);

        timer = new System.Timers.Timer(this.configuration.RefreshInterval);
        timer.Elapsed += OnTimedEvent;
        timer.AutoReset = true;

        // Constructors can't be async. Start the first load here; GetScoreBoardAsync awaits it
        // so the score board is filled from the start, and the timer starts once it is done.
        initialLoad = InitialLoadAsync();
    }

    private async Task InitialLoadAsync()
    {
        await GetResultAsync().ConfigureAwait(false);
        if (!isDisposed) timer.Enabled = true;
    }

    private async void OnTimedEvent(object? sender, ElapsedEventArgs e)
    {
        // Don't read the result source while a POST is updating it
        await newResultPostSemaphore.WaitAsync().ConfigureAwait(false);
        try
        {
            if (isDisposed) return;
            await GetResultAsync().ConfigureAwait(false);
        }
        finally
        {
            newResultPostSemaphore.Release();
        }
    }

    private async Task GetResultAsync()
    {
        try
        {
            var participantResults = FilterTeams(await GetParticipantResultsAsync().ConfigureAwait(false));
            var currentTimeOfDay = await resultSource.GetCurrentTimeOfDayAsync().ConfigureAwait(false);

            UpdateStatuses(participantResults, currentTimeOfDay);

            var teamResults = pointsCalc.CalcScoreBoard(currentTimeOfDay, participantResults);
            var statistics = Statistics.GetStatistics(participantResults, currentTimeOfDay);
            var resultsHash = CalcHashCode(teamResults, statistics);

            if (resultsHash == latestResultsHash) return;

            latestTeamResults = teamResults;
            latestStatistics = statistics;
            latestResultsHash = resultsHash;

            OnNewResults?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, $"{nameof(OnTimedEvent)}");
        }
    }

    /// <summary>Sets the statuses that depend on the current time.</summary>
    [SuppressMessage("ReSharper", "SwitchStatementMissingSomeEnumCasesNoDefault")]
    private void UpdateStatuses(IEnumerable<ParticipantResult> participantResults, TimeSpan currentTimeOfDay)
    {
        var notStartedCutOff = currentTimeOfDay - configuration.TimeUntilNotStated;

        foreach (var pr in participantResults)
        {
            switch (pr.Status)
            {
                case ParticipantStatus.NotActivated:
                    if (pr.StartTime < notStartedCutOff)
                        pr.Status = ParticipantStatus.NotStarted;
                    break;

                case ParticipantStatus.Activated:
                    if (pr.StartTime < currentTimeOfDay)
                        pr.Status = ParticipantStatus.Started;
                    break;
            }
        }
    }

    /// <summary>Gets the participants in the classes that count, see <see cref="ClassFilter"/>.</summary>
    private async Task<IList<ParticipantResult>> GetParticipantResultsAsync()
    {
        var participantResults = await resultSource.GetParticipantResultsAsync().ConfigureAwait(false);
        return [.. participantResults.Where(pr => classFilter.IsIncluded(pr.Class))];
    }

    private IList<ParticipantResult> FilterTeams(IList<ParticipantResult> participantResults)
    {
        return teamService.Teams == null
            ? participantResults
            : [.. participantResults.Where(pr => teamService.Teams.Contains(pr.Club))];
    }

    public bool SupportsPreliminary => resultSource.SupportsPreliminary;

    public async Task<Result> GetScoreBoardAsync()
    {
        await initialLoad.ConfigureAwait(false);
        latestStatistics.LastUpdatedTimeOfDay = await resultSource.GetCurrentTimeOfDayAsync().ConfigureAwait(false);
        return new Result(latestTeamResults, latestStatistics);
    }

    public event EventHandler? OnNewResults;

    public async Task<string> NewResultPostAsync(Stream body, DateTime timestamp)
    {
        await newResultPostSemaphore.WaitAsync().ConfigureAwait(true);
        try
        {
            // Results are picked up by the timer, so the web page is updated at RefreshInterval rate
            return await resultSource.NewResultPostAsync(body, timestamp).ConfigureAwait(true);
        }
        finally
        {
            newResultPostSemaphore.Release();
        }
    }

    public async Task<IEnumerable<ParticipantPoints>> GetParticipantPointsListAsync()
    {
        var participantResults = await GetParticipantResultsAsync().ConfigureAwait(false);
        UpdateStatuses(participantResults, await resultSource.GetCurrentTimeOfDayAsync().ConfigureAwait(false));
        return pointsCalc.GetParticipantPoints(participantResults);
    }

    private static int CalcHashCode(IEnumerable<TeamResult> results, Statistics statistics)
    {
        var hashCode = statistics.GetHashCode();

        foreach (var result in results)
        {
            unchecked
            {
                hashCode += result.GetHashCode();
            }
        }

        return hashCode;
    }

    public void Dispose()
    {
        isDisposed = true;
        timer.Dispose();
        // The result source is disposed by its owner, the service scope
    }
}