using AwesomeAssertions;
using Microsoft.Extensions.DependencyInjection;
using ResultCalc;
using ResultCalc.Eventor;
using ResultCalc.IofXml;
using ResultCalc.Liveresultat;
using ResultCalc.Meos;
using ResultCalc.Model;
using ResultCalc.Ola;
using ResultCalc.Simulator;

namespace ResultCalcTests;

[TestClass]
public class ServiceCollectionExtensionsTests
{
    private static ServiceProvider CreateProvider()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddResultsServices();
        return services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
    }

    private static IServiceScope CreateScope(IServiceProvider provider, Source source, bool isMeosSimulated = false)
    {
        var scope = provider.CreateScope();
        scope.ServiceProvider.GetRequiredService<ConfigurationAccessor>().Configuration = new Configuration
        {
            Source = source, IsMeosSimulated = isMeosSimulated, NumTeams = 2, SpeedMultiplier = 1,
            LiveresultatId = 1, IofXmlInputFolder = "."
        };
        return scope;
    }

    [TestMethod]
    [DataRow(Source.Simulator, typeof(SimulatorResultSource))]
    [DataRow(Source.Meos, typeof(MeosResultSource))]
    [DataRow(Source.Ola, typeof(OlaResultSource))]
    [DataRow(Source.Liveresultat, typeof(LiveresultatResultSource))]
    [DataRow(Source.IofXml, typeof(IofXmlResultSource))]
    [DataRow(Source.Eventor, typeof(EventorResultSource))]
    public void SourceIsSelectedByConfiguration(Source source, Type expected)
    {
        using var provider = CreateProvider();
        using var scope = CreateScope(provider, source);
        scope.ServiceProvider.GetRequiredService<IResultSource>().Should().BeOfType(expected);
    }

    [TestMethod]
    [DataRow(Source.Simulator, false, false)]
    [DataRow(Source.Meos, false, true)]
    [DataRow(Source.Meos, true, false)]
    public void OnlyRealMeosSourceIsSharedBetweenScopes(Source source, bool isMeosSimulated, bool isShared)
    {
        using var provider = CreateProvider();
        using var scope1 = CreateScope(provider, source, isMeosSimulated);
        using var scope2 = CreateScope(provider, source, isMeosSimulated);
        var source1 = scope1.ServiceProvider.GetRequiredService<IResultSource>();
        var source2 = scope2.ServiceProvider.GetRequiredService<IResultSource>();
        ReferenceEquals(source1, source2).Should().Be(isShared);
    }

    [TestMethod]
    public void ScopeWithoutConfigurationThrows()
    {
        using var provider = CreateProvider();
        using var scope = provider.CreateScope();
        var act = () => scope.ServiceProvider.GetRequiredService<IResultSource>();
        act.Should().Throw<InvalidOperationException>();
    }
}
