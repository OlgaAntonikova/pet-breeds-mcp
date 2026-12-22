namespace PetBreedsMcp.Data;

/// <summary>
/// What the values that are easy to misread mean (SPEC A4), in the words the model reads. One place,
/// so that a description and a result cannot disagree.
/// </summary>
internal static class Meanings
{
    public const string Coat =
        "coat 'long' means a coat that needs grooming (brushing, clipping or stripping), also a curly or wiry one, "
        + "and not necessarily long hair; 'short' is every other coat.";

    public const string Size = "size null means that the breed comes in several sizes; it is not missing data.";

    public const string LifeExpectancy =
        "lifeExpectancyYears is the median of the breed in the UK; null means no data, so say so and do not estimate.";

    public const string Cats = "Cats have no size and no life expectancy in this data.";

    public const string OfDogs = Coat + " " + Size + " " + LifeExpectancy;

    public const string OfCats = Coat + " " + Cats;

    public const string All = Coat + " " + Size + " " + LifeExpectancy + " " + Cats;

    /// <summary>What matters for these breeds.</summary>
    public static string Of(IReadOnlyCollection<Breed> breeds) =>
        breeds.All(breed => breed is Dog) ? OfDogs : breeds.All(breed => breed is Cat) ? OfCats : All;
}
