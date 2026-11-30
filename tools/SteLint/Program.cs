using Guardrails.Core;
using Guardrails.Core.Gherkin;
using Guardrails.Core.Ste;

// Usage: dotnet run --project tools/SteLint -- [--dictionary ste/dictionary.json] [paths...]
// Exit code: 0 when the specifications follow the rules, 1 when they do not, 2 on a usage error.

var dictionaryPath = "ste/dictionary.json";
var roots = new List<string>();

for (var index = 0; index < args.Length; index++)
{
    if (args[index] == "--dictionary" && index + 1 < args.Length)
    {
        dictionaryPath = args[++index];
    }
    else
    {
        roots.Add(args[index]);
    }
}

if (roots.Count == 0)
{
    roots.Add("specs");
}

if (!File.Exists(dictionaryPath) || roots.Any(root => !File.Exists(root) && !Directory.Exists(root)))
{
    Console.Error.WriteLine("Usage: SteLint [--dictionary <file.json>] <folder or .feature file>...");
    return 2;
}

var linter = new SteLinter(SteDictionary.Load(dictionaryPath));
var files = Reporting.EnumerateFiles(roots, "*.feature").ToList();
var findings = files.SelectMany(file => linter.Lint(FeatureFile.Load(file))).ToList();

foreach (var finding in findings)
{
    Reporting.Write(finding);
}

Console.WriteLine();
Console.WriteLine($"STE lint: {files.Count} feature file(s), {findings.Count} finding(s).");
return findings.Count == 0 ? 0 : 1;
