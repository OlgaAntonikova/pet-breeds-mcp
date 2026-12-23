namespace PetBreedsMcp.Data;

/// <summary>Where some of the fields come from.</summary>
/// <param name="Fields">The fields this source stands behind.</param>
/// <param name="Text">The source, or that there is none, in words to pass on.</param>
/// <param name="Url">Where to find it; null when nothing is published.</param>
/// <param name="License">The licence of the data; null when none is stated.</param>
internal sealed record Source(IReadOnlyList<string> Fields, string Text, string? Url, string? License);

/// <summary>The sources of SPEC A5. The file does not carry them.</summary>
internal static class Sources
{
    private static readonly Source Longevity = new(
        ["size", "lifeExpectancyYears"],
        "McMillan et al. 2024, Longevity of companion dog breeds: those at risk from early death, Scientific Reports 14:531. "
            + "The life expectancy is the median of the breed in the UK. "
            + "Changes made: some breeds were renamed, and figures from fewer than 30 deaths are left out.",
        "https://doi.org/10.1038/s41598-023-50458-w",
        "CC BY 4.0");

    private static readonly Source DogBreeds = new(
        ["name"],
        "The list of dog breeds: a selection from Supplementary Table 5 of McMillan et al. 2024, made by the PetsCare project. "
            + "It holds the 155 breeds the study estimates a life expectancy for, and ten breeds of the Balkans it gives none for. "
            + "Changes made: some breeds were renamed.",
        "https://doi.org/10.1038/s41598-023-50458-w",
        "CC BY 4.0");

    private static readonly Source CatBreeds = new(
        ["name"],
        "FIFe, Breeds: the list of recognised cat breeds.",
        "https://fifeweb.org/cats/breeds/",
        null);

    private static readonly Source Coats = new(
        ["coat"],
        "Set by the PetsCare project from general knowledge; no publication stands behind it.",
        null,
        null);

    public static IReadOnlyList<Source> OfDogs { get; } = [Longevity, Coats];

    /// <summary>With the source of the list itself, which a single breed does not have to name (SPEC A5).</summary>
    public static IReadOnlyList<Source> OfDogsAndTheirList { get; } = [Longevity, DogBreeds, Coats];

    public static IReadOnlyList<Source> OfCats { get; } = [CatBreeds, Coats];

    /// <summary>Each source once, however many breeds need it.</summary>
    public static IReadOnlyList<Source> Of(IReadOnlyCollection<Breed> breeds) =>
        [.. breeds.SelectMany(breed => breed is Dog ? OfDogs : OfCats).Distinct()];
}
