namespace PetBreedsMcp.Tests.Repository;

/// <summary>Finds the checkout the tests run from.</summary>
internal static class RepositoryRoot
{
    private const string SolutionFileName = "PetBreedsMcp.slnx";

    public static string FullPath { get; } = Find();

    private static string Find()
    {
        for (var folder = new DirectoryInfo(AppContext.BaseDirectory); folder is not null; folder = folder.Parent)
        {
            if (File.Exists(Path.Combine(folder.FullName, SolutionFileName)))
            {
                return folder.FullName;
            }
        }

        throw new InvalidOperationException($"{SolutionFileName} was not found above {AppContext.BaseDirectory}");
    }
}
