using System.Text.Json;
using ModelContextProtocol;
using PetBreedsMcp.Tests.Data;

namespace PetBreedsMcp.Tests.Server;

/// <summary>The tools and the resources as a client sees them, against the file itself.</summary>
public sealed class ToolAndResourceTests(RunningServer server) : IClassFixture<RunningServer>
{
    [Theory]
    [InlineData("Beagle", "dog-beagle")]
    [InlineData("beagel", "dog-beagle")]
    [InlineData("bigl", "dog-beagle")]
    [InlineData("sarpl", "dog-sarplaninac")]
    public async Task A_name_is_found(string query, string id)
    {
        var result = await server.CallAsync("search_breeds", new() { ["query"] = query });

        result.GetProperty("breeds")[0].GetProperty("id").GetString().ShouldBe(id);
    }

    [Theory]
    [InlineData("dog", "dog")]
    [InlineData("cat", "cat")]
    [InlineData("any", "cat dog")]
    [InlineData(null, "cat dog")]
    public async Task A_search_keeps_to_the_species(string? species, string expected)
    {
        // "b" begins the names of dogs and of cats.
        var arguments = new Dictionary<string, object?> { ["query"] = "b" };
        if (species is not null)
        {
            arguments["species"] = species;
        }

        // The totals: of the ten that are listed, all could be of one species.
        var total = (await server.CallAsync("search_breeds", arguments)).GetProperty("totalMatches").GetInt32();

        var lists = expected.Split(' ').Select(one => one + "s");
        total.ShouldBe(lists.Sum(list => BreedAssertions.Entries(list).Count(entry =>
            entry.GetProperty("name").GetString()!.Split(' ', '-', '(').Any(word => word.StartsWith('B')))));
    }

    [Fact]
    public async Task A_search_lists_ten_breeds_and_says_how_many_there_are()
    {
        var result = await server.CallAsync("search_breeds", new() { ["query"] = "terrier" });

        result.GetProperty("breeds").GetArrayLength().ShouldBe(10);
        result.GetProperty("totalMatches").GetInt32().ShouldBe(
            BreedAssertions.Entries("dogs").Count(entry => entry.GetProperty("name").GetString()!.Contains("Terrier", StringComparison.Ordinal)));
    }

    [Fact]
    public async Task INV_4_and_INV_5_every_breed_is_returned_as_in_the_file_with_its_sources()
    {
        foreach (var (list, species) in new[] { ("dogs", "dog"), ("cats", "cat") })
        {
            foreach (var entry in BreedAssertions.Entries(list))
            {
                var id = entry.GetProperty("id").GetString()!;
                var fromTool = await server.CallAsync("get_breed", new() { ["id"] = id });
                BreedAssertions.ShouldEqual(fromTool.GetProperty("breed"), entry, species);
                BreedAssertions.ShouldBeSourced(fromTool.GetProperty("sources"), species);
                BreedAssertions.ShouldBeExplained(fromTool, species);

                var fromResource = await server.ReadAsync($"breeds://breed/{id}");
                JsonElement.DeepEquals(fromResource, fromTool).ShouldBeTrue(id);
            }
        }
    }

    [Theory]
    [InlineData("breeds://dogs", "dogs", "dog")]
    [InlineData("breeds://cats", "cats", "cat")]
    public async Task INV_4_and_INV_5_a_list_holds_every_breed_as_in_the_file_with_its_sources(string uri, string list, string species)
    {
        var resource = await server.ReadAsync(uri);

        var breeds = resource.GetProperty("breeds").EnumerateArray().ToList();
        breeds.Count.ShouldBe(BreedAssertions.Entries(list).Count);
        foreach (var (breed, entry) in breeds.Zip(BreedAssertions.Entries(list)))
        {
            BreedAssertions.ShouldEqual(breed, entry, species);
        }

        BreedAssertions.ShouldBeSourced(resource.GetProperty("sources"), species);
        BreedAssertions.ShouldBeExplained(resource, species);
    }

    [Fact]
    public async Task The_sources_hold_the_attribution_the_licence_asks_for()
    {
        var resource = await server.ReadAsync("breeds://sources");

        var longevity = resource.GetProperty("dogs")[0];
        longevity.GetProperty("text").GetString()!.ShouldContain("McMillan et al. 2024");
        longevity.GetProperty("text").GetString()!.ShouldContain("Changes made:");
        longevity.GetProperty("url").GetString().ShouldBe("https://doi.org/10.1038/s41598-023-50458-w");
        longevity.GetProperty("license").GetString().ShouldBe("CC BY 4.0");

        // The whole list is from the study, also the ten breeds that it gives no life expectancy.
        var list = resource.GetProperty("dogs").EnumerateArray().Single(source => source.GetProperty("fields")[0].GetString() == "name");
        list.GetProperty("text").GetString()!.ShouldContain("Supplementary Table 5 of McMillan et al. 2024");
        list.GetProperty("text").GetString()!.ShouldContain("ten breeds of the Balkans it gives none for");
        list.GetProperty("text").GetString()!.ShouldContain("Changes made:");
        list.GetProperty("license").GetString().ShouldBe("CC BY 4.0");
        resource.GetProperty("dogs").EnumerateArray().SelectMany(source => source.GetProperty("fields").EnumerateArray())
            .Select(field => field.GetString()).Order().ShouldBe(["coat", "lifeExpectancyYears", "name", "size"]);
        BreedAssertions.ShouldBeSourced(resource.GetProperty("cats"), "cat");
        resource.GetProperty("meaning").GetString()!.ShouldContain("not necessarily long hair");
    }

    [Fact]
    public async Task INV_7_the_server_offers_what_the_specification_names()
    {
        var cancellation = TestContext.Current.CancellationToken;
        var tools = await server.Client.ListToolsAsync(cancellationToken: cancellation);
        tools.Select(tool => tool.Name).Order().ShouldBe(["compare_breeds", "filter_breeds", "get_breed", "search_breeds"]);
        foreach (var hints in tools.Select(tool => tool.ProtocolTool.Annotations.ShouldNotBeNull()))
        {
            hints.ReadOnlyHint.ShouldBe(true);
            hints.DestructiveHint.ShouldBe(false);
            hints.IdempotentHint.ShouldBe(true);
            hints.OpenWorldHint.ShouldBe(false);
        }

        (await server.Client.ListPromptsAsync(cancellationToken: cancellation)).Select(prompt => prompt.Name).Order()
            .ShouldBe(["choose_breed", "compare_breeds_report"]);
        (await server.Client.ListResourcesAsync(cancellationToken: cancellation)).Select(resource => resource.Uri).Order()
            .ShouldBe(["breeds://cats", "breeds://dogs", "breeds://sources"]);
        (await server.Client.ListResourceTemplatesAsync(cancellationToken: cancellation)).Select(template => template.UriTemplate)
            .ShouldBe(["breeds://breed/{id}"]);
        server.Client.ServerInstructions.ShouldNotBeNull().ShouldContain("never from memory");
    }

    [Theory]
    [InlineData("get_breed")]
    [InlineData("filter_breeds")]
    [InlineData("compare_breeds")]
    public async Task INV_9_the_description_says_what_long_and_null_mean(string tool)
    {
        var tools = await server.Client.ListToolsAsync(cancellationToken: TestContext.Current.CancellationToken);

        var description = tools.Single(offered => offered.Name == tool).Description;
        description.ShouldContain("not necessarily long hair");
        description.ShouldContain("size null means that the breed comes in several sizes");
        description.ShouldContain("null means no data");
    }

    [Fact]
    public async Task A_refusal_says_what_to_do()
    {
        (await server.RefusalAsync("get_breed", new() { ["id"] = "dog-unicorn" }))
            .ShouldBe("id is not the id of a breed. Call search_breeds to find it by name.");
        (await server.RefusalAsync("get_breed", [])).ShouldBe("id is required.");
        (await server.RefusalAsync("search_breeds", new() { ["query"] = "?!" })).ShouldBe("query has to hold a letter or a digit.");
        (await server.RefusalAsync("search_breeds", new() { ["query"] = new string('a', 101) }))
            .ShouldBe("query may have at most 100 characters.");
        (await server.RefusalAsync("search_breeds", new() { ["query"] = "pug", ["species"] = "bird" }))
            .ShouldBe("species has to be one of: dog, cat, any.");
    }

    [Fact]
    public async Task A_breed_that_does_not_exist_is_no_resource()
    {
        var failure = await Should.ThrowAsync<McpProtocolException>(() => server.ReadAsync("breeds://breed/dog-unicorn"));

        failure.Message.ShouldContain("There is no breed with this id.");
    }

    [Fact]
    public async Task INV_8_the_data_file_is_the_same_after_every_tool_was_called()
    {
        var before = await File.ReadAllBytesAsync(BreedFileTests.BundledPath, TestContext.Current.CancellationToken);

        await server.CallAsync("search_breeds", new() { ["query"] = "pug" });
        await server.CallAsync("get_breed", new() { ["id"] = "dog-pug" });

        (await File.ReadAllBytesAsync(BreedFileTests.BundledPath, TestContext.Current.CancellationToken)).ShouldBe(before);
    }
}
