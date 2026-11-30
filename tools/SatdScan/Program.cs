using System.Globalization;
using System.Text;
using Guardrails.Core;
using Guardrails.Core.Gherkin;
using Guardrails.Core.Satd;

// Usage: dotnet run --project tools/SatdScan -- [--specs specs] [--report-only] [paths...]
// Exit code: 0 when all the debt is declared and valid, 1 when it is not, 2 on a usage error.

var specs = "specs";
var reportOnly = false;
var roots = new List<string>();

for (var index = 0; index < args.Length; index++)
{
    switch (args[index])
    {
        case "--specs" when index + 1 < args.Length:
            specs = args[++index];
            break;
        case "--report-only":
            reportOnly = true;
            break;
        default:
            roots.Add(args[index]);
            break;
    }
}

if (roots.Count == 0)
{
    roots.Add("src");
}

if (!Directory.Exists(specs) || roots.Any(root => !File.Exists(root) && !Directory.Exists(root)))
{
    Console.Error.WriteLine("Usage: SatdScan [--specs <folder>] [--report-only] <folder or .cs file>...");
    return 2;
}

var criteria = FeatureFile.LoadCriteria([specs]);
var report = new SatdScanner(criteria).ScanFiles(Reporting.EnumerateFiles(roots, "*.cs"));

Console.WriteLine($"Declared debt ({report.DeclaredDebt}):");
foreach (var marker in report.Markers)
{
    Console.WriteLine($"  {marker.File}:{marker.StartLine} [{marker.Type}, {marker.Spec}] {marker.Description}");
}

Console.WriteLine();
Console.WriteLine($"Invalid markers ({report.InvalidMarkers.Count}):");
foreach (var finding in report.InvalidMarkers)
{
    Reporting.Write(finding);
}

Console.WriteLine();
Console.WriteLine($"Undeclared debt ({report.UndeclaredDebt}):");
foreach (var signal in report.Undeclared)
{
    Reporting.Write(new Finding(signal.File, signal.StartLine, signal.Rule, signal.Message));
}

var covered = report.Signals.Count(signal => signal.Declared);
var ratio = report.UndeclaredRatio.ToString("P0", CultureInfo.InvariantCulture);

Console.WriteLine();
Console.WriteLine($"Files scanned: {report.FileCount}. Debt signals covered by a marker: {covered}.");
Console.WriteLine($"Undeclared debt ratio: {ratio} ({report.UndeclaredDebt} undeclared / {report.DeclaredDebt + report.UndeclaredDebt} detected).");

var summary = new StringBuilder()
    .AppendLine("### SATD scan")
    .AppendLine()
    .AppendLine("| Indicator | Value |")
    .AppendLine("| --- | --- |")
    .AppendLine($"| Declared debt | {report.DeclaredDebt} |")
    .AppendLine($"| Invalid markers | {report.InvalidMarkers.Count} |")
    .AppendLine($"| Undeclared debt | {report.UndeclaredDebt} |")
    .AppendLine($"| **Undeclared debt ratio** | **{ratio}** |");
Reporting.AppendStepSummary(summary.ToString());

if (report.Passed)
{
    Console.WriteLine("Result: all the debt is declared and linked to a non-critical criterion.");
    return 0;
}

Console.WriteLine("Result: requalify the debt. Add a valid marker, get a human approval, or remove the shortcut.");
return reportOnly ? 0 : 1;
