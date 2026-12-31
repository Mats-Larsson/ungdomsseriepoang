using System.Collections;
using System.Globalization;
using System.Net;
using System.Reflection;
using CsvHelper;
using CsvHelper.Configuration;

namespace Usp;

public static class Helper
{
    /// <summary>Version from the release tag, e.g. "1.2.3" (without the "+commit" suffix).</summary>
    public static string AppVersion { get; } =
        (typeof(Helper).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "")
        .Split('+')[0];

    /// <summary>True if the request comes from the computer that the application runs on.</summary>
    public static bool IsLocal(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var remote = context.Connection.RemoteIpAddress;
        if (remote == null) return false;
        return IPAddress.IsLoopback(remote.IsIPv4MappedToIPv6 ? remote.MapToIPv4() : remote)
               || remote.Equals(context.Connection.LocalIpAddress);
    }

    public static string ToCsvText<T>(IEnumerable<T> participantPointsList)
    {
        CsvConfiguration configuration = new(CultureInfo.InvariantCulture)
        {
            Delimiter = "\t"
        };
        using var stream = new MemoryStream();
        using (var writer = new StreamWriter(stream, leaveOpen: true))
        {
            using var csv = new CsvWriter(writer, configuration);
            csv.WriteRecords((IEnumerable)participantPointsList);
            writer.Flush();
        }
        stream.Position = 0;
        using var reader = new StreamReader(stream);
        var text = reader.ReadToEnd();
        return text;
    }
}