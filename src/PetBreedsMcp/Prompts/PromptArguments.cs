using System.Text.Json;
using ModelContextProtocol;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace PetBreedsMcp.Prompts;

/// <summary>
/// Checks the arguments of a prompt against those it declares (SEC-INPUT-1), since the SDK answers a
/// missing one without saying which. A prompt has no result for an error, only a protocol error.
/// </summary>
internal static class PromptArguments
{
    public static McpRequestHandler<GetPromptRequestParams, GetPromptResult> Handle(
        McpRequestHandler<GetPromptRequestParams, GetPromptResult> next) => (context, cancellation) =>
        context.MatchedPrimitive is McpServerPrompt { ProtocolPrompt: var prompt } && Problem(prompt, context.Params?.Arguments) is { } problem
            ? throw new McpProtocolException(problem, McpErrorCode.InvalidParams)
            : next(context, cancellation);

    /// <summary>What is wrong; null when nothing is. The SDK logs it, so it repeats nothing the caller wrote.</summary>
    public static string? Problem(Prompt prompt, IEnumerable<KeyValuePair<string, JsonElement>>? arguments)
    {
        var given = (arguments ?? []).ToDictionary(StringComparer.Ordinal);
        var declared = prompt.Arguments ?? [];
        if (given.Keys.Except(declared.Select(argument => argument.Name), StringComparer.Ordinal).Any())
        {
            return $"There is an argument the prompt does not have. The arguments are: {string.Join(", ", declared.Select(argument => argument.Name))}.";
        }

        if (declared.FirstOrDefault(argument => argument.Required == true && !given.ContainsKey(argument.Name)) is { } missing)
        {
            return $"{missing.Name} is required.";
        }

        return given.Where(argument => argument.Value.ValueKind != JsonValueKind.String)
            .Select(argument => $"{argument.Key} has to be a string.").FirstOrDefault();
    }
}
