using System.Diagnostics.CodeAnalysis;
using AwesomeAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using ResultCalc;
using ResultCalc.Contract;
using ResultCalc.Simulator;

namespace ResultCalcTests;

[TestClass]
[SuppressMessage("ReSharper", "StringLiteralTypo")]
public class ResultsTest
{
    [TestMethod]
    public async Task TestWithSimulatorTeamsAndBasePoints()
    {
        var configuration = new Configuration
        {
            SpeedMultiplier = 10,
            NumTeams = 100,
            TeamsFilePath = "Teams.csv",
            RefreshInterval = TimeSpan.FromSeconds(10)
        };
        File.WriteAllText(configuration.TeamsFilePath, "Lag A,1000\r\nLag B, 600");
        using var simulatorResultSource = new SimulatorResultSource(configuration);
        var teamService = new TeamService(configuration, Mock.Of<ILogger<TeamService>>());
        using var resultService = new ResultService(configuration, simulatorResultSource, teamService, new ClassFilter(configuration), Mock.Of<ILogger<ResultService>>());
        var teamResults = await resultService.GetScoreBoardAsync().ConfigureAwait(true);
        teamResults.TeamResults.Count.Should().Be(2);
        teamResults.TeamResults.Should().Contain(
            new TeamResult(1, "Lag A", 1000, false, 0, 1000, new Statistics())
        );
        teamResults.TeamResults.Should().Contain(
            new TeamResult(2, "Lag B", 600, false, 400, 600, new Statistics())
        );
    }
    
    [TestMethod]
    public async Task TestWithSimulatorTeams()
    {
        var ct = CancellationToken.None;
        var configuration = new Configuration
        {
            SpeedMultiplier = 10,
            NumTeams = 100,
            TeamsFilePath = "Teams.csv",
            RefreshInterval = TimeSpan.FromSeconds(10)
        };
        File.WriteAllText(configuration.TeamsFilePath, "Lag A\r\nLag B\r\nSnättringe SK");
        using var simulatorResultSource = new SimulatorResultSource(configuration);
        var teamService = new TeamService(configuration, Mock.Of<ILogger<TeamService>>());
        using var resultService = new ResultService(configuration, simulatorResultSource, teamService, new ClassFilter(configuration), Mock.Of<ILogger<ResultService>>());
        Task.Delay(TimeSpan.FromMilliseconds(10), ct).Wait(ct); // Let simulator start
        var teamResults = await resultService.GetScoreBoardAsync().ConfigureAwait(true);
        teamResults.TeamResults.Count.Should().Be(3);
        teamResults.TeamResults.Should().Contain(
            new TeamResult(1, "Lag A", 0, false, 0, 0, new Statistics())
        );
        teamResults.TeamResults.Should().Contain(
            new TeamResult(1, "Lag B", 0, false, 0, 0, new Statistics())
        );
        teamResults.TeamResults.Should().Contain(result => result.Team == "Snättringe SK");
    }
}