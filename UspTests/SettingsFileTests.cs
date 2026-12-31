using System.IO.Abstractions;
using AwesomeAssertions;
using Common;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using ResultCalc;
using Usp;

namespace UspTests;

[TestClass]
public class SettingsFileTests
{
    private readonly Mock<IFileSystem> fileSystemMock = new();
    private string? content;

    private SettingsFile CreateSettingsFile()
    {
        fileSystemMock.Setup(fs => fs.File.Exists(SettingsFile.FilePath)).Returns(() => content != null);
        fileSystemMock.Setup(fs => fs.File.ReadAllText(SettingsFile.FilePath)).Returns(() => content!);
        fileSystemMock.Setup(fs => fs.File.WriteAllTextAsync(SettingsFile.FilePath, It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Callback((string _, string text, CancellationToken _) => content = text)
            .Returns(Task.CompletedTask);
        return new SettingsFile(fileSystemMock.Object, NullLogger<SettingsFile>.Instance);
    }

    [TestMethod]
    public async Task SavedSettingsAreLoaded()
    {
        var settingsFile = CreateSettingsFile();
        // Every setting differs from its default value, so a setting that isn't saved is detected
        var settings = new Options
        {
            ListenerPort = 1234, Source = Source.Ola, RefreshSeconds = 3, LogDir = "logs",
            PointsCalc = PointsCalcType.Normal, TeamsPath = "Höjden.csv", MinutesUntilNotStated = 4,
            MaxPatrolStartIntervalSeconds = 5, IncludeClasses = ["H12 Kort", "Öppen 1"], ExcludeClasses = ["D10"],
            Speed = 6, NumTeams = 7, LogPosts = true, MeosSim = true, MeosSimSpeed = 8,
            Host = "db", Port = 9, Database = "ola", User = "user", Password = "secret", EventId = 11,
            LiveresultatId = 12, InputFolder = "xml", ApiKey = "key", EventorEventId = 13
        };

        (await settingsFile.SaveAsync(settings)).Should().BeTrue();

        settingsFile.Load(new Options()).Should().BeEquivalentTo(settings);
    }

    [TestMethod]
    public void DefaultsAreUsedWithoutFile()
    {
        var defaults = Options.Parse([])!;
        CreateSettingsFile().Load(defaults).Should().BeSameAs(defaults);
    }

    [TestMethod]
    [DataRow("not json")]
    [DataRow("[]")]
    [DataRow("""{ "Source": "Unknown" }""")]
    [DataRow("""{ "RefreshSeconds": null }""")]
    public void DefaultsAreUsedWhenFileIsInvalid(string text)
    {
        content = text;
        var defaults = Options.Parse([])!;
        CreateSettingsFile().Load(defaults).Should().BeSameAs(defaults);
    }

    [TestMethod]
    public void DefaultsAreUsedForMissingSettings()
    {
        content = """{ "Source": "Meos", "Removed": 1 }""";
        var actual = CreateSettingsFile().Load(Options.Parse([])!);
        actual.Source.Should().Be(Source.Meos);
        actual.RefreshSeconds.Should().Be(10);
    }

    [TestMethod]
    public async Task SaveReturnsFalseWhenFileCannotBeWritten()
    {
        var settingsFile = CreateSettingsFile();
        fileSystemMock.Setup(fs => fs.File.WriteAllTextAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new UnauthorizedAccessException());

        (await settingsFile.SaveAsync(new Options())).Should().BeFalse();
    }
}
