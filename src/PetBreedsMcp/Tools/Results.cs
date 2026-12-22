using PetBreedsMcp.Data;
using PetBreedsMcp.Search;

namespace PetBreedsMcp.Tools;

/// <summary>A breed as a search names it.</summary>
internal sealed record FoundBreed(string Id, string Name, string Species);

/// <param name="Breeds">The best matches first.</param>
/// <param name="TotalMatches">How many breeds matched, also those beyond the ones listed.</param>
internal sealed record SearchResult(IReadOnlyList<FoundBreed> Breeds, int TotalMatches);

/// <summary>
/// One breed with what its values mean and where they come from. The meaning is here too, since who
/// reads the result may not have the description (SPEC A4).
/// </summary>
internal sealed record BreedResult(Breed Breed, string Meaning, IReadOnlyList<Source> Sources)
{
    public static BreedResult Of(Breed breed) => new(breed, Meanings.Of([breed]), Data.Sources.Of([breed]));
}

/// <summary>The breeds that meet the conditions, all of them, by name.</summary>
internal sealed record FilterResult(
    IReadOnlyList<Breed> Breeds, int TotalMatches, MissingData ExcludedForMissingData, string Meaning, IReadOnlyList<Source> Sources);

/// <summary>The breeds in the order asked.</summary>
internal sealed record ComparisonResult(IReadOnlyList<Breed> Breeds, string Meaning, IReadOnlyList<Source> Sources);
