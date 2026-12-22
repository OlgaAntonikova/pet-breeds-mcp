using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Console;

namespace PetBreedsMcp.Server;

/// <summary>The one logger of the process (SPEC B5).</summary>
internal static class LoggingSetup
{
    public static ILoggerFactory CreateFactory() => LoggerFactory.Create(logging =>
    {
        logging.SetMinimumLevel(LogLevel.Information);

        // Below Warning the libraries log every message, which would double the lines of the server,
        // and the SDK the raw text of a line it cannot parse, which may be a person's words (D-004).
        logging.AddFilter("Microsoft", LogLevel.Warning);
        logging.AddFilter("ModelContextProtocol", LogLevel.Warning);

        logging.AddSimpleConsole(format =>
        {
            format.SingleLine = true;
            format.IncludeScopes = true;
            format.UseUtcTimestamp = true;
            format.TimestampFormat = "yyyy-MM-dd'T'HH:mm:ss.fff'Z' ";
            format.ColorBehavior = LoggerColorBehavior.Disabled;
        });

        // stdout belongs to the protocol: every level goes to stderr (RULE-STDOUT-PROTOCOL).
        logging.AddConsole(console => console.LogToStandardErrorThreshold = LogLevel.Trace);
    });
}
