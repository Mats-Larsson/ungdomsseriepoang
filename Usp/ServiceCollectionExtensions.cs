using System.Diagnostics.CodeAnalysis;
using System.IO.Abstractions;
using Common;

namespace Usp;

[SuppressMessage("ReSharper", "ConvertToExtensionBlock")]
public static class ServiceCollectionExtensions
{
    /// <param name="services">The service collection to add to.</param>
    /// <param name="startupSettings">Settings shown the first time the setup page is opened.</param>
    public static void AddUspServices(this IServiceCollection services, Options startupSettings)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(startupSettings);

        services.AddHttpClient();
        services.AddSingleton<IFileSystem, FileSystem>();
        services.AddSingleton<SettingsFile>();
        services.AddSingleton(provider => ActivatorUtilities.CreateInstance<CompetitionSession>(provider, startupSettings));
        services.AddSingleton<Endpoints>();
    }
}
