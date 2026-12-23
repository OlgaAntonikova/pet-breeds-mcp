using System.Globalization;
using System.Text.Json;
using ModelContextProtocol.Client;

namespace PetBreedsMcp.Tests.Server;

/// <summary>The built server as a process, seen from its standard streams.</summary>
public sealed class ServerProcessTests
{
    private const string PersonsWords = "my-private-words";

    private const string Initialize =
        """{"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2025-06-18","capabilities":{},"clientInfo":{"name":"test","version":"1"}}}""";

    private const string Initialized = """{"jsonrpc":"2.0","method":"notifications/initialized"}""";

    private const string UnknownMethod = """{"jsonrpc":"2.0","id":2,"method":"no/such/method"}""";

    private const string UnknownTool =
        """{"jsonrpc":"2.0","id":3,"method":"tools/call","params":{"name":"no_such_tool","arguments":{"query":""" + "\"" + PersonsWords + "\"}}}";

    private const string GoodCall =
        """{"jsonrpc":"2.0","id":41,"method":"tools/call","params":{"name":"search_breeds","arguments":{"query":""" + "\"" + PersonsWords + "\"}}}";

    private const string RefusedCall =
        """{"jsonrpc":"2.0","id":42,"method":"tools/call","params":{"name":"search_breeds","arguments":{"query":"pug",""" + "\"" + PersonsWords + "\":1}}}";

    private const string NotJson = $"this is not a message: {PersonsWords}";

    [Fact]
    public async Task The_answer_to_initialize_holds_the_name_and_the_version()
    {
        var run = await ServerProcess.ExchangeAsync([Initialize], answers: 1, TestContext.Current.CancellationToken);

        using var answer = JsonDocument.Parse(run.Output.ShouldHaveSingleItem(run.Errors));
        answer.RootElement.GetProperty("id").GetInt32().ShouldBe(1);
        var server = answer.RootElement.GetProperty("result").GetProperty("serverInfo");
        server.GetProperty("name").GetString().ShouldBe("pet-breeds");
        server.GetProperty("version").GetString().ShouldBe("1.0.1");
    }

    // The client of the SDK begins with the newer `server/discover` instead of `initialize`.
    [Fact]
    public async Task The_client_of_the_SDK_is_told_the_name_and_the_version()
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        timeout.CancelAfter(ServerProcess.Limit);

        await using var client = await McpClient.CreateAsync(
            new StdioClientTransport(new StdioClientTransportOptions { Command = "dotnet", Arguments = [ServerProcess.Program] }),
            cancellationToken: timeout.Token);

        var server = client.ServerInfo.ShouldNotBeNull();
        server.Name.ShouldBe("pet-breeds");
        server.Version.ShouldBe("1.0.1");
    }

    [Fact]
    public async Task INV_1_the_output_holds_only_protocol_messages_also_when_calls_fail()
    {
        var run = await ServerProcess.ExchangeAsync(
            [Initialize, Initialized, NotJson, UnknownMethod, UnknownTool], answers: 3, TestContext.Current.CancellationToken);

        run.Output.Count.ShouldBeGreaterThanOrEqualTo(3, run.Errors);
        foreach (var line in run.Output)
        {
            using var message = JsonDocument.Parse(line);
            message.RootElement.GetProperty("jsonrpc").GetString().ShouldBe("2.0");
        }
    }

    [Fact]
    public async Task The_server_ends_without_an_error_when_the_client_closes_the_input()
    {
        var run = await ServerProcess.ExchangeAsync([Initialize, Initialized], answers: 1, TestContext.Current.CancellationToken);

        run.Output.Count.ShouldBe(1);
        run.ExitCode.ShouldBe(0, run.Errors);
    }

    [Fact]
    public async Task OPS_LOG_5_the_log_begins_with_the_version_on_the_error_stream()
    {
        var run = await ServerProcess.ExchangeAsync([Initialize, Initialized], answers: 1, TestContext.Current.CancellationToken);

        var first = run.Errors.Split('\n')[0];
        first.ShouldMatch(@"^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}\.\d{3}Z info: ");
        first.ShouldContain("pet-breeds 1.0.1");

        // The Z is true: a local time would be off by the zone of the machine (not seen where that is UTC).
        var written = DateTimeOffset.Parse(first.Split(' ')[0], CultureInfo.InvariantCulture);
        (DateTimeOffset.UtcNow - written).Duration().ShouldBeLessThan(TimeSpan.FromMinutes(5));
    }

    [Fact]
    public async Task OPS_LOG_2_a_refused_request_is_logged_as_a_warning()
    {
        var run = await ServerProcess.ExchangeAsync(
            [Initialize, Initialized, UnknownMethod], answers: 2, TestContext.Current.CancellationToken);

        run.Errors.Split('\n').ShouldContain(line => line.Contains("Z warn: ") && line.Contains("no/such/method"));
    }

    [Fact]
    public async Task Every_tool_call_is_logged_with_its_request_and_its_outcome()
    {
        var run = await ServerProcess.ExchangeAsync(
            [Initialize, Initialized, GoodCall, RefusedCall], answers: 3, TestContext.Current.CancellationToken);

        var lines = run.Errors.Split('\n');
        lines.Single(line => line.Contains("request 41")).ShouldMatch(@"Z info: .* search_breeds answered in \d+\.\d ms");
        lines.Single(line => line.Contains("request 42")).ShouldMatch(@"Z warn: .* search_breeds refused its input");
    }

    [Fact]
    public async Task OPS_LOG_3_the_words_of_the_person_do_not_reach_the_log()
    {
        var run = await ServerProcess.ExchangeAsync(
            [Initialize, Initialized, NotJson, UnknownTool, GoodCall, RefusedCall], answers: 4, TestContext.Current.CancellationToken);

        // Both calls did arrive with the words, and the refusal repeats them to the caller.
        run.Output.ShouldContain(line => line.Contains(PersonsWords));
        run.Errors.ShouldContain("search_breeds");
        run.Errors.ShouldNotContain(PersonsWords);
    }

    /// <summary>The SDK logs the message of a refused prompt, so no refusal may repeat an argument (D-007).</summary>
    [Fact]
    public async Task OPS_LOG_3_the_words_of_the_person_in_a_refused_prompt_do_not_reach_the_log()
    {
        string[] refused =
        [
            Prompt(51, "choose_breed", new { species = PersonsWords, wishes = PersonsWords }),
            Prompt(52, "choose_breed", new { species = "dog", wishes = string.Concat(Enumerable.Repeat(PersonsWords, 100)) }),
            Prompt(53, "choose_breed", new Dictionary<string, string> { ["species"] = "dog", ["wishes"] = "small", [PersonsWords] = "x" }),
            Prompt(54, "choose_breed", new { species = "dog", wishes = new[] { PersonsWords } }),
            Prompt(55, "choose_breed", new { wishes = PersonsWords }),
            Prompt(56, "compare_breeds_report", new { breeds = string.Concat(Enumerable.Repeat(PersonsWords, 100)) }),
        ];

        var run = await ServerProcess.ExchangeAsync([Initialize, Initialized, .. refused], answers: 7, TestContext.Current.CancellationToken);

        run.Output.Count(line => line.Contains("\"code\":-32602")).ShouldBe(refused.Length);
        run.Errors.ShouldContain("choose_breed");
        run.Errors.ShouldContain("compare_breeds_report");
        run.Errors.ShouldNotContain(PersonsWords);
    }

    private static string Prompt(int id, string name, object arguments) =>
        JsonSerializer.Serialize(new { jsonrpc = "2.0", id, method = "prompts/get", @params = new { name, arguments } });
}
