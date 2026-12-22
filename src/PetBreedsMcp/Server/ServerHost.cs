using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Protocol;

namespace PetBreedsMcp.Server;

/// <summary>Builds and runs the MCP server on the standard streams.</summary>
internal static partial class ServerHost
{
    private const string Name = "pet-breeds";

    private static readonly string Version =
        typeof(ServerHost).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()!.InformationalVersion;

    /// <summary>Serves until the client closes the input.</summary>
    public static async Task RunAsync(ILoggerFactory loggers)
    {
        var logger = loggers.CreateLogger(typeof(ServerHost));
        LogStarting(logger, Name, Version);

        // The empty builder: the default one logs to stdout and reads settings from the working
        // directory, which the client chooses (D-003).
        var builder = Host.CreateEmptyApplicationBuilder(settings: null);
        builder.Services.AddSingleton(loggers);
        builder.Services
            .AddMcpServer(options => options.ServerInfo = new Implementation { Name = Name, Version = Version })
            .WithStdioServerTransport();

        using var host = builder.Build();
        await host.RunAsync();
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Starting {Name} {Version}")]
    private static partial void LogStarting(ILogger logger, string name, string version);
}
