using System.ComponentModel;
using System.Text.Json;
using ModelContextProtocol;
using ModelContextProtocol.Server;
using PetBreedsMcp.Data;
using PetBreedsMcp.Server;
using PetBreedsMcp.Tools;

namespace PetBreedsMcp.Resources;

/// <summary>The resources of SPEC A6, which the application reads whole.</summary>
[McpServerResourceType]
internal sealed class BreedResources(BreedList breeds)
{
    private const string Json = "application/json";

    [McpServerResource(UriTemplate = "breeds://dogs", Name = "dogs", Title = "All dog breeds", MimeType = Json)]
    [Description("Every dog breed with size, life expectancy and coat, and the sources. " + Meanings.All)]
    public string Dogs() => Write(new { Breeds = breeds.Dogs.ToList<Breed>(), Meaning = Meanings.OfDogs, Sources = Sources.OfDogs });

    [McpServerResource(UriTemplate = "breeds://cats", Name = "cats", Title = "All cat breeds", MimeType = Json)]
    [Description("Every cat breed with its coat, and the sources. " + Meanings.OfCats)]
    public string Cats() => Write(new { Breeds = breeds.Cats.ToList<Breed>(), Meaning = Meanings.OfCats, Sources = Sources.OfCats });

    [McpServerResource(UriTemplate = "breeds://sources", Name = "sources", Title = "Sources and meanings", MimeType = Json)]
    [Description("Where the values come from, with the attribution, and what they mean.")]
    public static string AllSources() => Write(new { Dogs = Sources.OfDogsAndTheirList, Cats = Sources.OfCats, Meaning = Meanings.All });

    [McpServerResource(UriTemplate = "breeds://breed/{id}", Name = "breed", Title = "One breed", MimeType = Json)]
    [Description("One breed by its id, for example breeds://breed/dog-beagle, with its sources. " + Meanings.All)]
    public string Breed([Description("The id of the breed.")] string id) =>
        Write(BreedResult.Of(breeds.Find(id)
            ?? throw new McpProtocolException("There is no breed with this id.", McpErrorCode.ResourceNotFound)));

    private static string Write<T>(T value) => JsonSerializer.Serialize(value, ServerJson.Options);
}
