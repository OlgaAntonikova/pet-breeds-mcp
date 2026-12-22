using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Protocol;
using PetBreedsMcp.Data;
using PetBreedsMcp.Prompts;
using PetBreedsMcp.Resources;
using PetBreedsMcp.Tools;

namespace PetBreedsMcp.Server;

/// <summary>Builds and runs the MCP server on the standard streams.</summary>
internal static partial class ServerHost
{
    private const string Name = "pet-breeds";

    private const string Instructions =
        "Breeds of dogs and cats from a curated, sourced list. Take every figure and property of a breed from these tools "
        + "and never from memory. When a life expectancy is null or a breed is not found, say that there is no data. "
        + "Name the source of the values you pass on. " + Meanings.All;

    private static readonly string Version =
        typeof(ServerHost).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()!.InformationalVersion;

    /// <summary>Loads the breeds and serves until the client closes the input.</summary>
    /// <exception cref="StartupException">The arguments or the breed file are not as they have to be.</exception>
    public static async Task RunAsync(string[] arguments, ILoggerFactory loggers)
    {
        var logger = loggers.CreateLogger(typeof(ServerHost));
        LogStarting(logger, Name, Version);

        var options = ServerArguments.Parse(arguments);
        var breeds = BreedFile.Load(options.DataPath);
        LogLoaded(logger, options.DataLabel, breeds.Dogs.Count, breeds.Cats.Count);

        var toolLogger = loggers.CreateLogger(typeof(ToolCalls));

        // The empty builder: the default one logs to stdout and reads settings from the working
        // directory, which the client chooses (D-003).
        var builder = Host.CreateEmptyApplicationBuilder(settings: null);
        builder.Services.AddSingleton(loggers);
        builder.Services.AddSingleton(breeds);
        builder.Services
            .AddMcpServer(server =>
            {
                server.ServerInfo = new Implementation { Name = Name, Version = Version };
                server.ServerInstructions = Instructions;
            })
            .WithStdioServerTransport()
            .WithRequestFilters(filters => filters
                .AddCallToolFilter(next => ToolCalls.Handle(next, toolLogger))
                .AddGetPromptFilter(PromptArguments.Handle))
            .WithTools<BreedTools>(ServerJson.Options)
            .WithResources<BreedResources>()
            .WithPrompts([typeof(BreedPrompts)]);

        using var host = builder.Build();
        await host.RunAsync();
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Starting {Name} {Version}")]
    private static partial void LogStarting(ILogger logger, string name, string version);

    [LoggerMessage(Level = LogLevel.Information, Message = "Loaded the breed file ({File}): {Dogs} dogs, {Cats} cats")]
    private static partial void LogLoaded(ILogger logger, string file, int dogs, int cats);
}
