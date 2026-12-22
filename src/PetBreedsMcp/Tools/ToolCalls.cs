using System.Diagnostics;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using ModelContextProtocol;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace PetBreedsMcp.Tools;

/// <summary>
/// Goes around every tool call: checks the arguments, turns a refusal into an answer the model can
/// act on (SPEC A7.3), and logs the call (SPEC B5). It logs an unexpected failure too, since the SDK
/// would do so outside the scope of the request; the caller is told nothing of it (SEC-ERR-1).
/// </summary>
internal static partial class ToolCalls
{
    private static readonly Func<ILogger, RequestId, IDisposable?> RequestScope =
        LoggerMessage.DefineScope<RequestId>("request {Request}");

    public static McpRequestHandler<CallToolRequestParams, CallToolResult> Handle(
        McpRequestHandler<CallToolRequestParams, CallToolResult> next, ILogger logger) => (context, cancellation) =>
        context.MatchedPrimitive is McpServerTool { ProtocolTool: var tool }
            ? AnswerAsync(tool, context.JsonRpcRequest.Id, context.Params?.Arguments, () => next(context, cancellation), logger)
            : next(context, cancellation);

    public static async ValueTask<CallToolResult> AnswerAsync(
        Tool tool, RequestId request, IEnumerable<KeyValuePair<string, JsonElement>>? arguments, Func<ValueTask<CallToolResult>> call, ILogger logger)
    {
        using var scope = RequestScope(logger, request);
        var started = Stopwatch.GetTimestamp();
        var refusal = ArgumentCheck.Problem(tool.InputSchema, arguments);
        if (refusal is null)
        {
            try
            {
                var result = await call();
                var duration = Stopwatch.GetElapsedTime(started);
                LogAnswered(logger, tool.Name, duration.TotalMilliseconds);
                return result;
            }
            catch (McpException refused) when (refused is not McpProtocolException)
            {
                refusal = refused.Message;
            }
#pragma warning disable CA1031 // The boundary of a tool call: whatever a tool throws is logged here once (REL-ERR-1).
            catch (Exception failure) when (failure is not (OperationCanceledException or McpProtocolException))
#pragma warning restore CA1031
            {
                var duration = Stopwatch.GetElapsedTime(started);
                LogFailed(logger, tool.Name, duration.TotalMilliseconds, failure);
                return Error("The server failed to answer. This is a fault of the server and not of the input.");
            }
        }

        // The reason is not logged, since it may repeat what the caller wrote; the caller has it.
        LogRefused(logger, tool.Name);
        return Error(refusal);
    }

    private static CallToolResult Error(string text) => new() { IsError = true, Content = [new TextContentBlock { Text = text }] };

    [LoggerMessage(Level = LogLevel.Information, Message = "{Tool} answered in {Milliseconds:F1} ms")]
    private static partial void LogAnswered(ILogger logger, string tool, double milliseconds);

    [LoggerMessage(Level = LogLevel.Error, Message = "{Tool} failed in {Milliseconds:F1} ms")]
    private static partial void LogFailed(ILogger logger, string tool, double milliseconds, Exception failure);

    [LoggerMessage(Level = LogLevel.Warning, Message = "{Tool} refused its input")]
    private static partial void LogRefused(ILogger logger, string tool);
}
