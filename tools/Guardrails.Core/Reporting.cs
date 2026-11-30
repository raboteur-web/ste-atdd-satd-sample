namespace Guardrails.Core;

public static class Reporting
{
    private static bool RunsOnGitHub =>
        string.Equals(Environment.GetEnvironmentVariable("GITHUB_ACTIONS"), "true", StringComparison.OrdinalIgnoreCase);

    // Writes the finding for a human, and as a GitHub annotation when the tool runs in GitHub Actions.
    public static void Write(Finding finding, string level = "error")
    {
        Console.WriteLine(finding);
        if (RunsOnGitHub)
        {
            Console.WriteLine($"::{level} file={finding.File},line={finding.Line},title={finding.Rule}::{finding.Message}");
        }
    }

    public static void AppendStepSummary(string markdown)
    {
        var path = Environment.GetEnvironmentVariable("GITHUB_STEP_SUMMARY");
        if (!string.IsNullOrEmpty(path))
        {
            File.AppendAllText(path, markdown + Environment.NewLine);
        }
    }

    public static string RelativePath(string path) =>
        Path.GetRelativePath(Directory.GetCurrentDirectory(), path).Replace(Path.DirectorySeparatorChar, '/');

    public static IEnumerable<string> EnumerateFiles(IEnumerable<string> roots, string pattern) =>
        roots.SelectMany(root => File.Exists(root)
                ? [root]
                : Directory.EnumerateFiles(root, pattern, SearchOption.AllDirectories))
            .Where(path => !IsBuildOutput(path))
            .Order(StringComparer.Ordinal);

    private static bool IsBuildOutput(string path)
    {
        var parts = path.Replace(Path.DirectorySeparatorChar, '/').Split('/');
        return parts.Contains("bin") || parts.Contains("obj");
    }
}
