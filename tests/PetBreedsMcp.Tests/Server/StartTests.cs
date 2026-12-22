using PetBreedsMcp.Tests.Data;

namespace PetBreedsMcp.Tests.Server;

/// <summary>Starts that fail, and starts with another file (SPEC B4).</summary>
public sealed class StartTests : IDisposable
{
    private const string Initialize =
        """{"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2025-06-18","capabilities":{},"clientInfo":{"name":"test","version":"1"}}}""";

    private const string SmallFile = """
        {"dogs":[{"id":"dog-pug","name":"Pug","size":"small","lifeExpectancyYears":11.6,"coat":"short"}],
         "cats":[{"id":"cat-thai","name":"Thai","coat":"short"}]}
        """;

    private readonly DirectoryInfo folder = Directory.CreateTempSubdirectory("pet-breeds-");

    public void Dispose() => folder.Delete(recursive: true);

    [Theory]
    [MemberData(nameof(BreedFileTests.BadFiles), MemberType = typeof(BreedFileTests))]
    public async Task INV_1_and_INV_3_a_bad_file_ends_the_start_with_code_1_its_message_and_an_empty_output(string content, string problem)
    {
        var run = await StartAsync("--data", await WriteAsync(content));

        run.ExitCode.ShouldBe(1);
        run.Output.ShouldBeEmpty();
        var line = run.Errors.Split('\n').Single(line => line.Contains("Z crit: "));
        line.ShouldContain("The server cannot start.");
        line.ShouldContain(problem);
        run.Errors.ShouldNotContain(folder.Name);
    }

    [Theory]
    [InlineData("--data")]
    [InlineData("--data", "")]
    [InlineData("--data", "folder/")]
    [InlineData("breeds.json")]
    [InlineData("--data", "a", "b")]
    public async Task Arguments_that_are_not_understood_end_the_start(params string[] arguments)
    {
        var run = await StartAsync(arguments);

        run.ExitCode.ShouldBe(1);
        run.Output.ShouldBeEmpty();
        run.Errors.ShouldContain("Allowed: nothing, or --data <path>");
    }

    [Fact]
    public async Task Another_file_is_read_and_named_without_its_folder()
    {
        var run = await StartAsync("--data", await WriteAsync(SmallFile));

        run.ExitCode.ShouldBe(0, run.Errors);
        run.Errors.ShouldContain("Loaded the breed file (my-breeds.json): 1 dogs, 1 cats");
        run.Errors.ShouldNotContain(folder.Name);
    }

    [Fact]
    public async Task A_relative_path_is_taken_from_the_folder_of_the_program()
    {
        var run = await StartAsync("--data", "data/breeds.json");

        run.ExitCode.ShouldBe(0, run.Errors);
        run.Errors.ShouldContain("(breeds.json): 165 dogs, 50 cats");
    }

    private static Task<ServerRun> StartAsync(params string[] arguments) =>
        ServerProcess.ExchangeAsync([Initialize], answers: 1, TestContext.Current.CancellationToken, arguments);

    private async Task<string> WriteAsync(string content)
    {
        var path = Path.Combine(folder.FullName, "my-breeds.json");
        await File.WriteAllTextAsync(path, content, TestContext.Current.CancellationToken);
        return path;
    }
}
