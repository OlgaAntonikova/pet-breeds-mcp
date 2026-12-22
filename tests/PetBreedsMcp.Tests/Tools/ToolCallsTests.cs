using System.Text.Json;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Protocol;
using PetBreedsMcp.Tests.Server;
using PetBreedsMcp.Tools;

namespace PetBreedsMcp.Tests.Tools;

public sealed class ToolCallsTests
{
    private static readonly Tool Tool = new()
    {
        Name = "get_breed",
        InputSchema = JsonElement.Parse("""{"type":"object","properties":{}}"""),
    };

    private readonly RecordingLogger logger = new();

    [Fact]
    public async Task OPS_LOG_2_and_SEC_ERR_1_an_unexpected_failure_is_logged_with_its_request_and_not_told()
    {
        var failure = new InvalidOperationException("secret detail");

        var result = await ToolCalls.AnswerAsync(Tool, new RequestId(77), null, () => throw failure, logger);

        var record = logger.Records.ShouldHaveSingleItem();
        record.Level.ShouldBe(LogLevel.Error);
        record.Message.ShouldStartWith("get_breed failed in ");
        record.Exception.ShouldBe(failure);
        record.Scope.ShouldBe("request 77");

        result.IsError.ShouldBe(true);
        result.Content.ShouldHaveSingleItem().ShouldBeOfType<TextContentBlock>().Text
            .ShouldBe("The server failed to answer. This is a fault of the server and not of the input.");
    }

    [Fact]
    public async Task A_check_that_fails_itself_is_logged_like_a_tool_that_fails()
    {
        var broken = new Tool { Name = "get_breed", InputSchema = JsonElement.Parse("""{"type":"object"}""") };

        var result = await ToolCalls.AnswerAsync(broken, new RequestId(77), null, () => throw new InvalidOperationException(), logger);

        result.IsError.ShouldBe(true);
        logger.Records.ShouldHaveSingleItem().Exception.ShouldBeOfType<KeyNotFoundException>();
    }

    [Fact]
    public async Task A_call_that_is_cancelled_is_no_failure()
    {
        await Should.ThrowAsync<OperationCanceledException>(async () =>
            await ToolCalls.AnswerAsync(Tool, new RequestId(77), null, () => throw new OperationCanceledException(), logger));

        logger.Records.ShouldBeEmpty();
    }
}
