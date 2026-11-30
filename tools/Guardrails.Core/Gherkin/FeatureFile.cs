using System.Text.RegularExpressions;

namespace Guardrails.Core.Gherkin;

public enum SpecLineKind
{
    Feature,
    Description,
    Scenario,
    Step,
}

// One line of a feature file that contains English text to check.
public sealed record SpecLine(int Number, SpecLineKind Kind, string Text);

// One acceptance criterion: a scenario with an "AC-xx" id.
public sealed record Criterion(string Id, string Title, bool Critical, string File, int Line);

// A small Gherkin reader. It reads only what the guardrails need:
// titles, descriptions, steps and the tags of each scenario.
public sealed partial class FeatureFile
{
    private FeatureFile(string path, IReadOnlyList<SpecLine> lines, IReadOnlyList<Criterion> criteria, IReadOnlyList<int> scenariosWithoutId)
    {
        Path = path;
        Lines = lines;
        Criteria = criteria;
        ScenariosWithoutId = scenariosWithoutId;
    }

    public string Path { get; }

    public IReadOnlyList<SpecLine> Lines { get; }

    public IReadOnlyList<Criterion> Criteria { get; }

    public IReadOnlyList<int> ScenariosWithoutId { get; }

    public static FeatureFile Load(string path) => Parse(path, File.ReadAllLines(path));

    public static FeatureFile Parse(string path, IReadOnlyList<string> source)
    {
        var lines = new List<SpecLine>();
        var criteria = new List<Criterion>();
        var withoutId = new List<int>();
        var tags = new List<string>();
        var inDocString = false;
        var inDescription = false;

        for (var index = 0; index < source.Count; index++)
        {
            var number = index + 1;
            var text = source[index].Trim();

            if (text.StartsWith("\"\"\"", StringComparison.Ordinal) || text.StartsWith("```", StringComparison.Ordinal))
            {
                inDocString = !inDocString;
                continue;
            }

            if (inDocString || text.Length == 0 || text.StartsWith('#') || text.StartsWith('|'))
            {
                continue;
            }

            if (text.StartsWith('@'))
            {
                tags.AddRange(text.Split(' ', StringSplitOptions.RemoveEmptyEntries));
                inDescription = false;
                continue;
            }

            var keyword = Keyword().Match(text);
            if (keyword.Success)
            {
                var name = keyword.Groups["keyword"].Value;
                var rest = keyword.Groups["rest"].Value.Trim();

                if (name is "Feature" or "Rule")
                {
                    lines.Add(new SpecLine(number, SpecLineKind.Feature, rest));
                    inDescription = true;
                }
                else if (name is "Background")
                {
                    inDescription = false;
                }
                else if (name.StartsWith("Scenario", StringComparison.Ordinal) || name == "Example")
                {
                    var id = CriterionId().Match(rest);
                    if (id.Success)
                    {
                        var title = rest[id.Length..].Trim();
                        criteria.Add(new Criterion(id.Value, title, tags.Contains("@critical"), path, number));
                        lines.Add(new SpecLine(number, SpecLineKind.Scenario, title));
                    }
                    else
                    {
                        withoutId.Add(number);
                        lines.Add(new SpecLine(number, SpecLineKind.Scenario, rest));
                    }

                    inDescription = true;
                }
                else
                {
                    // Given, When, Then, And, But, Examples.
                    if (name != "Examples")
                    {
                        lines.Add(new SpecLine(number, SpecLineKind.Step, rest));
                    }

                    inDescription = false;
                }

                tags.Clear();
                continue;
            }

            if (inDescription)
            {
                lines.Add(new SpecLine(number, SpecLineKind.Description, text));
            }
        }

        return new FeatureFile(path, lines, criteria, withoutId);
    }

    public static IReadOnlyDictionary<string, Criterion> LoadCriteria(IEnumerable<string> roots) =>
        Reporting.EnumerateFiles(roots, "*.feature")
            .Select(Load)
            .SelectMany(feature => feature.Criteria)
            .GroupBy(criterion => criterion.Id, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.First(), StringComparer.Ordinal);

    [GeneratedRegex(@"^(?<keyword>Feature|Rule|Background|Scenario Outline|Scenario Template|Scenario|Example|Examples|Given|When|Then|And|But)\b:?(?<rest>.*)$")]
    private static partial Regex Keyword();

    [GeneratedRegex(@"^AC-\d+\b")]
    private static partial Regex CriterionId();
}
