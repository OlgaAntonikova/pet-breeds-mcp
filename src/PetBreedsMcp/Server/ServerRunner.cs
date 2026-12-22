using Microsoft.Extensions.Logging;

namespace PetBreedsMcp.Server;

/// <summary>The top-level handler of the process (OPS-LOG-4).</summary>
internal static partial class ServerRunner
{
    private const int Success = 0;
    private const int Failure = 1;

    /// <summary>Runs the server to its end and returns the exit code of the process.</summary>
    public static async Task<int> RunAsync(Func<Task> run, ILogger logger)
    {
        try
        {
            await run();
            return Success;
        }
        catch (StartupException refusal)
        {
            // Its message is all there is to know; a stack would hide it. It may quote the file, so a
            // line break in it must not begin a line of the log.
            var reason = refusal.Message.ReplaceLineEndings(" ");
            LogCannotStart(logger, reason);
            return Failure;
        }
#pragma warning disable CA1031 // The entry point is the one place that catches everything (REL-ERR-1).
        catch (Exception failure)
#pragma warning restore CA1031
        {
            LogStopped(logger, failure);
            return Failure;
        }
    }

    [LoggerMessage(Level = LogLevel.Critical, Message = "The server cannot start. {Reason}")]
    private static partial void LogCannotStart(ILogger logger, string reason);

    [LoggerMessage(Level = LogLevel.Critical, Message = "The server stopped because of an unexpected failure")]
    private static partial void LogStopped(ILogger logger, Exception failure);
}
