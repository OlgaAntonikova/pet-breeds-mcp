using System.Diagnostics;
using System.Text;

namespace PetBreedsMcp.Tests.Server;

/// <summary>What a run of the server left behind.</summary>
internal sealed record ServerRun(int ExitCode, IReadOnlyList<string> Output, string Errors);

/// <summary>Runs the built server as the process a client would start.</summary>
internal static class ServerProcess
{
    public static readonly TimeSpan Limit = TimeSpan.FromSeconds(30);

    public static string Program { get; } = Path.Combine(AppContext.BaseDirectory, "PetBreedsMcp.dll");

    /// <summary>Sends the lines, waits for the given number of answers, closes the input and waits for the end.</summary>
    public static async Task<ServerRun> ExchangeAsync(IEnumerable<string> lines, int answers, CancellationToken cancellation, params string[] arguments)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
        timeout.CancelAfter(Limit);

        using var process = Process.Start(new ProcessStartInfo("dotnet", [Program, .. arguments])
        {
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardInputEncoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false),
            StandardOutputEncoding = Encoding.UTF8,
            // Not the program's folder: a client starts the server from wherever it likes.
            WorkingDirectory = Path.GetTempPath(),
        })!;
        try
        {
            var errors = process.StandardError.ReadToEndAsync(timeout.Token);
            foreach (var line in lines)
            {
                await process.StandardInput.WriteLineAsync(line.AsMemory(), timeout.Token);
            }

            await process.StandardInput.FlushAsync(timeout.Token);

            var output = new List<string>();
            while (output.Count < answers && await process.StandardOutput.ReadLineAsync(timeout.Token) is { } answer)
            {
                output.Add(answer);
            }

            process.StandardInput.Close();
            while (await process.StandardOutput.ReadLineAsync(timeout.Token) is { } rest)
            {
                output.Add(rest);
            }

            await process.WaitForExitAsync(timeout.Token);
            return new ServerRun(process.ExitCode, output, await errors);
        }
        finally
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
            }
        }
    }
}
