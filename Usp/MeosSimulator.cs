using System.Text;

namespace Usp;

/// <summary>
/// Replays the MeOS posts recorded at the final 2026-10-04 (see <see cref="TestData.Access"/>) by posting
/// them to /meos, waiting the original time between posts divided by <paramref name="speed"/>.
/// The time of the session (<see cref="CompetitionSession.TimeProvider"/>) is set from the file name of each post.
/// </summary>
internal sealed class MeosSimulator(
    IHttpClientFactory httpClientFactory,
    MeosSimTimeProvider timeProvider,
    ILogger<MeosSimulator> logger,
    int listenerPort,
    int speed) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await ReplayAsync(stoppingToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "MeOS simulator failed");
        }
    }

    private async Task ReplayAsync(CancellationToken stoppingToken)
    {
        var url = new Uri($"http://localhost:{listenerPort}/meos");
        logger.LogInformation("MeOS simulator posting to {Url} at speed {Speed}", url, speed);

        using var httpClient = httpClientFactory.CreateClient();
        int count = 0;
        foreach ((DateTime timestamp, string content, TimeSpan? timeToNext) in TestData.Access.ReadFiles(TestData.Access.Final2026ZipPath))
        {
            timeProvider.SetLocalTime(timestamp);
            try
            {
                using var body = new StringContent(content, Encoding.UTF8, "application/xml");
                using var response = await httpClient.PostAsync(url, body, stoppingToken).ConfigureAwait(false);
                if (!response.IsSuccessStatusCode)
                    logger.LogWarning("MeOS simulator post {Count} responded {StatusCode}", count, response.StatusCode);
            }
            catch (HttpRequestException ex)
            {
                logger.LogWarning(ex, "MeOS simulator post {Count} failed", count);
            }
            count++;

            if (timeToNext is { } delay)
                await Task.Delay(delay / speed, stoppingToken).ConfigureAwait(false);
        }

        logger.LogInformation("MeOS simulator done, {Count} posts sent", count);
    }
}
