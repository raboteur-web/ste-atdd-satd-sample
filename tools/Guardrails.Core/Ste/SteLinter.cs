using System.Text.RegularExpressions;
using Guardrails.Core.Gherkin;

namespace Guardrails.Core.Ste;

// Checks the rules of Simplified Technical English that a program can check.
// The other rules (one meaning per word, a clear topic per sentence) stay with the human review.
public sealed partial class SteLinter(SteDictionary dictionary)
{
    private static readonly HashSet<string> BeVerbs = ["am", "is", "are", "was", "were", "be", "been", "being"];

    private static readonly HashSet<string> AdverbsBetween = ["not", "also", "always", "never", "then", "now", "still", "only"];

    public IReadOnlyList<Finding> Lint(FeatureFile feature)
    {
        var findings = new List<Finding>();
        var file = Reporting.RelativePath(feature.Path);

        foreach (var line in feature.ScenariosWithoutId)
        {
            findings.Add(new Finding(file, line, "SPEC-001", "Start the scenario title with its acceptance criterion id, for example 'AC-12'."));
        }

        foreach (var specLine in feature.Lines)
        {
            foreach (var sentence in SplitSentences(specLine))
            {
                findings.AddRange(LintSentence(file, specLine, sentence));
            }
        }

        return findings;
    }

    public IReadOnlyList<Finding> LintSentence(string file, SpecLine line, string sentence)
    {
        var findings = new List<Finding>();
        var words = Words().Matches(sentence).Select(match => match.Value).ToList();
        var lower = words.Select(word => word.ToLowerInvariant()).ToList();

        if (words.Count > dictionary.MaxWords)
        {
            findings.Add(new Finding(file, line.Number, "STE-001",
                $"The sentence has {words.Count} words. Use {dictionary.MaxWords} words or less."));
        }

        foreach (var word in lower.Distinct())
        {
            if (TryFind(dictionary.ForbiddenWords, word, out var forbidden, out var forbiddenHint))
            {
                findings.Add(new Finding(file, line.Number, "STE-002", $"Do not use '{forbidden}'. {forbiddenHint}"));
            }
            else if (dictionary.AmbiguousWords.TryGetValue(word, out var ambiguousHint))
            {
                findings.Add(new Finding(file, line.Number, "STE-003", $"'{word}' is ambiguous. {ambiguousHint}"));
            }
        }

        var passive = FindPassive(lower);
        if (passive is not null)
        {
            findings.Add(new Finding(file, line.Number, "STE-004",
                $"'{passive}' is in the passive voice. Use the active voice: write who does the action."));
        }

        if (line.Kind == SpecLineKind.Step && lower.Contains("and"))
        {
            findings.Add(new Finding(file, line.Number, "STE-005",
                "Write one action in each step. Put the second action in a new 'And' step."));
        }

        return findings;
    }

    // Finds the dictionary entry of a word or of its simple inflections: handles, handled, handling -> handle.
    // Only the forbidden verbs use it: an ambiguous word like "it" must match exactly.
    private static bool TryFind(IReadOnlyDictionary<string, string> words, string word, out string entry, out string hint)
    {
        foreach (var candidate in BaseForms(word))
        {
            if (words.TryGetValue(candidate, out var found))
            {
                entry = candidate;
                hint = found;
                return true;
            }
        }

        entry = word;
        hint = string.Empty;
        return false;
    }

    private static IEnumerable<string> BaseForms(string word)
    {
        yield return word;
        foreach (var suffix in new[] { "s", "es", "ed", "d", "ing" })
        {
            if (word.Length > suffix.Length + 2 && word.EndsWith(suffix, StringComparison.Ordinal))
            {
                var stem = word[..^suffix.Length];
                yield return stem;
                yield return stem + "e";
            }
        }
    }

    private string? FindPassive(IReadOnlyList<string> words)
    {
        for (var index = 0; index < words.Count - 1; index++)
        {
            if (!BeVerbs.Contains(words[index]))
            {
                continue;
            }

            var next = index + 1;
            while (next < words.Count - 1 && AdverbsBetween.Contains(words[next]))
            {
                next++;
            }

            var candidate = words[next];
            if (dictionary.StateAdjectives.Contains(candidate))
            {
                continue;
            }

            var isParticiple = (candidate.EndsWith("ed", StringComparison.Ordinal) && candidate.Length > 3)
                || dictionary.IrregularParticiples.Contains(candidate);

            if (isParticiple)
            {
                return string.Join(' ', words.Skip(index).Take(next - index + 1));
            }
        }

        return null;
    }

    private static IEnumerable<string> SplitSentences(SpecLine line) =>
        line.Kind == SpecLineKind.Description
            ? SentenceEnd().Split(line.Text).Where(sentence => !string.IsNullOrWhiteSpace(sentence))
            : [line.Text];

    [GeneratedRegex(@"[A-Za-z][A-Za-z'\-]*|\d+")]
    private static partial Regex Words();

    [GeneratedRegex(@"(?<=[.!?])\s+")]
    private static partial Regex SentenceEnd();
}
