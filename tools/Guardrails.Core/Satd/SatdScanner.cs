using System.Text.RegularExpressions;
using Guardrails.Core.Gherkin;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Guardrails.Core.Satd;

// Finds the declared debt (SATD markers) and the undeclared debt (free markers and suspect code).
// It uses the Roslyn syntax tree, so text in strings does not give false positives.
public sealed partial class SatdScanner(IReadOnlyDictionary<string, Criterion> criteria)
{
    public static readonly IReadOnlySet<string> DebtTypes =
        new HashSet<string>(StringComparer.Ordinal) { "design", "defect", "test", "requirement", "documentation" };

    public SatdReport ScanFiles(IEnumerable<string> paths)
    {
        var report = new SatdReport();
        foreach (var path in paths)
        {
            report.Add(ScanSource(Reporting.RelativePath(path), File.ReadAllText(path)));
        }

        return report;
    }

    public SatdReport ScanSource(string file, string source)
    {
        var report = new SatdReport { FileCount = 1 };
        var root = CSharpSyntaxTree.ParseText(source, path: file).GetRoot();
        var comments = ReadCommentBlocks(root);

        var free = new List<DebtSignal>();
        foreach (var block in comments)
        {
            if (block.Lines[0].Text.StartsWith("SATD", StringComparison.Ordinal))
            {
                ReadMarker(file, block, report);
                continue;
            }

            foreach (var line in block.Lines)
            {
                var match = FreeMarker().Match(line.Text);
                if (match.Success)
                {
                    free.Add(new DebtSignal(file, line.Number, line.Number, "UND-001",
                        $"Free '{match.Value}' comment. Use a SATD(type=..., spec=AC-xx) marker."));
                }
            }
        }

        var signals = free.Concat(FindSuspectCode(file, root));
        report.Signals.AddRange(signals.Select(signal => signal with { Declared = IsCovered(signal, report.Markers) }));
        return report;
    }

    // A marker covers a signal when it is on the lines just above it, or inside it (for example in an empty catch).
    private static bool IsCovered(DebtSignal signal, IEnumerable<SatdMarker> markers) =>
        markers.Any(marker => marker.File == signal.File
            && (marker.EndLine == signal.StartLine - 1
                || (marker.StartLine >= signal.StartLine && marker.StartLine <= signal.EndLine)));

    private void ReadMarker(string file, CommentBlock block, SatdReport report)
    {
        var first = block.Lines[0];
        var header = MarkerHeader().Match(first.Text);
        var description = string.Join(' ', block.Lines.Skip(1).Select(line => line.Text)).Trim();

        if (!header.Success)
        {
            report.InvalidMarkers.Add(new Finding(file, first.Number, "SATD-001",
                "Debt without a linked criterion. Write: SATD(type=design, spec=AC-12): description."));
            return;
        }

        var arguments = header.Groups["args"].Value
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(pair => pair.Split('=', 2, StringSplitOptions.TrimEntries))
            .Where(pair => pair.Length == 2)
            .ToDictionary(pair => pair[0], pair => pair[1], StringComparer.Ordinal);
        description = (header.Groups["text"].Value + " " + description).Trim();

        var valid = true;
        if (!arguments.TryGetValue("spec", out var spec) || string.IsNullOrEmpty(spec))
        {
            report.InvalidMarkers.Add(new Finding(file, first.Number, "SATD-001",
                "Debt without a linked criterion. Add 'spec=AC-xx'."));
            valid = false;
        }
        else if (!criteria.TryGetValue(spec, out var criterion))
        {
            report.InvalidMarkers.Add(new Finding(file, first.Number, "SATD-002",
                $"'{spec}' is not a scenario of the specifications."));
            valid = false;
        }
        else if (criterion.Critical)
        {
            report.InvalidMarkers.Add(new Finding(file, first.Number, "SATD-003",
                $"'{spec}' is a critical criterion ('{criterion.Title}'). Debt is not accepted on it."));
            valid = false;
        }

        if (!arguments.TryGetValue("type", out var type) || !DebtTypes.Contains(type))
        {
            report.InvalidMarkers.Add(new Finding(file, first.Number, "SATD-004",
                $"Give a debt type: {string.Join(", ", DebtTypes)}."));
            valid = false;
        }

        if (description.Length == 0)
        {
            report.InvalidMarkers.Add(new Finding(file, first.Number, "SATD-005",
                "Write the debt and the next action in the marker."));
            valid = false;
        }

        if (valid)
        {
            report.Markers.Add(new SatdMarker(file, first.Number, block.Lines[^1].Number, type!, spec!, description));
        }
    }

    private static IEnumerable<DebtSignal> FindSuspectCode(string file, SyntaxNode root)
    {
        foreach (var node in root.DescendantNodes(descendIntoTrivia: true))
        {
            switch (node)
            {
                case AttributeSyntax attribute when IsTestAttribute(attribute) && HasSkip(attribute):
                    yield return Signal(file, attribute, "UND-002", "A test is skipped with 'Skip'.");
                    break;

                case PragmaWarningDirectiveTriviaSyntax pragma when pragma.DisableOrRestoreKeyword.IsKind(SyntaxKind.DisableKeyword):
                    yield return Signal(file, pragma, "UND-003", "'#pragma warning disable' hides a warning.");
                    break;

                case CatchClauseSyntax { Block.Statements.Count: 0 } catchClause:
                    yield return Signal(file, catchClause, "UND-004", "Empty 'catch': the error disappears.");
                    break;

                case ObjectCreationExpressionSyntax creation when creation.Type.ToString().EndsWith("NotImplementedException", StringComparison.Ordinal):
                    yield return Signal(file, creation, "UND-005", "'NotImplementedException': the code is not complete.");
                    break;
            }
        }
    }

    private static DebtSignal Signal(string file, SyntaxNode node, string rule, string message)
    {
        var span = node.GetLocation().GetLineSpan();
        return new DebtSignal(file, span.StartLinePosition.Line + 1, span.EndLinePosition.Line + 1, rule, message);
    }

    private static bool IsTestAttribute(AttributeSyntax attribute)
    {
        var name = attribute.Name.ToString();
        var simple = name[(name.LastIndexOf('.') + 1)..];
        return simple is "Fact" or "FactAttribute" or "Theory" or "TheoryAttribute";
    }

    private static bool HasSkip(AttributeSyntax attribute) =>
        attribute.ArgumentList?.Arguments.Any(argument => argument.NameEquals?.Name.Identifier.Text == "Skip") == true;

    private static List<CommentBlock> ReadCommentBlocks(SyntaxNode root)
    {
        var blocks = new List<CommentBlock>();
        CommentBlock? current = null;

        foreach (var trivia in root.DescendantTrivia(descendIntoTrivia: true))
        {
            if (trivia.IsKind(SyntaxKind.SingleLineCommentTrivia))
            {
                var line = trivia.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
                var text = trivia.ToString().TrimStart('/').Trim();

                if (current is not null && current.Lines[^1].Number == line - 1 && !text.StartsWith("SATD", StringComparison.Ordinal))
                {
                    current.Lines.Add(new CommentLine(line, text));
                }
                else
                {
                    current = new CommentBlock([new CommentLine(line, text)]);
                    blocks.Add(current);
                }
            }
            else if (trivia.IsKind(SyntaxKind.MultiLineCommentTrivia))
            {
                var start = trivia.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
                var lines = trivia.ToString().Trim('/', '*').Split('\n')
                    .Select((text, offset) => new CommentLine(start + offset, text.Trim().TrimStart('*').Trim()))
                    .Where(line => line.Text.Length > 0)
                    .ToList();
                if (lines.Count > 0)
                {
                    blocks.Add(new CommentBlock(lines));
                }

                current = null;
            }
        }

        return blocks;
    }

    private sealed record CommentLine(int Number, string Text);

    private sealed record CommentBlock(List<CommentLine> Lines);

    [GeneratedRegex(@"\b(TODO|FIXME|HACK|XXX)\b")]
    private static partial Regex FreeMarker();

    [GeneratedRegex(@"^SATD\((?<args>[^)]*)\):?\s*(?<text>.*)$")]
    private static partial Regex MarkerHeader();
}
