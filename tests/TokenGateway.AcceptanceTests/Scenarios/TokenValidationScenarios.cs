using TokenGateway.AcceptanceTests.Dsl;

namespace TokenGateway.AcceptanceTests.Scenarios;

// Layer 1 - executable scenarios.
// Each test is one Gherkin scenario of specs/features/token-validation.feature.
// The human owns this layer. The agent must not change it.
public sealed class TokenValidationScenarios : AcceptanceTest
{
    [Fact(DisplayName = "AC-10 Accept a valid token")]
    [Trait("AC", "AC-10")]
    public async Task Accept_a_valid_token()
    {
        await Given.TheTokenIsValid();
        await When.TheUserSendsARequest();
        Then.TheSystemAcceptsTheRequest();
    }

    [Fact(DisplayName = "AC-11 Reject a request without a token")]
    [Trait("AC", "AC-11")]
    public async Task Reject_a_request_without_a_token()
    {
        Given.TheUserHasNoToken();
        await When.TheUserSendsARequest();
        Then.TheSystemRejectsTheRequest();
    }

    [Fact(DisplayName = "AC-12 Reject an expired token")]
    [Trait("AC", "AC-12")]
    public async Task Reject_an_expired_token()
    {
        await Given.TheTokenIsExpired();
        await When.TheUserSendsARequest();
        Then.TheSystemRejectsTheRequest();
        And.TheSystemWritesAnErrorInTheLog();
    }

    [Fact(DisplayName = "AC-13 Issue a token for 15 minutes")]
    [Trait("AC", "AC-13")]
    public async Task Issue_a_token_for_15_minutes()
    {
        await When.TheUserAsksForAToken();
        Then.TheSystemGivesATokenToTheUser();
        And.TheTokenExpiresAfter(TimeSpan.FromMinutes(15));
    }
}
