namespace TokenGateway;

public sealed record Token(string Value, string User, DateTimeOffset ExpiresAt);

public enum TokenStatus
{
    Valid,
    Missing,
    Unknown,
    Expired,
}
