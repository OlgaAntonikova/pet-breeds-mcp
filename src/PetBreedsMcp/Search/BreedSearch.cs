using System.Globalization;
using System.Text;
using PetBreedsMcp.Data;

namespace PetBreedsMcp.Search;

/// <summary>Finds breeds by a name that may be incomplete or misspelt (SPEC A7.1).</summary>
internal static class BreedSearch
{
    private const int NameBegins = 1;
    private const int WordsBegin = 2;
    private const int WordsMisspelt = 3;
    private const int ConsonantsMatch = 4;

    private const int MinLettersForOneEdit = 4;
    private const int MinLettersForTwoEdits = 7;
    private const int MinLettersForConsonants = 4;

    private const string Vowels = "aeiouy";

    /// <summary>Whether there is anything to look for: a letter or a digit.</summary>
    public static bool HasWords(string query) => Words(query).Length > 0;

    /// <summary>Every breed that matches, the best first.</summary>
    public static IReadOnlyList<Breed> Find(IEnumerable<Breed> breeds, string query)
    {
        var wanted = Words(query);
        if (wanted.Length == 0)
        {
            return [];
        }

        return [.. breeds
            .Select(breed => (Breed: breed, Name: Words(breed.Name)))
            .Select(entry => (entry.Breed, SortName: SortName(entry.Name), Match: Match(wanted, entry.Name)))
            .Where(entry => entry.Match is not null)
            .OrderBy(entry => entry.Match!.Value.Level)
            .ThenBy(entry => entry.Match!.Value.Edits)
            .ThenBy(entry => entry.SortName, StringComparer.Ordinal)
            .ThenBy(entry => entry.Breed.Id, StringComparer.Ordinal)
            .Select(entry => entry.Breed)];
    }

    /// <summary>What to order names by: Š comes with S and a small letter with its capital.</summary>
    public static string SortName(string name) => SortName(Words(name));

    private static string SortName(string[] words) => string.Join(' ', words);

    private static (int Level, int Edits)? Match(string[] wanted, string[] name)
    {
        if (string.Concat(name).StartsWith(string.Concat(wanted), StringComparison.Ordinal))
        {
            return (NameBegins, 0);
        }

        if (wanted.All(part => name.Any(word => word.StartsWith(part, StringComparison.Ordinal))))
        {
            return (WordsBegin, 0);
        }

        var edits = wanted.Select(part => (Needed: name.Min(word => EditsToBeginning(part, word)), Allowed: AllowedEdits(part))).ToList();
        if (edits.All(part => part.Needed <= part.Allowed))
        {
            return (WordsMisspelt, edits.Sum(part => part.Needed));
        }

        if (wanted.All(part => part.Length >= MinLettersForConsonants && name.Any(word => Consonants(word) == Consonants(part))))
        {
            return (ConsonantsMatch, 0);
        }

        return null;
    }

    private static int AllowedEdits(string word) => word.Length switch
    {
        >= MinLettersForTwoEdits => 2,
        >= MinLettersForOneEdit => 1,
        _ => 0,
    };

    /// <summary>The Levenshtein distance from the text to the beginning of the word that is nearest to it.</summary>
    private static int EditsToBeginning(string text, string word)
    {
        // Row i holds the distances from the first i letters of the text to each beginning of the word.
        var previous = Enumerable.Range(0, word.Length + 1).ToArray();
        for (var i = 1; i <= text.Length; i++)
        {
            var current = new int[word.Length + 1];
            current[0] = i;
            for (var j = 1; j <= word.Length; j++)
            {
                var replaced = previous[j - 1] + (text[i - 1] == word[j - 1] ? 0 : 1);
                current[j] = Math.Min(replaced, Math.Min(previous[j], current[j - 1]) + 1);
            }

            previous = current;
        }

        return previous.Min();
    }

    /// <summary>The first letter and the consonants after it.</summary>
    private static string Consonants(string word) =>
        word[0] + string.Concat(word.Skip(1).Where(letter => !Vowels.Contains(letter, StringComparison.Ordinal)));

    /// <summary>The words in small letters without their accents: `Šarplaninac` is `sarplaninac`.</summary>
    private static string[] Words(string text)
    {
        var folded = new StringBuilder();

        // By runes: a broken surrogate becomes U+FFFD here, while Normalize would throw at it.
        foreach (var rune in string.Concat(text.EnumerateRunes()).Normalize(NormalizationForm.FormKD).EnumerateRunes())
        {
            if (Rune.GetUnicodeCategory(rune) == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            folded.Append(Rune.IsLetterOrDigit(rune) ? Rune.ToLowerInvariant(rune).ToString() : " ");
        }

        return folded.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries);
    }
}
