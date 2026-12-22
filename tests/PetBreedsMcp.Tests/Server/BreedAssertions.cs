using System.Text.Json;
using PetBreedsMcp.Tests.Data;

namespace PetBreedsMcp.Tests.Server;

/// <summary>What holds for every answer that shows breeds, against the file itself.</summary>
internal static class BreedAssertions
{
    private static readonly JsonElement Accepted = JsonElement.Parse(File.ReadAllText(BreedFileTests.BundledPath));

    public static List<JsonElement> Entries(string list) => [.. Accepted.GetProperty(list).EnumerateArray()];

    /// <summary>The same fields with the same values, and the species besides.</summary>
    public static void ShouldEqual(JsonElement breed, JsonElement entry, string species)
    {
        breed.GetProperty("species").GetString().ShouldBe(species);
        breed.EnumerateObject().Count().ShouldBe(entry.EnumerateObject().Count() + 1);
        foreach (var field in entry.EnumerateObject())
        {
            JsonElement.DeepEquals(breed.GetProperty(field.Name), field.Value).ShouldBeTrue($"{field.Name} of {entry}");
        }
    }

    /// <summary>A result says itself what is easy to misread (SPEC A4).</summary>
    public static void ShouldBeExplained(JsonElement result, string species)
    {
        var meaning = result.GetProperty("meaning").GetString()!;
        meaning.ShouldContain("not necessarily long hair");
        string[] others = species == "dog"
            ? ["size null means that the breed comes in several sizes", "null means no data"]
            : ["Cats have no size and no life expectancy"];
        others.ShouldAllBe(part => meaning.Contains(part));
    }

    /// <summary>Each property has one source, and the coat is credited to no publication.</summary>
    public static void ShouldBeSourced(JsonElement sources, string species)
    {
        var all = sources.EnumerateArray().ToList();
        string[] properties = species switch
        {
            "dog" => ["coat", "lifeExpectancyYears", "size"],
            "cat" => ["coat", "name"],
            _ => ["coat", "lifeExpectancyYears", "name", "size"],
        };
        all.SelectMany(source => source.GetProperty("fields").EnumerateArray()).Select(field => field.GetString()).Order()
            .ShouldBe(properties);

        var coat = all.Single(source => source.GetProperty("fields").EnumerateArray().Any(field => field.GetString() == "coat"));
        coat.GetProperty("url").ValueKind.ShouldBe(JsonValueKind.Null);
        coat.GetProperty("text").GetString()!.ShouldContain("no publication");
    }
}
