using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using CommandLine;
using CommandLine.Text;
using JetBrains.Annotations;
using ResultCalc;

namespace Common;

[SuppressMessage("ReSharper", "MemberCanBePrivate.Global")]
public class Options
{
    // General options
    [Option('l',"listenerport", Default = 8880, HelpText = "Port that the application listens to. Remember to open the firewall for this port if you ar using a browser on another")]
    public int ListenerPort { get; [UsedImplicitly] set; }

    [Option('s', "source", Default = Source.Simulator, HelpText = "Select datasource for results to process.")]
    public Source Source { get; [UsedImplicitly] set; }

    [Option("refreshseconds", Default = 10, HelpText = "Number of seconds between data and web page refresh. With --source meos the web page is updated at this rate regardless of how often MeOS posts.")]
    public int RefreshSeconds { get; [UsedImplicitly] set; }
    public TimeSpan RefreshInterval => TimeSpan.FromSeconds(RefreshSeconds);

    [Option("logdir", HelpText = "Directory to write the log file usp-yyyyMMdd.log (one per day) to. Default is the directory of usp.exe.")]
    public string? LogDir { get; [UsedImplicitly] set; }


    // Points calculation
    [Option("pointscalc", Group = "Points", Default = PointsCalcType.Final, HelpText = "How to calculate points.")]
    public PointsCalcType PointsCalc { get; [UsedImplicitly] set; }

    [Option("teams", Group = "Points", Default = "Teams.csv", HelpText = "Defines the teams for which points are calculated. If omitted all teams are included. Optionally base points can be entered. Base points is the number of points that the team starts with. Format is comma separated file in UTF-8 format with first team name then points.")]
    public string? TeamsPath { get; [UsedImplicitly] set; }

    [Option("maxlatestart", Group = "Points", Default = 1000, HelpText = "Number of minutes to wait after scheduled start time for participant to get activated, until register as not started.")]
    public int MinutesUntilNotStated { get; [UsedImplicitly] set; }
    private TimeSpan TimeUntilNotStated => TimeSpan.FromMinutes(MinutesUntilNotStated);

    [Option("maxpatrolinterval", Group = "Points", Default = 10, HelpText = "Number of seconds between start times to be detected as a patrol.")]
    public int MaxPatrolStartIntervalSeconds { get; [UsedImplicitly] set; }
    public TimeSpan MaxPatrolStartInterval => TimeSpan.FromSeconds(MaxPatrolStartIntervalSeconds);

    [Option("include", Group ="Points", Default = new string[0], HelpText =  "Include classes not include by the default rule")]
    public IEnumerable<string>? IncludeClasses { get; [UsedImplicitly] set; }

    [Option("exclude", Group = "Points", Default = new string[0], HelpText = "Exclude classes include by the default rule")]
    public IEnumerable<string>? ExcludeClasses { get; [UsedImplicitly] set; }

    // Simulator options
    [Option("speed", Group = "Simulator", Default = 10, HelpText = "Simulation speed. Times faster than normal time.")]
    public int Speed { get; [UsedImplicitly] set; }

    [Option("numteams", Group = "Simulator", Default = 27, HelpText = "Number of teams to show in simulation.")]
    public int NumTeams { get; [UsedImplicitly] set; }

    // MeOS options
    [Option("logposts", Group = "Meos", Default = false, HelpText = "Save the body of every POST (e.g. from MeOS) to a file in the folder 'posts' next to usp.exe. File name is date and time of arrival.")]
    public bool LogPosts { get; [UsedImplicitly] set; }

    [Option("meossim", Group = "Meos", Default = false, HelpText = "Together with --source meos: replay the MeOS posts recorded at the final 2026-10-04 by posting them to /meos.")]
    public bool MeosSim { get; [UsedImplicitly] set; }

    [Option("meossimspeed", Group = "Meos", Default = 10, HelpText = "Replay speed for --meossim. Times faster than the original posts.")]
    public int MeosSimSpeed { get; [UsedImplicitly] set; }

    // Ola options
    [Option('h', "host", Group = "Ola", Default = "localhost", HelpText = "MySQL database server host")]
    public string? Host { get; [UsedImplicitly] set; }

    [Option('P', "port", Group = "Ola", Default = 3306, HelpText = "MySQL database server port")]
    public int Port { get; [UsedImplicitly] set; }

    [Option('D', "database", Group = "Ola", Required = true, HelpText = "MySQL database name")]
    public string? Database { get; [UsedImplicitly] set; }

    [Option('u', "user", Group = "Ola", Required = true, HelpText = "MySQL database server user to run select on database to get results")]
    public string? User { get; [UsedImplicitly] set; }

    [Option('p', "password", Group = "Ola", Required = true, HelpText = "MySQL database server password associated with user")]
    public string? Password { get; [UsedImplicitly] set; }

    [Option('e', "eventid", Group = "Ola", Default = 1, HelpText = "Event Id för tävlingen i OLA. Starta OLA, öppna tävlingen. Navigera till: Tävling -> Tävlingsuppgifter -> Etapper -> Välj Etapp till vänster och läs av Etapp-id till höger.")]
    public int EventId { get; [UsedImplicitly] set; }

    // Liveresultat
    [Option('L', "liveresultatid", Group = "Liveresultat", Default = 0, HelpText = "CompetitionId för tävlingen i Liveresultat. Se t.ex. https://liveresultat.orientering.se/adm/editComp.php?compid=27215")]
    public int? LiveresultatId { get; [UsedImplicitly] set; }

    // IofXml options

    [Option('d', "dir", Group = "IofXml", Default = ".", HelpText = "Directory to read IOF XML-files from")]
    public string? InputFolder { get; [UsedImplicitly] set; }

    // Eventor options
    [Option('a', "apikey", Group = "Eventor", HelpText = "ApiKey for organisation")]
    public string? ApiKey { get; [UsedImplicitly] set; }

    [Option('E', "eventoreventId", Group = "Eventor", Default = 0, HelpText = "EventId in eventor")]
    public int EventorEventId { get; [UsedImplicitly] set; }


    public static HelpText? HelpText { get; private set; }
    public static IEnumerable<Error>? Errors { get; private set; }

    internal static Options? Parse(IEnumerable<string> args)
    {
        using var parser = new Parser(with =>
        {
            with.CaseInsensitiveEnumValues = true;
            with.CaseSensitive = true;
            with.AutoHelp = true;
        });
        ParserResult<Options>? parserResult = parser.ParseArguments<Options>(args);
        Errors  = parserResult.Errors;
        if (Errors.Any())
        {

           HelpText = HelpText.AutoBuild(parserResult, h =>
            {
                h.AddEnumValuesToHelpText = true;
                h.AutoHelp = true;
                return h;
            });
        }

        return parserResult.Value;
    }

    /// <summary>
    /// Replaces the values of the options that are explicitly given in <paramref name="args"/> with the values in
    /// <paramref name="commandLine"/>, which is the result of parsing the same arguments.
    /// </summary>
    internal void OverrideWith(Options commandLine, IEnumerable<string> args)
    {
        var names = args.Select(GetOptionName).OfType<string>().ToHashSet(StringComparer.Ordinal);
        foreach (var property in typeof(Options).GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            var option = property.GetCustomAttribute<OptionAttribute>();
            if (option == null || !(names.Contains(option.LongName) || names.Contains(option.ShortName))) continue;
            property.SetValue(this, property.GetValue(commandLine));
        }
    }

    /// <summary>Gets e.g. "source" from "--source" and "--source=Meos", and "s" from "-s" and "-sMeos". Null for values.</summary>
    private static string? GetOptionName(string arg)
    {
        if (arg.StartsWith("--", StringComparison.Ordinal)) return arg[2..].Split('=')[0];
        return arg.Length > 1 && arg[0] == '-' && char.IsLetter(arg[1]) ? arg[1..2] : null;
    }

    public Options Copy() => (Options)MemberwiseClone();

    public static Configuration CreateConfiguration(Options value)
    {
        if (value == null) throw new ArgumentNullException(nameof(value));

        var conf = new Configuration
        {
            // General
            Source = value.Source,
            RefreshInterval = value.RefreshInterval,
            PostLogFolder = value.LogPosts ? Path.Combine(AppContext.BaseDirectory, "posts") : null,

            // Points
            TimeUntilNotStated = value.TimeUntilNotStated,
            TeamsFilePath = value.TeamsPath,
            IsFinal = value.PointsCalc == PointsCalcType.Final,
            MaxPatrolStartInterval = value.MaxPatrolStartInterval,
            IncludeClasses = new HashSet<string>(value.IncludeClasses ?? []),
            ExcludeClasses = new HashSet<string>(value.ExcludeClasses ?? []),

            // Meos
            IsMeosSimulated = value.MeosSim && value.Source == Source.Meos,

            // Simulator
            SpeedMultiplier = value.Speed,
            NumTeams = value.NumTeams,

            // Ola
            OlaMySqlHost = value.Host,
            OlaMySqlPort = value.Port,
            OlaMySqlDatabase = value.Database,
            OlaMySqlUser = value.User,
            OlaMySqlPassword = value.Password,
            OlaEventId = value.EventId,

            // Liveresultat
            LiveresultatId = value.LiveresultatId,

            // IofXml
            IofXmlInputFolder = value.InputFolder,

            // Eventor
            ApiKey = value.ApiKey,
            EventorEventId = value.EventorEventId
        };

        return conf;
    }
}

[SuppressMessage("ReSharper", "UnusedMember.Global")]
public enum PointsCalcType
{
    Normal,
    Final
}

#pragma warning disable CA1812 // Avoid uninstantiated internal classes

