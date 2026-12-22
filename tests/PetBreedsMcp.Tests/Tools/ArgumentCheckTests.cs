using System.Text.Json;
using PetBreedsMcp.Tools;

namespace PetBreedsMcp.Tests.Tools;

public sealed class ArgumentCheckTests
{
    private static readonly JsonElement Schema = JsonElement.Parse("""
        {"type":"object",
         "properties":{
           "query":{"type":"string","minLength":1,"maxLength":3},
           "species":{"type":"string","default":"any","enum":["dog","cat","any"]},
           "years":{"type":"number"}},
         "required":["query"]}
        """);

    [Theory]
    [InlineData("""{"query":"abc"}""")]
    [InlineData("""{"query":"abc","species":"dog","years":14.5}""")]
    [InlineData("""{"query":"\ud83d\udc36\ud83d\udc36\ud83d\udc36"}""")] // three characters of two units each
    public void Good_arguments_pass(string arguments)
    {
        Problem(arguments).ShouldBeNull();
    }

    [Theory]
    [InlineData("{}", "query is required.")]
    [InlineData("""{"query":null}""", "query has to be a string.")]
    [InlineData("""{"query":5}""", "query has to be a string.")]
    [InlineData("""{"query":["a"]}""", "query has to be a string.")]
    [InlineData("""{"query":"abcd"}""", "query may have at most 3 characters.")]
    [InlineData("""{"query":"a","species":"bird"}""", "species has to be one of: dog, cat, any.")]
    [InlineData("""{"query":"a","species":"Dog"}""", "species has to be one of: dog, cat, any.")]
    [InlineData("""{"query":"a","years":"14"}""", "years has to be a number.")]
    [InlineData("""{"query":"a","years":true}""", "years has to be a number.")]
    [InlineData("""{"query":"a","yeers":14}""", "There is no parameter 'yeers'. The parameters are: query, species, years.")]
    public void SEC_INPUT_1_a_bad_argument_is_named(string arguments, string problem)
    {
        Problem(arguments).ShouldBe(problem);
    }

    [Fact]
    public void No_arguments_at_all_are_like_none_given()
    {
        ArgumentCheck.Problem(Schema, null).ShouldBe("query is required.");
    }

    private static string? Problem(string arguments) =>
        ArgumentCheck.Problem(Schema, JsonElement.Parse(arguments).EnumerateObject().ToDictionary(p => p.Name, p => p.Value));
}
