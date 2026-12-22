using PetBreedsMcp.Tests.Data;

namespace PetBreedsMcp.Tests.Server;

/// <summary>filter_breeds and compare_breeds as a client sees them.</summary>
public sealed class FilterAndCompareTests(RunningServer server) : IClassFixture<RunningServer>
{
    [Fact]
    public async Task Small_short_coated_dogs_from_14_1_years_are_the_Lancashire_Heeler()
    {
        var result = await server.CallAsync("filter_breeds", new()
        {
            ["species"] = "dog",
            ["size"] = "small",
            ["coat"] = "short",
            ["minLifeExpectancyYears"] = 14.1,
        });

        var breed = result.GetProperty("breeds").EnumerateArray().ShouldHaveSingleItem();
        breed.GetProperty("id").GetString().ShouldBe("dog-lancashire-heeler");
        breed.GetProperty("lifeExpectancyYears").GetDecimal().ShouldBe(15.4m);
        result.GetProperty("totalMatches").GetInt32().ShouldBe(1);
    }

    [Fact]
    public async Task A_minimum_of_14_includes_the_breeds_at_14()
    {
        var lives = (await server.CallAsync("filter_breeds", new() { ["species"] = "dog", ["minLifeExpectancyYears"] = 14 }))
            .GetProperty("breeds").EnumerateArray().Select(breed => breed.GetProperty("lifeExpectancyYears").GetDecimal()).ToList();

        lives.ShouldContain(14.0m);
        lives.ShouldAllBe(years => years >= 14);
    }

    [Theory]
    [InlineData("size", "large")]
    [InlineData("coat", "long")]
    [InlineData("maxLifeExpectancyYears", 9)]
    public async Task Each_condition_reaches_the_filter(string name, object value)
    {
        var all = await server.CallAsync("filter_breeds", new() { ["species"] = "dog" });
        var some = await server.CallAsync("filter_breeds", new() { ["species"] = "dog", [name] = value });

        some.GetProperty("totalMatches").GetInt32().ShouldBeInRange(1, all.GetProperty("totalMatches").GetInt32() - 1);
        foreach (var breed in some.GetProperty("breeds").EnumerateArray())
        {
            if (value is string text)
            {
                breed.GetProperty(name).GetString().ShouldBe(text);
            }
            else
            {
                breed.GetProperty("lifeExpectancyYears").GetDecimal().ShouldBeLessThanOrEqualTo(9);
            }
        }
    }

    [Theory]
    [InlineData("medium")]
    [InlineData("small")]
    public async Task The_breed_of_several_sizes_is_counted_when_a_size_is_asked(string size)
    {
        var result = await server.CallAsync("filter_breeds", new() { ["species"] = "dog", ["size"] = size });

        var excluded = result.GetProperty("excludedForMissingData");
        excluded.GetProperty("size").GetInt32().ShouldBe(1);
        excluded.GetProperty("lifeExpectancyYears").GetInt32().ShouldBe(0);
        result.GetProperty("breeds").EnumerateArray().ShouldAllBe(breed => breed.GetProperty("size").GetString() == size);
    }

    [Theory]
    [InlineData("dog", "dogs")]
    [InlineData("cat", "cats")]
    public async Task INV_4_and_INV_5_a_species_is_returned_whole_as_in_the_file_with_its_sources(string species, string list)
    {
        var result = await server.CallAsync("filter_breeds", new() { ["species"] = species });

        var entries = BreedAssertions.Entries(list).ToDictionary(entry => entry.GetProperty("id").GetString()!);
        var breeds = result.GetProperty("breeds").EnumerateArray().ToList();
        breeds.Count.ShouldBe(entries.Count);
        result.GetProperty("totalMatches").GetInt32().ShouldBe(entries.Count);
        breeds.Select(breed => breed.GetProperty("id").GetString()).Distinct().Count().ShouldBe(entries.Count);
        foreach (var breed in breeds)
        {
            BreedAssertions.ShouldEqual(breed, entries[breed.GetProperty("id").GetString()!], species);
        }

        BreedAssertions.ShouldBeSourced(result.GetProperty("sources"), species);
        BreedAssertions.ShouldBeExplained(result, species);
    }

    [Fact]
    public async Task Cats_are_filtered_by_coat()
    {
        var result = await server.CallAsync("filter_breeds", new() { ["species"] = "cat", ["coat"] = "long" });

        result.GetProperty("totalMatches").GetInt32().ShouldBe(
            BreedAssertions.Entries("cats").Count(entry => entry.GetProperty("coat").GetString() == "long"));
    }

    [Theory]
    [InlineData("size", "small")]
    [InlineData("minLifeExpectancyYears", 10)]
    [InlineData("maxLifeExpectancyYears", 10)]
    public async Task A_cat_with_a_condition_for_dogs_is_refused_with_the_reason(string name, object value)
    {
        (await server.RefusalAsync("filter_breeds", new() { ["species"] = "cat", [name] = value }))
            .ShouldStartWith("This data has no size and no life expectancy for cats");
    }

    [Fact]
    public async Task Wrong_conditions_are_refused()
    {
        (await server.RefusalAsync("filter_breeds", [])).ShouldBe("species is required.");
        (await server.RefusalAsync("filter_breeds", new() { ["species"] = "any" })).ShouldBe("species has to be one of: dog, cat.");
        (await server.RefusalAsync("filter_breeds", new() { ["species"] = "dog", ["minLifeExpectancyYears"] = 31 }))
            .ShouldBe("minLifeExpectancyYears has to be from 0 to 30.");
        (await server.RefusalAsync("filter_breeds", new() { ["species"] = "dog", ["maxLifeExpectancyYears"] = -1 }))
            .ShouldBe("maxLifeExpectancyYears has to be from 0 to 30.");
        (await server.RefusalAsync("filter_breeds", new() { ["species"] = "dog", ["minLifeExpectancyYears"] = 12, ["maxLifeExpectancyYears"] = 11 }))
            .ShouldBe("minLifeExpectancyYears may not be above maxLifeExpectancyYears.");
        (await server.RefusalAsync("filter_breeds", new() { ["species"] = "dog", ["minimumLife"] = 12 })).ShouldStartWith("There is no parameter 'minimumLife'.");
    }

    [Fact]
    public async Task INV_4_and_INV_5_breeds_are_compared_in_the_order_asked_with_the_sources_of_both_species()
    {
        string[] ids = ["dog-poodle", "cat-thai", "dog-akita"];
        var result = await server.CallAsync("compare_breeds", new() { ["ids"] = ids });

        var breeds = result.GetProperty("breeds").EnumerateArray().ToList();
        breeds.Select(breed => breed.GetProperty("id").GetString()).ShouldBe(ids);
        foreach (var (breed, species) in breeds.Zip(["dog", "cat", "dog"]))
        {
            var entry = BreedAssertions.Entries(species + "s").Single(entry => entry.GetProperty("id").GetString() == breed.GetProperty("id").GetString());
            BreedAssertions.ShouldEqual(breed, entry, species);
        }

        BreedAssertions.ShouldBeSourced(result.GetProperty("sources"), "any");
        BreedAssertions.ShouldBeExplained(result, "dog");
        BreedAssertions.ShouldBeExplained(result, "cat");
    }

    [Theory]
    [InlineData("dog", "dog-poodle", "dog-pug")]
    [InlineData("cat", "cat-thai", "cat-maine-coon")]
    public async Task Breeds_of_one_species_come_with_the_sources_of_that_species(string species, params string[] ids)
    {
        var result = await server.CallAsync("compare_breeds", new() { ["ids"] = ids });

        BreedAssertions.ShouldBeSourced(result.GetProperty("sources"), species);
        BreedAssertions.ShouldBeExplained(result, species);
    }

    [Fact]
    public async Task Wrong_ids_are_refused_and_every_unknown_one_is_named()
    {
        (await RefusedIdsAsync("dog-pug", "dog-unicorn", "cat-dragon"))
            .ShouldBe("ids holds ids of no breed: dog-unicorn, cat-dragon. Call search_breeds to find them by name.");
        (await RefusedIdsAsync("dog-pug", new string('x', 5000))).ShouldBe($"ids holds ids of no breed: {new string('x', 100)}.... Call search_breeds to find them by name.");
        (await RefusedIdsAsync("dog-pug", "dog-pug")).ShouldBe("ids has to hold different ids.");
        (await RefusedIdsAsync("dog-pug")).ShouldBe("ids has to hold 2 to 5 values.");
        (await RefusedIdsAsync("a", "b", "c", "d", "e", "f")).ShouldBe("ids has to hold 2 to 5 values.");
    }

    [Fact]
    public async Task INV_8_the_data_file_is_the_same_after_a_filter_and_a_comparison()
    {
        var before = await File.ReadAllBytesAsync(BreedFileTests.BundledPath, TestContext.Current.CancellationToken);

        string[] ids = ["dog-pug", "cat-thai"];
        await server.CallAsync("filter_breeds", new() { ["species"] = "dog" });
        await server.CallAsync("compare_breeds", new() { ["ids"] = ids });

        (await File.ReadAllBytesAsync(BreedFileTests.BundledPath, TestContext.Current.CancellationToken)).ShouldBe(before);
    }

    private Task<string> RefusedIdsAsync(params string[] ids) => server.RefusalAsync("compare_breeds", new() { ["ids"] = ids });
}
