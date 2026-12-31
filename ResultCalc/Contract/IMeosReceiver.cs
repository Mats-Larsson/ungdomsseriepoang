namespace ResultCalc.Contract;

/// <summary>Receives posts from MeOS before any competition session is started, so that no data is lost.</summary>
public interface IMeosReceiver
{
    Task<string> NewResultPostAsync(Stream body, DateTime timestamp);
}
