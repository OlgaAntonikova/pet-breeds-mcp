using System.Text.Json;

namespace PetBreedsMcp.Tools;

/// <summary>
/// Checks the arguments of a call against the schema the tool declares (SEC-INPUT-1). The SDK answers
/// a missing or a wrong argument without saying which, and passes over one it does not know, so a
/// misspelt condition would be left out of the answer without a word.
/// </summary>
internal static class ArgumentCheck
{
    private const int MaxRepeatedLength = 100;

    /// <summary>What is wrong, in a sentence that lets the caller put it right; null when nothing is.</summary>
    public static string? Problem(JsonElement schema, IEnumerable<KeyValuePair<string, JsonElement>>? arguments)
    {
        var given = (arguments ?? []).ToDictionary(StringComparer.Ordinal);
        var parameters = schema.GetProperty("properties").EnumerateObject().ToDictionary(p => p.Name, p => p.Value, StringComparer.Ordinal);

        if (given.Keys.FirstOrDefault(name => !parameters.ContainsKey(name)) is { } unknown)
        {
            return $"There is no parameter '{Repeated(unknown)}'. The parameters are: {string.Join(", ", parameters.Keys)}.";
        }

        if (schema.TryGetProperty("required", out var required)
            && required.EnumerateArray().Select(name => name.GetString()!).FirstOrDefault(name => !given.ContainsKey(name)) is { } missing)
        {
            return $"{missing} is required.";
        }

        return given.Select(argument => ValueProblem(argument.Key, parameters[argument.Key], argument.Value))
            .FirstOrDefault(problem => problem is not null);
    }

    /// <summary>What the caller wrote, for a message: a long text is cut, so that an error stays small (REL-PERF-2).</summary>
    public static string Repeated(string text)
    {
        // By runes, so that the cut does not split a character in two.
        var beginning = string.Concat(text.EnumerateRunes().Take(MaxRepeatedLength));
        return beginning.Length < text.Length ? beginning + "..." : text;
    }

    private static string? ValueProblem(string name, JsonElement parameter, JsonElement value)
    {
        // A parameter that may be left out has two types, and null is the same as leaving it out.
        var declared = parameter.GetProperty("type");
        var types = declared.ValueKind == JsonValueKind.Array ? declared.EnumerateArray().Select(type => type.GetString()!).ToList() : [declared.GetString()!];
        if (!types.Contains(TypeOf(value), StringComparer.Ordinal))
        {
            var type = types.First(type => type != "null");
            return $"{name} has to be a {(type == "array" ? "list" : type)}.";
        }

        return value.ValueKind switch
        {
            JsonValueKind.String => TextProblem(name, parameter, value.GetString()!),
            JsonValueKind.Number => NumberProblem(name, parameter, value),
            JsonValueKind.Array => ListProblem(name, parameter, value),
            _ => null,
        };
    }

    private static string? TextProblem(string name, JsonElement parameter, string text)
    {
        if (parameter.TryGetProperty("enum", out var allowed))
        {
            var values = allowed.EnumerateArray().Select(item => item.GetString()).ToList();
            return values.Contains(text, StringComparer.Ordinal) ? null : $"{name} has to be one of: {string.Join(", ", values)}.";
        }

        return parameter.TryGetProperty("maxLength", out var longest) && text.EnumerateRunes().Count() > longest.GetInt32()
            ? $"{name} may have at most {longest.GetInt32()} characters."
            : null;
    }

    private static string? NumberProblem(string name, JsonElement parameter, JsonElement value)
    {
        if (!parameter.TryGetProperty("minimum", out var least) || !parameter.TryGetProperty("maximum", out var most))
        {
            return null;
        }

        return value.TryGetDecimal(out var number) && number >= least.GetDecimal() && number <= most.GetDecimal()
            ? null
            : $"{name} has to be from {least} to {most}.";
    }

    private static string? ListProblem(string name, JsonElement parameter, JsonElement value)
    {
        if (parameter.TryGetProperty("minItems", out var fewest) && parameter.TryGetProperty("maxItems", out var most)
            && (value.GetArrayLength() < fewest.GetInt32() || value.GetArrayLength() > most.GetInt32()))
        {
            return $"{name} has to hold {fewest} to {most} values.";
        }

        var item = parameter.GetProperty("items");
        return value.EnumerateArray().Select(entry => ValueProblem($"Every value of {name}", item, entry)).FirstOrDefault(problem => problem is not null);
    }

    private static string TypeOf(JsonElement value) => value.ValueKind switch
    {
        JsonValueKind.String => "string",
        JsonValueKind.Number => "number",
        JsonValueKind.Array => "array",
        JsonValueKind.True or JsonValueKind.False => "boolean",
        JsonValueKind.Object => "object",
        _ => "null",
    };
}
