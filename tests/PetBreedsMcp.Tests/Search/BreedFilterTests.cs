using System.Text.Json;
using PetBreedsMcp.Data;
using PetBreedsMcp.Search;
using PetBreedsMcp.Tests.Data;

namespace PetBreedsMcp.Tests.Search;

/// <summary>The rules of SPEC A7.2, on lists made for one rule and on the accepted list.</summary>
public sealed class BreedFilterTests
{
    private static readonly DogConditions None = new(null, null, null, null);

    private static readonly Dog[] Dogs =
    [
        new("dog-a", "Alfa", BreedSize.Small, 14.0m, Coat.Short),
        new("dog-b", "Bravo", BreedSize.Small, 15.4m, Coat.Long),
        new("dog-c", "Charlie", BreedSize.Large, 10.1m, Coat.Short),
        new("dog-d", "Delta", null, 14.0m, Coat.Long),
        new("dog-e", "Echo", BreedSize.Small, null, Coat.Short),
    ];

    [Fact]
    public void Without_a_condition_every_dog_is_there_and_none_is_left_out()
    {
        Filter(None).ShouldBe("dog-a dog-b dog-c dog-d dog-e; size 0, life 0");
    }

    [Fact]
    public void The_limits_are_inclusive()
    {
        Filter(None with { MinLifeExpectancyYears = 14 }).ShouldBe("dog-a dog-b dog-d; size 0, life 1");
        Filter(None with { MinLifeExpectancyYears = 14.1m }).ShouldBe("dog-b; size 0, life 1");
        Filter(None with { MaxLifeExpectancyYears = 14 }).ShouldBe("dog-a dog-c dog-d; size 0, life 1");
        Filter(None with { MaxLifeExpectancyYears = 13.9m }).ShouldBe("dog-c; size 0, life 1");
        Filter(None with { MinLifeExpectancyYears = 14, MaxLifeExpectancyYears = 14 }).ShouldBe("dog-a dog-d; size 0, life 1");
    }

    [Fact]
    public void A_missing_value_is_counted_only_when_every_other_condition_is_met()
    {
        Filter(None with { Size = BreedSize.Small }).ShouldBe("dog-a dog-b dog-e; size 1, life 0");
        Filter(None with { Size = BreedSize.Small, Coat = Coat.Short }).ShouldBe("dog-a dog-e; size 0, life 0");
        Filter(None with { Size = BreedSize.Large, MinLifeExpectancyYears = 12 }).ShouldBe("; size 1, life 0");
        Filter(None with { Size = BreedSize.Small, MaxLifeExpectancyYears = 14 }).ShouldBe("dog-a; size 1, life 1");
        Filter(None with { Coat = Coat.Long, MinLifeExpectancyYears = 15 }).ShouldBe("dog-b; size 0, life 0");
    }

    [Fact]
    public void A_breed_that_lacks_both_values_misses_another_condition_for_each()
    {
        var (breeds, missing) = BreedFilter.Dogs(
            [new Dog("dog-x", "X", null, null, Coat.Short)], None with { Size = BreedSize.Small, MinLifeExpectancyYears = 5 });

        breeds.ShouldBeEmpty();
        missing.ShouldBe(new MissingData(0, 0));
    }

    [Fact]
    public void Breeds_come_by_name_whatever_the_accents_and_the_case()
    {
        Dog[] dogs =
        [
            new("dog-1", "Tornjak", null, 10, Coat.Long),
            new("dog-2", "\u0160arplaninac", null, 10, Coat.Long),
            new("dog-3", "beagle", null, 10, Coat.Short),
            new("dog-4", "Akita", null, 10, Coat.Short),
        ];

        BreedFilter.Dogs(dogs, None).Breeds.Select(breed => breed.Name).ShouldBe(["Akita", "beagle", "\u0160arplaninac", "Tornjak"]);
    }

    [Fact]
    public void Cats_are_picked_by_their_coat()
    {
        Cat[] cats = [new("cat-b", "Bravo", Coat.Long), new("cat-a", "Alfa", Coat.Short)];

        BreedFilter.Cats(cats, null).Select(breed => breed.Id).ShouldBe(["cat-a", "cat-b"]);
        BreedFilter.Cats(cats, Coat.Long).Select(breed => breed.Id).ShouldBe(["cat-b"]);
    }

    /// <summary>Every combination of conditions, against the raw file and the words of INV-6.</summary>
    [Fact]
    public void INV_6_a_breed_is_there_exactly_when_it_meets_every_condition()
    {
        var entries = JsonElement.Parse(File.ReadAllText(BreedFileTests.BundledPath)).GetProperty("dogs").EnumerateArray()
            .Select(dog => (
                Id: dog.GetProperty("id").GetString()!,
                Size: dog.GetProperty("size").GetString(),
                Coat: dog.GetProperty("coat").GetString(),
                Life: dog.GetProperty("lifeExpectancyYears") is { ValueKind: JsonValueKind.Number } life ? life.GetDecimal() : (decimal?)null))
            .ToList();
        var dogs = BreedFile.Load(BreedFileTests.BundledPath).Dogs;

        BreedSize?[] sizes = [null, BreedSize.Small, BreedSize.Medium, BreedSize.Large];
        Coat?[] coats = [null, Coat.Short, Coat.Long];
        decimal?[] limits = [null, 4, 10.1m, 12, 14, 15.4m, 20];
        foreach (var (size, coat, min, max) in
            from size in sizes from coat in coats from min in limits from max in limits select (size, coat, min, max))
        {
            var sizeMet = Ids(dog => size is null || string.Equals(dog.Size, size.ToString(), StringComparison.OrdinalIgnoreCase));
            var coatMet = Ids(dog => coat is null || string.Equals(dog.Coat, coat.ToString(), StringComparison.OrdinalIgnoreCase));
            var lifeMet = Ids(dog => (min is null && max is null) || (dog.Life is { } life && life >= (min ?? 0) && life <= (max ?? 99)));
            var noSize = size is null ? [] : Ids(dog => dog.Size is null);
            var noLife = min is null && max is null ? [] : Ids(dog => dog.Life is null);

            var (breeds, missing) = BreedFilter.Dogs(dogs, new DogConditions(size, coat, min, max));

            var what = $"{size} {coat} {min} {max}";
            breeds.Select(breed => breed.Id).ShouldBe(sizeMet.Intersect(coatMet).Intersect(lifeMet), ignoreOrder: true, what);
            missing.Size.ShouldBe(noSize.Intersect(coatMet).Intersect(lifeMet).Count(), what);
            missing.LifeExpectancyYears.ShouldBe(noLife.Intersect(coatMet).Intersect(sizeMet).Count(), what);
        }

        List<string> Ids(Func<(string Id, string? Size, string? Coat, decimal? Life), bool> met) => [.. entries.Where(met).Select(dog => dog.Id)];
    }

    private static string Filter(DogConditions conditions)
    {
        var (breeds, missing) = BreedFilter.Dogs(Dogs, conditions);
        return $"{string.Join(' ', breeds.Select(breed => breed.Id))}; size {missing.Size}, life {missing.LifeExpectancyYears}";
    }
}
