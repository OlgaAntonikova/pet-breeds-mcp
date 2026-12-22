using System.Text.Json.Serialization;

namespace PetBreedsMcp.Data;

[JsonConverter(typeof(JsonStringEnumConverter<BreedSize>))]
internal enum BreedSize
{
    [JsonStringEnumMemberName("small")]
    Small,

    [JsonStringEnumMemberName("medium")]
    Medium,

    [JsonStringEnumMemberName("large")]
    Large,
}

[JsonConverter(typeof(JsonStringEnumConverter<Coat>))]
internal enum Coat
{
    [JsonStringEnumMemberName("short")]
    Short,

    /// <summary>Every coat that has to be brushed, clipped or stripped, not only a long one (SPEC A4).</summary>
    [JsonStringEnumMemberName("long")]
    Long,
}

/// <summary>A breed as the file gives it. The species is written with it.</summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "species")]
[JsonDerivedType(typeof(Dog), Dog.Species)]
[JsonDerivedType(typeof(Cat), Cat.Species)]
internal abstract record Breed(string Id, string Name, Coat Coat);

/// <param name="Id">The id in the file.</param>
/// <param name="Name">The name in English.</param>
/// <param name="Size">Null when the breed comes in several sizes.</param>
/// <param name="LifeExpectancyYears">Null when there is no usable figure.</param>
/// <param name="Coat">Whether the coat needs grooming.</param>
internal sealed record Dog(string Id, string Name, BreedSize? Size, decimal? LifeExpectancyYears, Coat Coat)
    : Breed(Id, Name, Coat)
{
    public const string Species = "dog";
}

/// <summary>A cat has no size and no life expectancy in this data (L-3).</summary>
internal sealed record Cat(string Id, string Name, Coat Coat) : Breed(Id, Name, Coat)
{
    public const string Species = "cat";
}
