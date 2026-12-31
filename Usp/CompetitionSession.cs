using System.Diagnostics.CodeAnalysis;
using Common;
using ResultCalc;
using ResultCalc.Contract;

namespace Usp;

/// <summary>
/// The competition that is currently shown. All browsers and endpoints share it. The result services live in a service
/// scope of their own, which is replaced each time <see cref="StartAsync"/> is called with new settings.
/// </summary>
internal sealed class CompetitionSession(
    IServiceScopeFactory scopeFactory,
    IMeosReceiver meosReceiver,
    SettingsFile settingsFile,
    IConfiguration appConfiguration,
    IHttpClientFactory httpClientFactory,
    TimeProvider timeProvider,
    ILoggerFactory loggerFactory,
    Options startupSettings) : IAsyncDisposable
{
    private sealed record ActiveSession(
        AsyncServiceScope Scope,
        IResultService ResultService,
        TimeProvider TimeProvider,
        MeosSimulator? Simulator);

    private readonly ILogger logger = loggerFactory.CreateLogger<CompetitionSession>();
    private readonly SemaphoreSlim startSemaphore = new(1, 1);
    // The web server keeps using the port from startup, also after the setting is changed
    private readonly int listenerPort = startupSettings.ListenerPort;
    private volatile Options settings = startupSettings;
    private volatile ActiveSession? active;

    /// <summary>Raised when the results have changed.</summary>
    public event EventHandler? OnNewResults;

    /// <summary>Raised when the competition has been started, or restarted with new settings.</summary>
    public event EventHandler? OnStarted;

    public bool IsStarted => active != null;

    /// <summary>The result service of the current session, or null if not started. Do not keep it, it is disposed on restart.</summary>
    public IResultService? ResultService => active?.ResultService;

    /// <summary>The time of the competition. It differs from the real time when MeOS posts are replayed.</summary>
    public TimeProvider TimeProvider => active?.TimeProvider ?? timeProvider;

    /// <summary>Folder to save posted bodies to, or null if posts should not be saved.</summary>
    public string? PostLogFolder => Options.CreateConfiguration(settings).PostLogFolder;

    /// <summary>Gets a copy of the settings in use, or the ones to suggest if not started.</summary>
    public Options GetSettings() => settings.Copy();

    /// <summary>
    /// Starts the competition with new settings and saves them. If it fails, the current session is kept.
    /// </summary>
    /// <returns>False if the competition was started, but the settings could not be saved.</returns>
    public async Task<bool> StartAsync(Options newSettings)
    {
        ArgumentNullException.ThrowIfNull(newSettings);

        bool isSaved;
        await startSemaphore.WaitAsync().ConfigureAwait(false);
        try
        {
            var copy = newSettings.Copy();
            var configuration = CreateConfiguration(copy);
            var next = await CreateSessionAsync(configuration, copy.MeosSimSpeed).ConfigureAwait(false);

            var previous = active;
            // Stopped before the switch, so that no replayed post ends up in the new session
            if (previous?.Simulator != null) await previous.Simulator.StopAsync(CancellationToken.None).ConfigureAwait(false);
            next.ResultService.OnNewResults += ResultService_OnNewResults;
            settings = copy;
            active = next;
            logger.LogInformation("Started with {Configuration}", configuration.ToLogString());

            if (previous != null) await StopAsync(previous).ConfigureAwait(false);
            if (next.Simulator != null) await next.Simulator.StartAsync(CancellationToken.None).ConfigureAwait(false);

            isSaved = await settingsFile.SaveAsync(copy).ConfigureAwait(false);
        }
        finally
        {
            startSemaphore.Release();
        }

        OnStarted?.Invoke(this, EventArgs.Empty);
        return isSaved;
    }

    /// <summary>
    /// Handles a post from MeOS. Posts are also accepted before the competition is started, since MeOS only sends
    /// everything once.
    /// </summary>
    public Task<string> NewResultPostAsync(Stream body, DateTime timestamp)
    {
        return ResultService is { } resultService
            ? resultService.NewResultPostAsync(body, timestamp)
            : meosReceiver.NewResultPostAsync(body, timestamp);
    }

    private Configuration CreateConfiguration(Options options)
    {
        var configuration = Options.CreateConfiguration(options);

        // Eventor api key: from the settings, otherwise from configuration "Eventor:ApiKey"
        // (user secrets when running locally in Development, or environment variable Eventor__ApiKey). Never checked in,
        // and not copied to the settings file.
        return string.IsNullOrEmpty(configuration.ApiKey)
            ? configuration with { ApiKey = appConfiguration["Eventor:ApiKey"] }
            : configuration;
    }

    [SuppressMessage("Reliability", "CA2000:Dispose objects before losing scope", Justification = "Disposed in StopAsync")]
    private async Task<ActiveSession> CreateSessionAsync(Configuration configuration, int meosSimSpeed)
    {
        var scope = scopeFactory.CreateAsyncScope();
        try
        {
            scope.ServiceProvider.GetRequiredService<ConfigurationAccessor>().Configuration = configuration;
            var resultService = scope.ServiceProvider.GetRequiredService<IResultService>();
            if (!configuration.IsMeosSimulated) return new ActiveSession(scope, resultService, timeProvider, null);

            var simTimeProvider = new MeosSimTimeProvider(meosSimSpeed);
            var simulator = new MeosSimulator(httpClientFactory, simTimeProvider,
                loggerFactory.CreateLogger<MeosSimulator>(), listenerPort, meosSimSpeed);
            return new ActiveSession(scope, resultService, simTimeProvider, simulator);
        }
        catch
        {
            await scope.DisposeAsync().ConfigureAwait(false);
            throw;
        }
    }

    private async Task StopAsync(ActiveSession session)
    {
        session.ResultService.OnNewResults -= ResultService_OnNewResults;
        if (session.Simulator != null)
        {
            await session.Simulator.StopAsync(CancellationToken.None).ConfigureAwait(false);
            session.Simulator.Dispose();
        }
        await session.Scope.DisposeAsync().ConfigureAwait(false);
    }

    private void ResultService_OnNewResults(object? sender, EventArgs e) => OnNewResults?.Invoke(this, e);

    public async ValueTask DisposeAsync()
    {
        var previous = active;
        active = null;
        if (previous != null) await StopAsync(previous).ConfigureAwait(false);
        startSemaphore.Dispose();
    }
}
