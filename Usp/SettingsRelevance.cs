using ResultCalc;

namespace Usp;

/// <summary>
/// Tells which of the points settings have any effect for a source. The others are disabled on the setup page.
/// </summary>
internal static class SettingsRelevance
{
    /// <summary>The simulator makes up its own teams and base points.</summary>
    public static bool UsesTeamsFile(Source source) => source != Source.Simulator;

    /// <summary>Only Liveresultat filters on class.</summary>
    public static bool UsesClassFilter(Source source) => source == Source.Liveresultat;

    /// <summary>IOF XML results, also used by Eventor, have no participants that are not activated.</summary>
    public static bool UsesNotStartedLimit(Source source) => source is not (Source.IofXml or Source.Eventor);
}
