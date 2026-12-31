using System.IO.Abstractions;
using System.Text;
using AwesomeAssertions;
using Common;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ResultCalc;
using ResultCalc.Contract;
using Usp;

namespace UspTests;

[TestClass]
public class CompetitionSessionTests
{
    private const string MeosPost =
        """
        <MOPComplete xmlns="http://www.melin.nu/mop">
          <cls id="1">H12</cls>
          <org id="2">OK Test</org>
          <cmp id="3"><base org="2" cls="1" stat="0" st="360000" rt="0">Test Testsson</base></cmp>
        </MOPComplete>
        """;

    private static readonly DateTime PostTime = new(2026, 10, 4, 10, 30, 0);

    private readonly Mock<IFileSystem> fileSystemMock = new();
    private ServiceProvider provider = null!;
    private CompetitionSession session = null!;

    [TestInitialize]
    public void Initialize()
    {
        fileSystemMock.Setup(fs => fs.File.WriteAllTextAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IConfiguration>(new ConfigurationBuilder().Build());
        services.AddResultsServices();
        services.AddUspServices(Options.Parse([])!);
        services.AddSingleton(fileSystemMock.Object);
        provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
        session = provider.GetRequiredService<CompetitionSession>();
    }

    [TestCleanup]
    public async Task Cleanup() => await provider.DisposeAsync();

    private static Options Settings(params string[] args) => Options.Parse(["--teams", "", .. args])!;

    private Task<string> PostAsync() => session.NewResultPostAsync(new MemoryStream(Encoding.UTF8.GetBytes(MeosPost)), PostTime);

    private async Task<ParticipantPoints[]> GetParticipantsAsync() =>
        [.. await session.ResultService!.GetParticipantPointsListAsync()];

    [TestMethod]
    public async Task StartSavesSettingsAndRaisesEvent()
    {
        var numStarted = 0;
        session.OnStarted += (_, _) => numStarted++;
        session.IsStarted.Should().BeFalse();

        (await session.StartAsync(Settings("--numteams", "5"))).Should().BeTrue();

        session.IsStarted.Should().BeTrue();
        numStarted.Should().Be(1);
        session.GetSettings().NumTeams.Should().Be(5);
        (await session.ResultService!.GetScoreBoardAsync()).TeamResults.Should().HaveCount(5);
        fileSystemMock.Verify(fs => fs.File.WriteAllTextAsync(SettingsFile.FilePath, It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [TestMethod]
    public async Task RestartUsesNewSettings()
    {
        await session.StartAsync(Settings("--numteams", "5"));
        await session.StartAsync(Settings("--numteams", "3"));

        (await session.ResultService!.GetScoreBoardAsync()).TeamResults.Should().HaveCount(3);
    }

    [TestMethod]
    public async Task FailedStartKeepsCurrentSession()
    {
        await session.StartAsync(Settings());
        var resultService = session.ResultService;

        var act = () => session.StartAsync(Settings("-s", "IofXml", "-d", Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString())));

        await act.Should().ThrowAsync<InvalidOperationException>();
        session.ResultService.Should().BeSameAs(resultService);
        session.GetSettings().Source.Should().Be(Source.Simulator);
    }

    [TestMethod]
    public async Task MeosDataPostedBeforeStartIsKept()
    {
        await PostAsync();
        await session.StartAsync(Settings("-s", "meos"));

        (await GetParticipantsAsync()).Should().ContainSingle().Which.Club.Should().Be("OK Test");
    }

    [TestMethod]
    public async Task MeosDataIsKeptWithStatusFromNewSettings()
    {
        await session.StartAsync(Settings("-s", "meos", "--maxlatestart", "10"));
        await PostAsync();
        (await GetParticipantsAsync()).Should().ContainSingle().Which.Status.Should().Be(ParticipantStatus.NotStarted);

        await session.StartAsync(Settings("-s", "meos", "--maxlatestart", "100"));
        (await GetParticipantsAsync()).Should().ContainSingle().Which.Status.Should().Be(ParticipantStatus.NotActivated);
    }

    [TestMethod]
    public async Task ReplayedMeosDataIsKeptApartFromRealData()
    {
        await PostAsync();
        await session.StartAsync(Settings("-s", "meos", "--meossim"));

        (await GetParticipantsAsync()).Should().BeEmpty();
    }
}
