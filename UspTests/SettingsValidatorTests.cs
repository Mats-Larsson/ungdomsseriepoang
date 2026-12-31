using AwesomeAssertions;
using Common;
using Usp;

namespace UspTests;

[TestClass]
public class SettingsValidatorTests
{
    [TestMethod]
    [DataRow("Simulator", 0)]
    [DataRow("Meos", 0)]
    [DataRow("Ola", 2)] // Database and user
    [DataRow("Liveresultat", 1)]
    [DataRow("IofXml", 0)]
    [DataRow("Eventor", 1)]
    public void OnlySettingsForSelectedSourceAreChecked(string source, int expectedErrors)
    {
        SettingsValidator.Validate(Options.Parse(["-s", source])!).Should().HaveCount(expectedErrors);
    }

    [TestMethod]
    [DataRow("Meos", 1)]
    [DataRow("IofXml", 0)]
    public void DisabledSettingsAreNotChecked(string source, int expectedErrors)
    {
        var settings = Options.Parse(["-s", source])!;
        settings.MinutesUntilNotStated = -1;
        SettingsValidator.Validate(settings).Should().HaveCount(expectedErrors);
    }
}
