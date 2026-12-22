using PetBreedsMcp.Data;

namespace PetBreedsMcp.Search;

/// <summary>What a dog has to be; null is no condition. The limits are inclusive.</summary>
internal sealed record DogConditions(BreedSize? Size, Coat? Coat, decimal? MinLifeExpectancyYears, decimal? MaxLifeExpectancyYears);

/// <summary>How many breeds met every other condition and have no value in the field.</summary>
internal sealed record MissingData(int Size, int LifeExpectancyYears);

/// <summary>Picks breeds by their properties (SPEC A7.2).</summary>
internal static class BreedFilter
{
    public static (IReadOnlyList<Breed> Breeds, MissingData Missing) Dogs(IEnumerable<Dog> dogs, DogConditions conditions)
    {
        var (size, coat, min, max) = conditions;
        var found = new List<Breed>();
        var withoutSize = 0;
        var withoutLife = 0;
        foreach (var dog in dogs.Where(dog => coat is null || dog.Coat == coat))
        {
            // Comparing with null is false, so a missing value meets no condition.
            var sizeMet = size is null || dog.Size == size;
            var lifeMet = (min is null || dog.LifeExpectancyYears >= min) && (max is null || dog.LifeExpectancyYears <= max);
            if (sizeMet && lifeMet)
            {
                found.Add(dog);
            }
            else if (lifeMet && dog.Size is null)
            {
                withoutSize++;
            }
            else if (sizeMet && dog.LifeExpectancyYears is null)
            {
                withoutLife++;
            }
        }

        return (ByName(found), new MissingData(withoutSize, withoutLife));
    }

    public static IReadOnlyList<Breed> Cats(IEnumerable<Cat> cats, Coat? coat) =>
        ByName(cats.Where(cat => coat is null || cat.Coat == coat));

    private static List<Breed> ByName(IEnumerable<Breed> breeds) =>
        [.. breeds.OrderBy(breed => BreedSearch.SortName(breed.Name), StringComparer.Ordinal).ThenBy(breed => breed.Id, StringComparer.Ordinal)];
}
