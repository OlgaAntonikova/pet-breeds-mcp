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
           "years":{"type":"number"},
           "size":{"type":["string","null"],"default":null,"enum":["small","large"]},
           "least":{"type":["number","null"],"default":null,"minimum":0,"maximum":30},
           "ids":{"type":"array","items":{"type":"string"},"minItems":2,"maxItems":3}},
         "required":["query"]}
        """);

    [Theory]
    [InlineData("""{"query":"abc"}""")]
    [InlineData("""{"query":"abc","species":"dog","years":14.5}""")]
    [InlineData("""{"query":"\ud83d\udc36\ud83d\udc36\ud83d\udc36"}""")] // three characters of two units each
    [InlineData("""{"query":"a","size":"large","least":0,"ids":["a","b"]}""")]
    [InlineData("""{"query":"a","size":null,"least":30,"ids":["a","b","c"]}""")]
    [InlineData("""{"query":"a","least":null}""")]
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
    [InlineData("""{"query":"a","yeers":14}""", "There is no parameter 'yeers'. The parameters are: query, species, years, size, least, ids.")]
    [InlineData("""{"query":"a","size":"giant"}""", "size has to be one of: small, large.")]
    [InlineData("""{"query":"a","size":1}""", "size has to be a string.")]
    [InlineData("""{"query":"a","species":null}""", "species has to be a string.")]
    [InlineData("""{"query":"a","least":-0.1}""", "least has to be from 0 to 30.")]
    [InlineData("""{"query":"a","least":30.1}""", "least has to be from 0 to 30.")]
    [InlineData("""{"query":"a","least":1e400}""", "least has to be from 0 to 30.")]
    [InlineData("""{"query":"a","least":"14"}""", "least has to be a number.")]
    [InlineData("""{"query":"a","ids":["a"]}""", "ids has to hold 2 to 3 values.")]
    [InlineData("""{"query":"a","ids":["a","b","c","d"]}""", "ids has to hold 2 to 3 values.")]
    [InlineData("""{"query":"a","ids":["a",null]}""", "Every value of ids has to be a string.")]
    [InlineData("""{"query":"a","ids":"a, b"}""", "ids has to be a list.")]
    public void SEC_INPUT_1_a_bad_argument_is_named(string arguments, string problem)
    {
        Problem(arguments).ShouldBe(problem);
    }

    [Fact]
    public void No_arguments_at_all_are_like_none_given()
    {
        ArgumentCheck.Problem(Schema, null).ShouldBe("query is required.");
    }

    [Fact]
    public void REL_PERF_2_a_long_name_is_cut_in_the_message()
    {
        Problem($$"""{"{{new string('x', 101)}}":1}""").ShouldNotBeNull().ShouldStartWith($"There is no parameter '{new string('x', 100)}...'.");
        ArgumentCheck.Repeated(new string('x', 100)).ShouldBe(new string('x', 100));
        ArgumentCheck.Repeated(new string('x', 99) + "\ud83d\udc36y").ShouldBe(new string('x', 99) + "\ud83d\udc36...");
    }

    private static string? Problem(string arguments) =>
        ArgumentCheck.Problem(Schema, JsonElement.Parse(arguments).EnumerateObject().ToDictionary(p => p.Name, p => p.Value));
}
