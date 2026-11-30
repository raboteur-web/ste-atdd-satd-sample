using TokenGateway.AcceptanceTests.Drivers;

namespace TokenGateway.AcceptanceTests.Dsl;

// Layer 2 - domain specific language.
// The methods use the words of the scenarios, not the words of HTTP.
// The DSL knows the driver contract only: it does not know URLs, headers or status codes.
// The human owns this layer. The agent must not change it.
public sealed class TokenGatewayDsl(ITokenGatewayDriver driver)
{
    private const string User = "user-1";

    private string? _token;
    private IssuedToken? _issuedToken;
    private DateTimeOffset _issuedAt;
    private RequestOutcome? _outcome;

    // ---- Given ----

    public async Task TheTokenIsValid()
    {
        _token = (await driver.RequestTokenAsync(User)).Value;
    }

    public void TheUserHasNoToken()
    {
        _token = null;
    }

    public async Task TheTokenIsExpired()
    {
        var token = await driver.RequestTokenAsync(User);
        driver.MoveClockTo(token.ExpiresAt);
        _token = token.Value;
    }

    // ---- When ----

    public async Task TheUserSendsARequest()
    {
        _outcome = await driver.SendRequestAsync(_token);
    }

    public async Task TheUserAsksForAToken()
    {
        _issuedAt = driver.Now;
        _issuedToken = await driver.RequestTokenAsync(User);
    }

    // ---- Then ----

    public void TheSystemAcceptsTheRequest()
    {
        Assert.Equal(RequestOutcome.Accepted, _outcome);
    }

    public void TheSystemRejectsTheRequest()
    {
        Assert.Equal(RequestOutcome.Rejected, _outcome);
    }

    public void TheSystemWritesAnErrorInTheLog()
    {
        Assert.Contains(driver.ReadErrorLog(), message => message.Contains("expired", StringComparison.OrdinalIgnoreCase));
    }

    public void TheSystemGivesATokenToTheUser()
    {
        Assert.NotNull(_issuedToken);
        Assert.False(string.IsNullOrWhiteSpace(_issuedToken.Value));
    }

    public void TheTokenExpiresAfter(TimeSpan duration)
    {
        Assert.NotNull(_issuedToken);
        Assert.Equal(_issuedAt + duration, _issuedToken.ExpiresAt);
    }
}
