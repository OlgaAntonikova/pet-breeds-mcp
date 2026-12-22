namespace PetBreedsMcp.Data;

/// <summary>The accepted breeds. It does not change after loading.</summary>
internal sealed class BreedList(IReadOnlyList<Dog> dogs, IReadOnlyList<Cat> cats)
{
    private readonly Dictionary<string, Breed> byId =
        dogs.Concat<Breed>(cats).ToDictionary(breed => breed.Id, StringComparer.Ordinal);

    public IReadOnlyList<Dog> Dogs { get; } = dogs;

    public IReadOnlyList<Cat> Cats { get; } = cats;

    public Breed? Find(string id) => byId.GetValueOrDefault(id);
}
