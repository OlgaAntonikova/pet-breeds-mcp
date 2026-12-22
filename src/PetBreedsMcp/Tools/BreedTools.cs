using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using ModelContextProtocol;
using ModelContextProtocol.Server;
using PetBreedsMcp.Data;
using PetBreedsMcp.Search;

namespace PetBreedsMcp.Tools;

/// <summary>
/// The tools of SPEC A7. The descriptions are read by the model and are part of the product. The
/// types, the allowed values and the longest text declared on the parameters have been checked by
/// <see cref="ArgumentCheck"/> before a call.
/// </summary>
[McpServerToolType]
internal sealed class BreedTools(BreedList breeds)
{
    private const int MaxFoundBreeds = 10;
    private const int MaxQueryLength = 100;

    private const string AnySpecies = "any";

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
}
