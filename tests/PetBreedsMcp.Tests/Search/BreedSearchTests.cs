using PetBreedsMcp.Data;
using PetBreedsMcp.Search;
using PetBreedsMcp.Tests.Data;

namespace PetBreedsMcp.Tests.Search;

/// <summary>The levels of SPEC A7.1, on the accepted list and on lists made for one rule.</summary>
public sealed class BreedSearchTests
{
    private static readonly BreedList Accepted = BreedFile.Load(BreedFileTests.BundledPath);

    [Theory]
    [InlineData("Beagle", "dog-beagle")]
    [InlineData("  bEAGLE! ", "dog-beagle")]
    [InlineData("beagel", "dog-beagle")]
    [InlineData("bigl", "dog-beagle")]
    [InlineData("sarpl", "dog-sarplaninac")]
    [InlineData("ŠARPL", "dog-sarplaninac")]
    [InlineData("mainecoon", "cat-maine-coon")]
    [InlineData("retriever lab", "dog-labrador-retriever")]
    [InlineData("labrodor", "dog-labrador-retriever")]
    [InlineData("german shepard", "dog-german-shepherd-dog")]
    [InlineData("dachsund", "dog-dachshund")]
    public void A_query_finds_its_breed_first(string query, string id)
    {
        Find(query)[0].ShouldBe(id);
    }

    [Theory]
    [InlineData("bigl")]
    [InlineData("beagel")]
    public void A_misspelt_name_finds_that_breed_alone(string query)
    {
        Find(query).ShouldBe(["dog-beagle"]);
    }

    [Theory]
    [InlineData("unicorn")]
    [InlineData("\u0431\u0438\u0433\u043b\u044c")] // a word in Cyrillic
    public void A_name_like_no_breed_finds_nothing(string query)
    {
        BreedSearch.HasWords(query).ShouldBeTrue();
        Find(query).ShouldBeEmpty();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("?!-")]
    [InlineData("\u0301")]
    public void A_query_without_a_letter_or_a_digit_has_no_words(string query)
    {
        BreedSearch.HasWords(query).ShouldBeFalse();
        Find(query).ShouldBeEmpty();
    }

    [Fact]
    public void Text_that_is_no_valid_Unicode_is_no_failure()
    {
        Find("beag\ud800")[0].ShouldBe("dog-beagle");
    }

    [Fact]
    public void The_levels_come_in_their_order_and_names_within_a_level()
    {
        // For "corgi": the beginning of the name, of another word, one edit away, the same consonants.
        Find("corgi", "Creagey", "Welsh Corgi", "Corga", "Corgi Zeta", "Corgi Alfa", "Aby Corgi")
            .ShouldBe(["Corgi Alfa", "Corgi Zeta", "Aby Corgi", "Welsh Corgi", "Corga", "Creagey"]);
    }

    [Fact]
    public void Fewer_edits_come_first()
    {
        Find("labrador", "Lebrodor", "Zz Labrodor").ShouldBe(["Zz Labrodor", "Lebrodor"]);
    }

    [Theory]
    [InlineData("pog", "Pug", false)] // 3 letters: no edit
    [InlineData("puug", "Pugg", true)] // 4 letters: one
    [InlineData("poodel", "Poodla", true)] // 6 letters: one
    [InlineData("abcdxy", "Abcdef", false)] // 6 letters: not two
    [InlineData("abcdexy", "Abcdefg", true)] // 7 letters: two
    [InlineData("abcdxyz", "Abcdefg", false)] // 7 letters: not three
    public void The_edits_allowed_grow_with_the_word(string query, string name, bool found)
    {
        Find(query, name).Count.ShouldBe(found ? 1 : 0);
    }

    [Theory]
    [InlineData("bigl", "Beagle", true)]
    [InlineData("bygl", "Beagle", true)] // y counts as a vowel
    [InlineData("oigl", "Eagle", false)] // the first letter has to be the same
    [InlineData("bgl", "Beagle", false)] // under 4 letters
    [InlineData("bigl dog", "Beagle Dog", false)] // one word under 4 letters is enough
    [InlineData("bigl hund", "Beagle Hound", true)]
    public void The_consonants_match_only_whole_queries_of_longer_words(string query, string name, bool found)
    {
        Find(query, name).Count.ShouldBe(found ? 1 : 0);
    }

    [Fact]
    public void A_misspelt_beginning_of_a_longer_word_is_enough()
    {
        Find("labro", "Labrador").ShouldBe(["Labrador"]);
    }

    [Theory]
    [InlineData("epi", "Big \u00c9pi")]
    [InlineData("\u00e9pi", "Big Epi")]
    public void An_accent_does_not_split_a_word(string query, string name)
    {
        // Three letters allow no edit, and the word is not the first, so only the whole word matches.
        Find(query, name).ShouldBe([name]);
    }

    [Fact]
    public void Every_word_of_the_query_has_to_match()
    {
        Find("beagle terrier", "Beagle", "Fox Terrier").ShouldBeEmpty();
    }

    private static List<string> Find(string query) =>
        [.. BreedSearch.Find([.. Accepted.Dogs, .. Accepted.Cats], query).Select(breed => breed.Id)];

    private static List<string> Find(string query, params string[] names) =>
        [.. BreedSearch.Find(names.Select(name => new Cat($"cat-{name}", name, Coat.Short)), query).Select(breed => breed.Name)];
}
