using System.Security.Cryptography;

namespace TokenGateway;

public sealed class TokenService(ITokenStore store, TimeProvider clock)
{
    // AC-13: the system issues a token for 15 minutes.
    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(15);

    public Token Issue(string user)
    {
        var value = Convert.ToHexString(RandomNumberGenerator.GetBytes(16));
        var token = new Token(value, user, clock.GetUtcNow() + Lifetime);
        store.Save(token);
        return token;
    }

    public TokenStatus Validate(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return TokenStatus.Missing;
        }

        var token = store.Find(value);
        if (token is null)
        {
            return TokenStatus.Unknown;
        }

        // AC-12: a token is expired at its expiry time, not one tick later.
        return clock.GetUtcNow() >= token.ExpiresAt ? TokenStatus.Expired : TokenStatus.Valid;
    }
}
