using System.Text.Json;
using System.Text.RegularExpressions;

namespace PetBreedsMcp.Tests.Repository;

/// <summary>The checks of INV-10 and RULE-STDOUT-PROTOCOL as functions over file contents, so that
/// each can be shown to refuse a bad input (RULE-NEGATIVE-TEST).</summary>
internal static partial class RepositoryContract
{
    private static readonly string[] Forbidden =
    [
        "FluentAssertions",
        "Moq",
        "Newtonsoft.Json",
        "Microsoft.NET.Test.Sdk",
        "xunit.runner.visualstudio",
        "ModelContextProtocol.AspNetCore",
        "FuzzySharp",
        "Fastenshtein",
        "F23.StringSimilarity",
    ];

    /// <summary>Forbidden packages in a restored graph (<c>project.assets.json</c>).</summary>
    public static IReadOnlyList<string> ForbiddenPackages(string assetsJson)
    {
        using var assets = JsonDocument.Parse(assetsJson);
        return [.. assets.RootElement.GetProperty("libraries").EnumerateObject()
            .Select(library => library.Name.Split('/')[0])
            .Where(name => Forbidden.Contains(name, StringComparer.OrdinalIgnoreCase))];
    }

    /// <summary>Lines that name System.Console in any form.</summary>
    public static IReadOnlyList<string> ConsoleUses(string source) =>
        [.. source.Split('\n').Where(line => ConsolePattern().IsMatch(line)).Select(line => line.Trim())];

    [GeneratedRegex(@"\bSystem\s*\.\s*Console\b|(?<![.\w])Console\s*\.|\busing\s+static\s+Console\b")]
    private static partial Regex ConsolePattern();
}
