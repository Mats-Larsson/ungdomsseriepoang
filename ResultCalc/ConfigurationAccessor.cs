namespace ResultCalc;

/// <summary>
/// Holds the <see cref="ResultCalc.Configuration"/> of a service scope. It must be set directly after the scope is
/// created, before any other service is resolved from the scope.
/// </summary>
public class ConfigurationAccessor
{
    public Configuration Configuration
    {
        get => field ?? throw new InvalidOperationException(
            "There is no configuration in this service scope. Result services can only be used in the scope of a session.");
        set;
    }
}
