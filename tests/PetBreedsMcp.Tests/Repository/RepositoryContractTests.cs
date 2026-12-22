namespace PetBreedsMcp.Tests.Repository;

public sealed class RepositoryContractTests
{
    private static readonly string[] Projects = ["src/PetBreedsMcp", "tests/PetBreedsMcp.Tests"];

    [Fact]
    public void INV_10_no_forbidden_package_is_in_the_restored_graphs()
    {
        foreach (var project in Projects)
        {
            var assets = Path.Combine(RepositoryRoot.FullPath, project, "obj", "project.assets.json");
            RepositoryContract.ForbiddenPackages(File.ReadAllText(assets)).ShouldBeEmpty(project);
        }
    }

    [Fact]
    public void The_server_never_names_the_console()
    {
        var generated = $"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}";
        var sources = Directory.GetFiles(Path.Combine(RepositoryRoot.FullPath, "src"), "*.cs", SearchOption.AllDirectories)
            .Where(file => !file.Contains(generated, StringComparison.Ordinal))
            .ToList();

        sources.ShouldNotBeEmpty();
        foreach (var source in sources)
        {
            RepositoryContract.ConsoleUses(File.ReadAllText(source)).ShouldBeEmpty(source);
        }
    }

    [Theory]
    [InlineData("FluentAssertions")]
    [InlineData("Moq")]
    [InlineData("Newtonsoft.Json")]
    [InlineData("newtonsoft.json")]
    [InlineData("Microsoft.NET.Test.Sdk")]
    [InlineData("xunit.runner.visualstudio")]
    [InlineData("ModelContextProtocol.AspNetCore")]
    [InlineData("FuzzySharp")]
    [InlineData("Fastenshtein")]
    [InlineData("F23.StringSimilarity")]
    public void A_forbidden_package_is_reported(string package)
    {
        var assets = $$"""{ "libraries": { "ModelContextProtocol/2.5.0": {}, "{{package}}/1.0.0": {} } }""";

        RepositoryContract.ForbiddenPackages(assets).ShouldBe([package]);
    }

    [Theory]
    [InlineData("Console.WriteLine(x);")]
    [InlineData("System.Console.Out.Write(x);")]
    [InlineData("using static System.Console;")]
    [InlineData("using Terminal = System.Console;")]
    public void A_use_of_the_console_is_reported(string line)
    {
        RepositoryContract.ConsoleUses(line).ShouldBe([line]);
    }

    [Theory]
    [InlineData("logging.AddSimpleConsole(options => { });")]
    [InlineData("services.Configure<ConsoleLoggerOptions>(options => { });")]
    public void A_name_that_only_contains_console_is_not_reported(string line)
    {
        RepositoryContract.ConsoleUses(line).ShouldBeEmpty();
    }
}
