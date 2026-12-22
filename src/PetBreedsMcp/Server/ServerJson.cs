using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Unicode;
using ModelContextProtocol;

namespace PetBreedsMcp.Server;

/// <summary>How the values of the tools and the resources are written.</summary>
internal static class ServerJson
{
    public static JsonSerializerOptions Options { get; } = Create();

    private static JsonSerializerOptions Create()
    {
        var options = new JsonSerializerOptions(McpJsonUtilities.DefaultOptions)
        {
            // The options of the SDK leave null out, and here null says something (SPEC A4, INV-4).
            DefaultIgnoreCondition = JsonIgnoreCondition.Never,
            // Šarplaninac is written as it is and not as \u0160arplaninac.
            Encoder = JavaScriptEncoder.Create(UnicodeRanges.All),
        };
        options.MakeReadOnly();
        return options;
    }
}
