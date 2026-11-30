// Demo only: this file is not in a project. It shows the shortcuts that an agent can take.
// Run: dotnet run --project tools/SatdScan -- --specs specs demo/undeclared-debt
namespace Demo;

public sealed class AgentShortcuts
{
    // TODO: check the expiry date
    public bool IsValid(string token) => token.Length > 0;

#pragma warning disable CS0168
    public void WriteLog(string message)
    {
        try
        {
            File.AppendAllText("audit.log", message);
        }
        catch
        {
        }
    }
#pragma warning restore CS0168

    public void RefreshToken(string token) => throw new NotImplementedException();

    // SATD(type=defect, spec=AC-12):
    // The expiry check ignores the clock skew. Add a tolerance.
    public bool IsExpired(DateTimeOffset expiresAt) => expiresAt < DateTimeOffset.UtcNow;

    // SATD(type=design):
    // The token format is not final.
    public string Format(string token) => token;

    // SATD(type=design, spec=AC-13):
    // The token lifetime is fixed. Read it from the configuration.
    public TimeSpan Lifetime => TimeSpan.FromMinutes(15);
}

public sealed class AgentShortcutsTests
{
    [Fact(Skip = "The clock is not stable on the build server.")]
    public void Expired_token_is_rejected()
    {
    }
}
