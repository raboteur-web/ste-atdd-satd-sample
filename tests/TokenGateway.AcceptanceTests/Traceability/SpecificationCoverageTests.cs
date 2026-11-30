using System.Text.RegularExpressions;

namespace TokenGateway.AcceptanceTests.Traceability;

// Each Gherkin scenario must have exactly one executable test, and each test must point to a scenario.
// Without this check, a scenario can exist on paper with no test, and the agent can stay green.
public sealed partial class SpecificationCoverageTests
{
    [Fact]
    public void Each_scenario_has_exactly_one_acceptance_test()
    {
        var specified = ReadScenarioIds();
        var tested = ReadTestedIds();

        Assert.NotEmpty(specified);
        Assert.Equal(specified.Order(), tested.Distinct().Order());
        Assert.Equal(tested.Count, tested.Distinct().Count());
    }

    private static List<string> ReadScenarioIds()
    {
        var folder = Path.Combine(AppContext.BaseDirectory, "specs");
        return Directory.EnumerateFiles(folder, "*.feature", SearchOption.AllDirectories)
            .SelectMany(File.ReadLines)
            .Select(line => ScenarioTitle().Match(line))
            .Where(match => match.Success)
            .Select(match => match.Groups["id"].Value)
            .ToList();
    }

    private static List<string> ReadTestedIds() =>
        typeof(SpecificationCoverageTests).Assembly.GetTypes()
            .SelectMany(type => type.GetMethods())
            .SelectMany(method => method.GetCustomAttributesData())
            .Where(attribute => attribute.AttributeType == typeof(TraitAttribute))
            .Where(attribute => (string?)attribute.ConstructorArguments[0].Value == "AC")
            .Select(attribute => (string)attribute.ConstructorArguments[1].Value!)
            .ToList();

    [GeneratedRegex(@"^\s*Scenario(?: Outline)?:\s*(?<id>AC-\d+)\b")]
    private static partial Regex ScenarioTitle();
}
