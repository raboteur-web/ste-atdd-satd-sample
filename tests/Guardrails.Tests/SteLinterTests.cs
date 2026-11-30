using Guardrails.Core.Gherkin;
using Guardrails.Core.Ste;

namespace Guardrails.Tests;

public sealed class SteLinterTests
{
    private static readonly SteLinter Linter =
        new(SteDictionary.Load(Path.Combine(AppContext.BaseDirectory, "ste", "dictionary.json")));

    private static List<string> RulesFor(params string[] feature) =>
        Linter.Lint(FeatureFile.Parse("test.feature", feature)).Select(finding => finding.Rule).ToList();

    [Fact]
    public void The_scenario_of_the_article_follows_the_rules()
    {
        var rules = RulesFor(
            "Feature: Token validation",
            "  Scenario: AC-12 Reject an expired token",
            "    Given the token is expired",
            "    When the user sends a request",
            "    Then the system rejects the request",
            "    And the system writes an error in the log");

        Assert.Empty(rules);
    }

    [Fact]
    public void A_vague_verb_is_forbidden()
    {
        Assert.Contains("STE-002", RulesFor("Scenario: AC-1 Expired token", "  Then the system handles the token"));
    }

    [Fact]
    public void A_modal_verb_is_ambiguous()
    {
        Assert.Contains("STE-003", RulesFor("Scenario: AC-1 Expired token", "  Then the system should reject the request"));
    }

    [Theory]
    [InlineData("Then the request is rejected by the system")]
    [InlineData("Then an error is written in the log")]
    [InlineData("Then the request is not accepted")]
    public void The_passive_voice_is_detected(string step)
    {
        Assert.Contains("STE-004", RulesFor("Scenario: AC-1 Expired token", "  " + step));
    }

    [Fact]
    public void A_state_adjective_of_the_dictionary_is_not_a_passive_voice()
    {
        Assert.DoesNotContain("STE-004", RulesFor("Scenario: AC-1 Expired token", "  Given the token is expired"));
    }

    [Fact]
    public void A_sentence_of_more_than_20_words_is_too_long()
    {
        var step = "  Then the system rejects the request of the user when the token of the user is older than the limit of the token";

        Assert.Contains("STE-001", RulesFor("Scenario: AC-1 Expired token", step));
    }

    [Fact]
    public void A_step_contains_one_action()
    {
        Assert.Contains("STE-005", RulesFor("Scenario: AC-1 Expired token", "  Then the system rejects the request and writes an error"));
    }

    [Fact]
    public void A_scenario_starts_with_its_criterion_id()
    {
        Assert.Contains("SPEC-001", RulesFor("Scenario: Reject an expired token", "  Then the system rejects the request"));
    }

    [Fact]
    public void The_critical_tag_marks_a_critical_criterion()
    {
        var feature = FeatureFile.Parse("test.feature", [
            "Feature: Tokens",
            "  @critical",
            "  Scenario: AC-12 Reject an expired token",
            "    Then the system rejects the request",
            "  Scenario: AC-13 Issue a token",
            "    Then the system gives a token",
        ]);

        Assert.True(feature.Criteria.Single(criterion => criterion.Id == "AC-12").Critical);
        Assert.False(feature.Criteria.Single(criterion => criterion.Id == "AC-13").Critical);
    }
}
