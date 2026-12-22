using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using ModelContextProtocol;
using ModelContextProtocol.Server;
using PetBreedsMcp.Data;
using PetBreedsMcp.Search;

namespace PetBreedsMcp.Tools;

/// <summary>
/// The tools of SPEC A7. The descriptions are read by the model and are part of the product. The
/// types, the allowed values, the ranges and the lengths declared on the parameters have been checked by
/// <see cref="ArgumentCheck"/> before a call.
/// </summary>
[McpServerToolType]
internal sealed class BreedTools(BreedList breeds)
{
    private const int MaxFoundBreeds = 10;
    private const int MaxQueryLength = 100;

    private const int MinYears = 0;
    private const int MaxYears = 30;
    private const int MinCompared = 2;
    private const int MaxCompared = 5;

    private const string AnySpecies = "any";

    // As the file and the results write them.
    private const string Small = "small";
    private const string Medium = "medium";
    private const string Large = "large";
    private const string Short = "short";
    private const string Long = "long";

    [McpServerTool(
        Name = "search_breeds", Title = "Search breeds by name",
        ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description(
        "Finds dog and cat breeds by name and returns their ids, the best match first, at most 10. "
        + "Use it whenever the person names a breed, because the other tools need the id. "
        + "Incomplete and misspelt names are found; pass breed names in English. "
        + "It looks at names only: it cannot search by size, coat or life expectancy. "
        + "An empty list means that this data has no such breed.")]
    public SearchResult SearchBreeds(
        [Description("The name of the breed or a part of it, in English."), Length(1, MaxQueryLength)]
        string query,
        [Description("Which species to look in."), AllowedValues(Dog.Species, Cat.Species, AnySpecies)]
        string species = AnySpecies)
    {
        if (!BreedSearch.HasWords(query))
        {
            throw new McpException("query has to hold a letter or a digit.");
        }

        IEnumerable<Breed> searched = species switch
        {
            Dog.Species => breeds.Dogs,
            Cat.Species => breeds.Cats,
            _ => [.. breeds.Dogs, .. breeds.Cats],
        };

        var found = BreedSearch.Find(searched, query);
        return new SearchResult(
            [.. found.Take(MaxFoundBreeds).Select(breed => new FoundBreed(breed.Id, breed.Name, breed is Dog ? Dog.Species : Cat.Species))],
            found.Count);
    }

    [McpServerTool(
        Name = "get_breed", Title = "Get one breed",
        ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description(
        "Returns everything this data holds on one breed, with the source of each value. "
        + "Use it for a question about a single breed; call search_breeds first to get the id. "
        + Meanings.All + " Name the source when you pass on a value.")]
    public BreedResult GetBreed(
        [Description("The id of the breed as search_breeds returns it, for example dog-beagle.")]
        string id) =>
        BreedResult.Of(breeds.Find(id) ?? throw new McpException("id is not the id of a breed. Call search_breeds to find it by name."));

    [McpServerTool(
        Name = "filter_breeds", Title = "Filter breeds by property",
        ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description(
        "Returns every breed of one species that meets all the given conditions, by name, with all its fields and the sources. "
        + "Use it to choose breeds by size, coat or life expectancy; use search_breeds for a name. "
        + "Without a condition it returns the whole species. "
        + "A breed with null in a field that is filtered on never matches; excludedForMissingData counts, by field, those "
        + "that meet every other condition. Tell the person about them: under size they come in several sizes, under "
        + "lifeExpectancyYears they have no figure. " + Meanings.All + " Name the source when you pass on a value.")]
    public FilterResult FilterBreeds(
        [Description("Which species to filter."), AllowedValues(Dog.Species, Cat.Species)]
        string species,
        [Description("The size of the breed. Dogs only."), AllowedValues(Small, Medium, Large, null)]
        string? size = null,
        [Description("'long' is every coat that needs grooming, 'short' every other."), AllowedValues(Short, Long, null)]
        string? coat = null,
        [Description("The lowest life expectancy, inclusive: 14 includes a breed at 14.0, so for 'longer than 14' leave those out yourself. Dogs only."),
            Range(MinYears, MaxYears)]
        decimal? minLifeExpectancyYears = null,
        [Description("The highest life expectancy, inclusive. Dogs only."), Range(MinYears, MaxYears)]
        decimal? maxLifeExpectancyYears = null)
    {
        Coat? wantedCoat = coat is null ? null : coat == Long ? Coat.Long : Coat.Short;
        if (species == Cat.Species)
        {
            if (size is not null || minLifeExpectancyYears is not null || maxLifeExpectancyYears is not null)
            {
                throw new McpException(
                    "This data has no size and no life expectancy for cats, so size, minLifeExpectancyYears and "
                    + "maxLifeExpectancyYears are for dogs only. Cats can be filtered by coat.");
            }

            var cats = BreedFilter.Cats(breeds.Cats, wantedCoat);
            return new FilterResult(cats, cats.Count, new MissingData(0, 0), Meanings.OfCats, Sources.OfCats);
        }

        if (minLifeExpectancyYears > maxLifeExpectancyYears)
        {
            throw new McpException("minLifeExpectancyYears may not be above maxLifeExpectancyYears.");
        }

        BreedSize? wantedSize = size switch
        {
            null => null,
            Small => BreedSize.Small,
            Medium => BreedSize.Medium,
            _ => BreedSize.Large,
        };
        var (dogs, missing) = BreedFilter.Dogs(
            breeds.Dogs, new DogConditions(wantedSize, wantedCoat, minLifeExpectancyYears, maxLifeExpectancyYears));
        return new FilterResult(dogs, dogs.Count, missing, Meanings.OfDogs, Sources.OfDogs);
    }

    [McpServerTool(
        Name = "compare_breeds", Title = "Compare breeds",
        ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description(
        "Returns 2 to 5 breeds side by side, in the order asked, with all their fields and the sources. "
        + "Use it when the person compares breeds; call search_breeds first to get the ids. Dogs and cats may be mixed. "
        + Meanings.All + " Name the source when you pass on a value.")]
    public ComparisonResult CompareBreeds(
        [Description("The ids of 2 to 5 different breeds as search_breeds returns them."), Length(MinCompared, MaxCompared)]
        string[] ids)
    {
        if (ids.Distinct(StringComparer.Ordinal).Count() < ids.Length)
        {
            throw new McpException("ids has to hold different ids.");
        }

        var unknown = ids.Where(id => breeds.Find(id) is null).ToList();
        if (unknown.Count > 0)
        {
            throw new McpException($"ids holds ids of no breed: {string.Join(", ", unknown.Select(ArgumentCheck.Repeated))}. Call search_breeds to find them by name.");
        }

        var compared = ids.Select(id => breeds.Find(id)!).ToList();
        return new ComparisonResult(compared, Meanings.Of(compared), Sources.Of(compared));
    }
}
