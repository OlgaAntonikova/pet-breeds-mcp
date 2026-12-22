using System.Security.Cryptography;
using System.Text;
using PetBreedsMcp.Data;
using PetBreedsMcp.Server;

namespace PetBreedsMcp.Tests.Data;

public sealed class BreedFileTests : IDisposable
{
    private const string Pug = """{"id":"dog-pug","name":"Pug","size":"small","lifeExpectancyYears":11.6,"coat":"short"}""";
    private const string Thai = """{"id":"cat-thai","name":"Thai","coat":"short"}""";

    private readonly DirectoryInfo folder = Directory.CreateTempSubdirectory("pet-breeds-");

    public static string BundledPath { get; } = Path.Combine(AppContext.BaseDirectory, "data", "breeds.json");

    public void Dispose() => folder.Delete(recursive: true);

    [Fact]
    public void INV_2_the_bundled_file_is_the_accepted_one_of_SPEC_A4()
    {
        Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(BundledPath)))
            .ShouldBe("7518e01d0a78eafe517828194b3ae87288e7d8934b7974015951bf8b0c5329e0");

        var breeds = BreedFile.Load(BundledPath);
        breeds.Dogs.Count.ShouldBe(165);
        breeds.Cats.Count.ShouldBe(50);
        breeds.Dogs.Count(dog => dog.LifeExpectancyYears is null).ShouldBe(21);
        breeds.Dogs.Where(dog => dog.Size is null).Select(dog => dog.Id).ShouldBe(["dog-poodle"]);
    }

    [Fact]
    public void A_good_file_is_read_with_its_missing_values_and_its_limits()
    {
        var breeds = Load("""
            {"dogs":[
              {"id":"dog-poodle","name":"Poodle","size":null,"lifeExpectancyYears":4,"coat":"long"},
              {"id":"dog-tornjak-2","name":"Šarplaninac","size":"large","lifeExpectancyYears":null,"coat":"long"},
              {"id":"dog-b","name":"B","size":"medium","lifeExpectancyYears":20,"coat":"short"}],
             "cats":[{"id":"cat-thai","name":"Thai","coat":"short"}]}
            """);

        breeds.Dogs.ShouldBe([
            new Dog("dog-poodle", "Poodle", null, 4m, Coat.Long),
            new Dog("dog-tornjak-2", "Šarplaninac", BreedSize.Large, null, Coat.Long),
            new Dog("dog-b", "B", BreedSize.Medium, 20m, Coat.Short)]);
        breeds.Cats.ShouldBe([new Cat("cat-thai", "Thai", Coat.Short)]);
        breeds.Find("cat-thai").ShouldBe(breeds.Cats[0]);
        breeds.Find("dog-b").ShouldBe(breeds.Dogs[2]);
        breeds.Find("dog-B").ShouldBeNull();
    }

    public static TheoryData<string, string> BadFiles => new()
    {
        // The file as a whole.
        { "", "is not valid JSON" },
        { """{"dogs":[""", "is not valid JSON" },
        { "[]", "exactly the lists dogs and cats" },
        { "null", "exactly the lists dogs and cats" },
        { $$"""{"dogs":[{{Pug}}]}""", "exactly the lists dogs and cats" },
        { $$"""{"version":2,"dogs":[{{Pug}}],"cats":[{{Thai}}]}""", "exactly the lists dogs and cats" },
        { $$"""{"dogs":[{{Pug}}],"dogs":[{{Pug}}],"cats":[{{Thai}}]}""", "exactly the lists dogs and cats" },
        { $$"""{"dogs":{},"cats":[{{Thai}}]}""", "dogs: is not a list" },
        { $$"""{"dogs":[],"cats":[{{Thai}}]}""", "dogs: holds no breed" },
        { $$"""{"dogs":[{{Pug}}],"cats":[]}""", "cats: holds no breed" },
        { $$"""{"dogs":["Pug"],"cats":[{{Thai}}]}""", "dogs 1: is not a breed" },

        // The fields.
        { Dogs(Pug.Replace(",\"coat\":\"short\"", "")), "dogs 1 (dog-pug): does not have exactly the fields id, name, size, lifeExpectancyYears, coat" },
        { Dogs(Pug.Replace("{", "{\"origin\":\"China\",")), "dogs 1 (dog-pug): does not have exactly the fields" },
        { Dogs(Pug.Replace("{", "{\"coat\":\"long\",")), "dogs 1 (dog-pug): does not have exactly the fields" },
        { Cats(Thai.Replace("{", "{\"size\":\"small\",")), "cats 1 (cat-thai): does not have exactly the fields id, name, coat" },

        // The values.
        { Dogs(Pug.Replace("dog-pug", "cat-pug")), "has a wrong id" },
        { Dogs(Pug.Replace("dog-pug", "dog-Pug")), "has a wrong id" },
        { Dogs(Pug.Replace("dog-pug", "dog--pug")), "has a wrong id" },
        { Dogs(Pug.Replace("dog-pug", "dog-pug\\n")), "has a wrong id" },
        { Dogs(Pug.Replace("\"dog-pug\"", "7")), "dogs 1: has a wrong id" },
        { Dogs(Pug.Replace("\"Pug\"", "\"\"")), "has no proper name" },
        { Dogs(Pug.Replace("\"Pug\"", "\"Pug \"")), "has no proper name" },
        { Dogs(Pug.Replace("\"Pug\"", "null")), "has no proper name" },
        { Dogs(Pug.Replace("\"small\"", "\"giant\"")), "has an unknown size" },
        { Dogs(Pug.Replace("\"small\"", "\"Small\"")), "has an unknown size" },
        { Dogs(Pug.Replace("\"small\"", "1")), "has an unknown size" },
        { Dogs(Pug.Replace("11.6", "3.9")), "has a life expectancy that is not a number from 4 to 20" },
        { Dogs(Pug.Replace("11.6", "20.1")), "has a life expectancy that is not a number from 4 to 20" },
        { Dogs(Pug.Replace("11.6", "1e400")), "has a life expectancy that is not a number from 4 to 20" },
        { Dogs(Pug.Replace("11.6", "\"12\"")), "has a life expectancy that is not a number from 4 to 20" },
        { Dogs(Pug.Replace("11.6", "null").Replace("\"small\"", "null")), "has neither a size nor a life expectancy" },
        { Dogs(Pug.Replace("\"short\"", "\"wiry\"")), "has an unknown coat" },
        { Dogs(Pug.Replace("\"short\"", "null")), "has an unknown coat" },
        { Cats(Thai.Replace("\"short\"", "\"wiry\"")), "cats 1 (cat-thai): has an unknown coat" },

        // Text that is no valid Unicode; the parser of .NET lets it through until it is read.
        { Dogs(Pug.Replace("\"Pug\"", "\"\\ud800\"")), "dogs 1 (dog-pug): has no proper name" },
        { Dogs(Pug.Replace("dog-pug", "\\ud800")), "dogs 1: has a wrong id" },
        { Dogs(Pug.Replace("\"coat\"", "\"\\ud800\"")), "dogs 1 (dog-pug): does not have exactly the fields" },
        { Dogs(Pug.Replace("{", "{\"\\ud800\":1,")), "dogs 1 (dog-pug): does not have exactly the fields" },
        { $$"""{"\ud800":1,"dogs":[{{Pug}}],"cats":[{{Thai}}]}""", "exactly the lists dogs and cats" },

        // Twice in a list.
        { Dogs($"{Pug},{Pug.Replace("\"Pug\"", "\"Mops\"")}"), "dogs: the id dog-pug is there twice" },
        { Dogs($"{Pug},{Pug.Replace("dog-pug", "dog-x").Replace("\"Pug\"", "\"PUG\"")}"), "dogs: the name PUG is there twice" },
        { Cats($"{Thai},{Thai.Replace("\"Thai\"", "\"Siam\"")}"), "cats: the id cat-thai is there twice" },
    };

    [Theory]
    [MemberData(nameof(BadFiles))]
    public void INV_3_a_bad_file_is_refused_with_what_is_wrong(string content, string problem)
    {
        var refusal = Should.Throw<StartupException>(() => Load(content));

        refusal.Message.ShouldContain(problem);
        refusal.Message.ShouldContain("breeds.json");
        refusal.Message.ShouldNotContain(folder.Name);
    }

    [Fact]
    public void A_file_in_another_encoding_is_refused_with_the_breed_it_shows_in()
    {
        // The byte that Windows-1250 has for the first letter of the Sarplaninac.
        var path = Path.Combine(folder.FullName, "breeds.json");
        File.WriteAllBytes(path, Encoding.Latin1.GetBytes(Dogs(Pug.Replace("\"Pug\"", "\"\u008aarplaninac\"") + "," + Pug.Replace("small", "giant"))));

        var refusal = Should.Throw<StartupException>(() => BreedFile.Load(path));

        refusal.Message.ShouldContain("dogs 1 (dog-pug): has no proper name");
        refusal.Message.ShouldContain("dogs 2 (dog-pug): has an unknown size");
    }

    [Fact]
    public void Every_problem_is_reported_up_to_20()
    {
        var bad = string.Join(',', Enumerable.Range(1, 25).Select(number =>
            $$"""{"id":"dog-{{number}}","name":"N{{number}}","size":"giant","lifeExpectancyYears":10,"coat":"short"}"""));

        var refusal = Should.Throw<StartupException>(() => Load(Dogs(bad)));

        refusal.Message.ShouldContain("dogs 1 (dog-1)");
        refusal.Message.ShouldContain("dogs 20 (dog-20)");
        refusal.Message.ShouldNotContain("dogs 21");
        refusal.Message.ShouldContain("and 5 more");
    }

    [Fact]
    public void A_file_that_is_not_there_is_named_without_its_folder()
    {
        var refusal = Should.Throw<StartupException>(() => BreedFile.Load(Path.Combine(folder.FullName, "none.json")));

        refusal.Message.ShouldContain("none.json");
        refusal.Message.ShouldContain("cannot be read");
        refusal.Message.ShouldNotContain(folder.Name);
    }

    [Theory]
    [InlineData(5_000_000, "is not valid JSON")]
    [InlineData(5_000_001, "is larger than 5000000 bytes")]
    public void REL_PERF_2_a_file_over_the_limit_is_refused_unread(int bytes, string problem)
    {
        Should.Throw<StartupException>(() => Load(new string(' ', bytes))).Message.ShouldContain(problem);
    }

    private static string Dogs(string dogs) => $$"""{"dogs":[{{dogs}}],"cats":[{{Thai}}]}""";

    private static string Cats(string cats) => $$"""{"dogs":[{{Pug}}],"cats":[{{cats}}]}""";

    private BreedList Load(string content)
    {
        var path = Path.Combine(folder.FullName, "breeds.json");
        File.WriteAllText(path, content, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
        return BreedFile.Load(path);
    }
}
