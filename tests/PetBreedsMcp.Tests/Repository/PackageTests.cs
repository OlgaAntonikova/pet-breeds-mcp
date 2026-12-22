using System.Text.Json;
using System.Xml.Linq;

namespace PetBreedsMcp.Tests.Repository;

public sealed class PackageTests
{
    private static readonly string Project = Path.Combine(RepositoryRoot.FullPath, "src", "PetBreedsMcp");

    [Fact]
    public void The_manifest_of_the_package_names_the_package_and_the_version_that_is_built()
    {
        var project = XDocument.Load(Path.Combine(Project, "PetBreedsMcp.csproj"));
        var id = project.Descendants("PackageId").Single().Value;
        var version = project.Descendants("Version").Single().Value;
        using var manifest = JsonDocument.Parse(File.ReadAllText(Path.Combine(Project, ".mcp", "server.json")));
        var package = manifest.RootElement.GetProperty("packages").EnumerateArray().ShouldHaveSingleItem();

        package.GetProperty("identifier").GetString().ShouldBe(id);
        package.GetProperty("version").GetString().ShouldBe(version);
        manifest.RootElement.GetProperty("version").GetString().ShouldBe(version);
    }
}
