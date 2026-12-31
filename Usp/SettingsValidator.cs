using Common;
using ResultCalc;

namespace Usp;

/// <summary>Checks the settings entered on the setup page. The messages are shown to the user, in Swedish.</summary>
internal static class SettingsValidator
{
    private const int MaxSeconds = 24 * 60 * 60;

    public static IReadOnlyList<string> Validate(Options settings)
    {
        var errors = new List<string>();

        Check(settings.ListenerPort is >= 1 and <= 65535, "Webbserverns port måste vara mellan 1 och 65535.");
        Check(settings.RefreshSeconds is >= 1 and <= MaxSeconds, $"Uppdateringsintervallet måste vara mellan 1 och {MaxSeconds} sekunder.");
        Check(!SettingsRelevance.UsesNotStartedLimit(settings.Source) || settings.MinutesUntilNotStated >= 0, "Antal minuter till ej start får inte vara negativt.");
        Check(settings.MaxPatrolStartIntervalSeconds >= 0, "Patrullintervallet får inte vara negativt.");

        switch (settings.Source)
        {
            case Source.Simulator:
                Check(settings.Speed >= 1, "Simuleringens hastighet måste vara minst 1.");
                Check(settings.NumTeams >= 1, "Antal klubbar måste vara minst 1.");
                break;
            case Source.Meos:
                Check(!settings.MeosSim || settings.MeosSimSpeed >= 1, "Uppspelningens hastighet måste vara minst 1.");
                break;
            case Source.Ola:
                Check(!string.IsNullOrWhiteSpace(settings.Host), "Ange databasserver för OLA.");
                Check(settings.Port is >= 1 and <= 65535, "Databasens port måste vara mellan 1 och 65535.");
                Check(!string.IsNullOrWhiteSpace(settings.Database), "Ange databasens namn för OLA.");
                Check(!string.IsNullOrWhiteSpace(settings.User), "Ange databasens användare för OLA.");
                break;
            case Source.Liveresultat:
                Check(settings.LiveresultatId > 0, "Ange tävlingens id i Liveresultat.");
                break;
            case Source.IofXml:
                Check(Directory.Exists(settings.InputFolder), $"Katalogen för XML-filer finns inte: {settings.InputFolder}");
                break;
            case Source.Eventor:
                Check(settings.EventorEventId > 0, "Ange tävlingens EventId i Eventor.");
                break;
        }

        return errors;

        void Check(bool isValid, string message)
        {
            if (!isValid) errors.Add(message);
        }
    }
}
