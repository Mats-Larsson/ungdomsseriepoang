using System.IO.Abstractions;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Common;

namespace Usp;

/// <summary>
/// Saves the settings to <c>usp-settings.json</c> next to usp.exe. Secrets are saved in plain text.
/// </summary>
internal sealed class SettingsFile(IFileSystem fileSystem, ILogger<SettingsFile> logger)
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        IgnoreReadOnlyProperties = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter() }
    };

    public static string FilePath { get; } = Path.Combine(AppContext.BaseDirectory, "usp-settings.json");

    /// <summary>
    /// Loads the settings. Settings missing in the file get the value from <paramref name="defaults"/>, which is
    /// also returned if there is no file or if it can't be read.
    /// </summary>
    public Options Load(Options defaults)
    {
        try
        {
            if (!fileSystem.File.Exists(FilePath)) return defaults;

            var saved = JsonNode.Parse(fileSystem.File.ReadAllText(FilePath)) as JsonObject
                        ?? throw new JsonException("The file does not contain a JSON object");
            var merged = JsonSerializer.SerializeToNode(defaults, JsonOptions)!.AsObject();
            foreach (var (name, value) in saved)
            {
                if (merged.ContainsKey(name)) merged[name] = value?.DeepClone();
            }

            return merged.Deserialize<Options>(JsonOptions)!;
        }
        catch (Exception ex) when (ex is JsonException or ArgumentException or IOException or UnauthorizedAccessException)
        {
            logger.LogWarning(ex, "Could not read settings from {Path}, using default values", FilePath);
            return defaults;
        }
    }

    /// <summary>Saves the settings. Returns false if the file could not be written.</summary>
    public async Task<bool> SaveAsync(Options settings)
    {
        try
        {
            await fileSystem.File.WriteAllTextAsync(FilePath, JsonSerializer.Serialize(settings, JsonOptions)).ConfigureAwait(false);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            logger.LogWarning(ex, "Could not save settings to {Path}", FilePath);
            return false;
        }
    }
}
