using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using ResultCalc.Contract;
using ResultCalc.Eventor;
using ResultCalc.IofXml;
using ResultCalc.Liveresultat;
using ResultCalc.Meos;
using ResultCalc.Model;
using ResultCalc.Ola;
using ResultCalc.Simulator;

namespace ResultCalc;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Adds the services that fetch results and calculate points. Everything that has state or depends on
    /// <see cref="Configuration"/> is scoped. Create a scope and set <see cref="ConfigurationAccessor.Configuration"/>
    /// to use them, and create a new scope to change the configuration.
    /// </summary>
    public static void AddResultsServices(this IServiceCollection services)
    {
        // Independent of the configuration
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<IIofXmlDeserializer, IofXmlDeserializer>();
        services.AddSingleton<MeosResultSource>();
        services.AddSingleton<IMeosReceiver>(provider => provider.GetRequiredService<MeosResultSource>());

        services.AddScoped<ConfigurationAccessor>();
        services.AddScoped(provider => provider.GetRequiredService<ConfigurationAccessor>().Configuration);

        services.AddScoped<IResultService, ResultService>();
        services.AddScoped<ITeamService>(provider =>
            provider.GetRequiredService<Configuration>().Source == Source.Simulator
                ? ActivatorUtilities.CreateInstance<SimulatorTeamService>(provider)
                : ActivatorUtilities.CreateInstance<TeamService>(provider));

        services.AddScoped<OlaResultSource>();
        services.AddScoped<SimulatorResultSource>();
        services.AddScoped<LiveresultatResultSource>();
        services.AddScoped<IofXmlResultSource>();
        services.AddScoped<EventorResultSource>();

        services.AddScoped<LiveresultatFacade>();
        services.AddScoped<IEventorFacade, EventorFacade>();
        services.AddScoped<ClassFilter>();
        services.AddScoped<FileListener>();

        services.AddScoped<IResultSource>(provider =>
        {
            var configuration = provider.GetRequiredService<Configuration>();
            return configuration.Source switch
            {
                Source.Simulator => provider.GetRequiredService<SimulatorResultSource>(),
                // Replayed data must not be mixed with real data
                Source.Meos when configuration.IsMeosSimulated => ActivatorUtilities.CreateInstance<MeosResultSource>(provider),
                Source.Meos => provider.GetRequiredService<MeosResultSource>(),
                Source.Ola => provider.GetRequiredService<OlaResultSource>(),
                Source.Liveresultat => provider.GetRequiredService<LiveresultatResultSource>(),
                Source.IofXml => provider.GetRequiredService<IofXmlResultSource>(),
                Source.Eventor => provider.GetRequiredService<EventorResultSource>(),
                _ => throw new InvalidOperationException()
            };
        });
    }
}
