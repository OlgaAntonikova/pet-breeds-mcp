namespace PetBreedsMcp.Server;

/// <summary>The command line: nothing, or <c>--data &lt;path&gt;</c> (SPEC B4).</summary>
/// <param name="DataPath">The full path of the breed file.</param>
/// <param name="DataLabel">What the log calls it, without its folder.</param>
internal sealed record ServerArguments(string DataPath, string DataLabel)
{
    private const string DataOption = "--data";

    private static readonly string Bundled = Path.Combine("data", "breeds.json");

    /// <exception cref="StartupException">The arguments are not understood.</exception>
    public static ServerArguments Parse(string[] arguments) => arguments switch
    {
        [] => new(Resolve(Bundled), "bundled"),
        [DataOption, var path] when Path.GetFileName(path).Length > 0 => new(Resolve(path), Path.GetFileName(path)),
        _ => throw new StartupException($"The arguments were not understood. Allowed: nothing, or {DataOption} <path>"),
    };

    // From the folder of the program: the working directory is chosen by the client.
    private static string Resolve(string path) => Path.GetFullPath(path, AppContext.BaseDirectory);
}
