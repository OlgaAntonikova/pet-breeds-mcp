using System.Text.Json;

namespace PetBreedsMcp.Tools;

/// <summary>
/// Checks the arguments of a call against the schema the tool declares (SEC-INPUT-1). The SDK answers
/// a missing or a wrong argument without saying which, and passes over one it does not know, so a
/// misspelt condition would be left out of the answer without a word.
/// </summary>
internal static class ArgumentCheck
{
    /// <summary>What is wrong, in a sentence that lets the caller put it right; null when nothing is.</summary>
    public static string? Problem(JsonElement schema, IEnumerable<KeyValuePair<string, JsonElement>>? arguments)
    {
        var given = (arguments ?? []).ToDictionary(StringComparer.Ordinal);
        var parameters = schema.GetProperty("properties").EnumerateObject().ToDictionary(p => p.Name, p => p.Value, StringComparer.Ordinal);

        if (given.Keys.FirstOrDefault(name => !parameters.ContainsKey(name)) is { } unknown)
        {
            return $"There is no parameter '{unknown}'. The parameters are: {string.Join(", ", parameters.Keys)}.";
        }

        if (schema.TryGetProperty("required", out var required)
            && required.EnumerateArray().Select(name => name.GetString()!).FirstOrDefault(name => !given.ContainsKey(name)) is { } missing)
        {
            return $"{missing} is required.";
        }

        return given.Select(argument => ValueProblem(argument.Key, parameters[argument.Key], argument.Value))
            .FirstOrDefault(problem => problem is not null);
    }

    private static string? ValueProblem(string name, JsonElement parameter, JsonElement value)
    {
        var type = parameter.GetProperty("type").GetString();
        if (type != TypeOf(value))
        {
            return $"{name} has to be a {type}.";
        }

        if (value.ValueKind != JsonValueKind.String)
        {
            return null;
        }

        var text = value.GetString()!;
        if (parameter.TryGetProperty("enum", out var allowed))
        {
            var values = allowed.EnumerateArray().Select(item => item.GetString()).ToList();
            return values.Contains(text, StringComparer.Ordinal) ? null : $"{name} has to be one of: {string.Join(", ", values)}.";
        }

        return parameter.TryGetProperty("maxLength", out var longest) && text.EnumerateRunes().Count() > longest.GetInt32()
            ? $"{name} may have at most {longest.GetInt32()} characters."
            : null;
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
