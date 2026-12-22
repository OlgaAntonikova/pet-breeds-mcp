using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

namespace PetBreedsMcp.Tests.Server;

/// <summary>One server process with the client of the SDK, shared by the tests of a class.</summary>
public sealed class RunningServer : IAsyncLifetime
{
    private McpClient? client;

    public McpClient Client => client ?? throw new InvalidOperationException("The server was not started");

    public async ValueTask InitializeAsync()
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        timeout.CancelAfter(ServerProcess.Limit);
        client = await McpClient.CreateAsync(
            new StdioClientTransport(new StdioClientTransportOptions { Command = "dotnet", Arguments = [ServerProcess.Program] }),
            cancellationToken: timeout.Token);
    }

    public ValueTask DisposeAsync() => client?.DisposeAsync() ?? ValueTask.CompletedTask;

    /// <summary>Calls a tool that has to answer, and returns its structured content.</summary>
    public async Task<JsonElement> CallAsync(string tool, Dictionary<string, object?> arguments)
    {
        var result = await CallRawAsync(tool, arguments);
        result.IsError.ShouldNotBe(true, TextOf(result));

        // Clients that read only text get the same.
        var structured = result.StructuredContent.ShouldNotBeNull();
        JsonElement.DeepEquals(JsonElement.Parse(TextOf(result)), structured).ShouldBeTrue();
        return structured;
    }

    /// <summary>Calls a tool that has to refuse, and returns what it says.</summary>
    public async Task<string> RefusalAsync(string tool, Dictionary<string, object?> arguments)
    {
        var result = await CallRawAsync(tool, arguments);
        result.IsError.ShouldBe(true);
        return TextOf(result);
    }

    public async Task<JsonElement> ReadAsync(string uri)
    {
        using var timeout = Limited();
        var result = await Client.ReadResourceAsync(uri, cancellationToken: timeout.Token);
        var content = result.Contents.ShouldHaveSingleItem().ShouldBeOfType<TextResourceContents>();
        content.MimeType.ShouldBe("application/json");
        return JsonElement.Parse(content.Text);
    }

    private static CancellationTokenSource Limited()
    {
        var timeout = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        timeout.CancelAfter(ServerProcess.Limit);
        return timeout;
    }

    private static string TextOf(CallToolResult result) =>
        result.Content.ShouldHaveSingleItem().ShouldBeOfType<TextContentBlock>().Text;

    private async Task<CallToolResult> CallRawAsync(string tool, Dictionary<string, object?> arguments)
    {
        using var timeout = Limited();
        return await Client.CallToolAsync(tool, arguments, cancellationToken: timeout.Token);
    }
}
