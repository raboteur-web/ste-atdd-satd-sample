namespace TokenGateway.AcceptanceTests.Drivers;

// Layer 3 - protocol driver contract.
// A driver translates the DSL into one protocol (HTTP here, a UI or a message bus elsewhere).
public interface ITokenGatewayDriver
{
    DateTimeOffset Now { get; }

    Task<IssuedToken> RequestTokenAsync(string user);

    Task<RequestOutcome> SendRequestAsync(string? token);

    void MoveClockTo(DateTimeOffset instant);

    IReadOnlyList<string> ReadErrorLog();
}

public sealed record IssuedToken(string Value, DateTimeOffset ExpiresAt);

public enum RequestOutcome
{
    Accepted,
    Rejected,
}
