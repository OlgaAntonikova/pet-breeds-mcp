using System.Text.Json;
using System.Text.RegularExpressions;
using PetBreedsMcp.Server;

namespace PetBreedsMcp.Data;

/// <summary>Reads the breed file and refuses one that is not exactly as SPEC A4 and B4 say.</summary>
internal static partial class BreedFile
{
    private const long MaxFileBytes = 5_000_000;
    private const int MaxReportedProblems = 20;
    private const decimal MinLifeExpectancyYears = 4;
    private const decimal MaxLifeExpectancyYears = 20;

    private const string DogList = "dogs";
    private const string CatList = "cats";

    private static readonly string[] Lists = [DogList, CatList];
    private static readonly string[] DogFields = ["id", "name", "size", "lifeExpectancyYears", "coat"];
    private static readonly string[] CatFields = ["id", "name", "coat"];

    /// <exception cref="StartupException">The file cannot be read or is not as it has to be.</exception>
    public static BreedList Load(string path)
    {
        var file = Path.GetFileName(path);
        var content = Read(path, file);

        var problems = new List<string>();
        BreedList? breeds = null;
        try
        {
            using var document = JsonDocument.Parse(content);
            breeds = Convert(document.RootElement, problems);
        }
        catch (JsonException failure)
        {
            // The message of the exception gives the place, which is what helps to find the slip.
            problems.Add($"is not valid JSON: {failure.Message}");
        }

        if (breeds is null || problems.Count > 0)
        {
            var more = problems.Count > MaxReportedProblems ? $"; and {problems.Count - MaxReportedProblems} more" : "";
            throw new StartupException(
                $"The breed file {file} was refused: {string.Join("; ", problems.Take(MaxReportedProblems))}{more}");
        }

        return breeds;
    }

    private static byte[] Read(string path, string file)
    {
        try
        {
            if (new FileInfo(path) is { Exists: true, Length: > MaxFileBytes })
            {
                throw new StartupException($"The breed file {file} was refused: it is larger than {MaxFileBytes} bytes");
            }

            return File.ReadAllBytes(path);
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
        {
            // Only the kind of the failure: its message holds the folder (SPEC B5).
            throw new StartupException($"The breed file {file} cannot be read: {failure.GetType().Name}", failure);
        }
    }

    private static BreedList? Convert(JsonElement root, List<string> problems)
    {
        if (!HasExactly(root, Lists))
        {
            problems.Add("does not hold exactly the lists dogs and cats");
            return null;
        }

        var dogs = ConvertList(root, DogList, DogFields, ConvertDog, problems);
        var cats = ConvertList(root, CatList, CatFields, ConvertCat, problems);
        return problems.Count > 0 ? null : new BreedList(dogs, cats);
    }

    private static List<TBreed> ConvertList<TBreed>(
        JsonElement root, string list, string[] fields, Func<JsonElement, List<string>, TBreed> convert, List<string> problems)
        where TBreed : Breed
    {
        var breeds = new List<TBreed>();
        var entries = root.GetProperty(list);
        if (entries.ValueKind != JsonValueKind.Array)
        {
            problems.Add($"{list}: is not a list");
            return breeds;
        }

        if (entries.GetArrayLength() == 0)
        {
            problems.Add($"{list}: holds no breed");
        }

        var number = 0;
        foreach (var entry in entries.EnumerateArray())
        {
            number++;
            var own = new List<string>();
            if (entry.ValueKind != JsonValueKind.Object)
            {
                own.Add("is not a breed");
            }
            else if (!HasExactly(entry, fields))
            {
                own.Add($"does not have exactly the fields {string.Join(", ", fields)}");
            }
            else
            {
                breeds.Add(convert(entry, own));
            }

            problems.AddRange(own.Select(problem => $"{list} {number}{IdOf(entry)}: {problem}"));
        }

        AddRepeated(breeds.Select(breed => breed.Id), StringComparer.Ordinal, $"{list}: the id", problems);
        AddRepeated(breeds.Select(breed => breed.Name), StringComparer.OrdinalIgnoreCase, $"{list}: the name", problems);
        return breeds;
    }

    private static Dog ConvertDog(JsonElement entry, List<string> problems)
    {
        var size = entry.GetProperty("size");
        var life = entry.GetProperty("lifeExpectancyYears");
        if (size.ValueKind == JsonValueKind.Null && life.ValueKind == JsonValueKind.Null)
        {
            problems.Add("has neither a size nor a life expectancy");
        }

        return new Dog(
            Id(entry, DogId(), problems), Name(entry, problems), Size(size, problems), LifeExpectancy(life, problems), CoatOf(entry, problems));
    }

    private static Cat ConvertCat(JsonElement entry, List<string> problems) =>
        new(Id(entry, CatId(), problems), Name(entry, problems), CoatOf(entry, problems));

    private static string Id(JsonElement entry, Regex form, List<string> problems)
    {
        var id = Text(entry.GetProperty("id"));
        if (id is null || !form.IsMatch(id))
        {
            problems.Add("has a wrong id");
        }

        return id ?? "";
    }

    private static string Name(JsonElement entry, List<string> problems)
    {
        var name = Text(entry.GetProperty("name"));
        if (string.IsNullOrEmpty(name) || name != name.Trim())
        {
            problems.Add("has no proper name");
        }

        return name ?? "";
    }

    private static BreedSize? Size(JsonElement value, List<string> problems)
    {
        if (value.ValueKind == JsonValueKind.Null)
        {
            return null;
        }

        switch (Text(value))
        {
            case "small":
                return BreedSize.Small;
            case "medium":
                return BreedSize.Medium;
            case "large":
                return BreedSize.Large;
            default:
                problems.Add("has an unknown size");
                return null;
        }
    }

    private static decimal? LifeExpectancy(JsonElement value, List<string> problems)
    {
        if (value.ValueKind == JsonValueKind.Null)
        {
            return null;
        }

        if (value.ValueKind == JsonValueKind.Number && value.TryGetDecimal(out var years)
            && years is >= MinLifeExpectancyYears and <= MaxLifeExpectancyYears)
        {
            return years;
        }

        problems.Add($"has a life expectancy that is not a number from {MinLifeExpectancyYears} to {MaxLifeExpectancyYears}");
        return null;
    }

    private static Coat CoatOf(JsonElement entry, List<string> problems)
    {
        switch (Text(entry.GetProperty("coat")))
        {
            case "short":
                return Coat.Short;
            case "long":
                return Coat.Long;
            default:
                problems.Add("has an unknown coat");
                return default;
        }
    }

    private static string? Text(JsonElement value) => value.ValueKind == JsonValueKind.String ? Decoded(value.GetString) : null;

    /// <summary>An object with each of the names once and no other.</summary>
    private static bool HasExactly(JsonElement value, string[] names) =>
        value.ValueKind == JsonValueKind.Object
        && value.EnumerateObject().Select(property => Decoded(() => property.Name)).Order(StringComparer.Ordinal)
            .SequenceEqual(names.Order(StringComparer.Ordinal));

    /// <summary>
    /// The text, or null when its bytes or escapes are no valid Unicode. The parser does not look into
    /// strings, so a file saved in another encoding fails only when one is read.
    /// </summary>
    private static string? Decoded(Func<string?> read)
    {
        try
        {
            return read();
        }
        catch (InvalidOperationException)
        {
            return null;
        }
    }

    /// <summary>The id for a message, when the entry has one: a number alone is hard to find in the file.</summary>
    private static string IdOf(JsonElement entry) =>
        entry.ValueKind == JsonValueKind.Object
        && entry.EnumerateObject().Where(property => Decoded(() => property.Name) == "id").Select(property => Text(property.Value))
            .LastOrDefault() is { } text
            ? $" ({text})"
            : "";

    private static void AddRepeated(IEnumerable<string> values, StringComparer comparer, string what, List<string> problems) =>
        problems.AddRange(values.GroupBy(value => value, comparer)
            .Where(group => group.Key.Length > 0 && group.Count() > 1)
            .Select(group => $"{what} {group.Last()} is there twice"));

    // \z and not $, which would let a line break at the end through.
    [GeneratedRegex(@"\Adog-[a-z0-9]+(-[a-z0-9]+)*\z")]
    private static partial Regex DogId();

    [GeneratedRegex(@"\Acat-[a-z0-9]+(-[a-z0-9]+)*\z")]
    private static partial Regex CatId();
}
