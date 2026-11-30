using System.Collections.Concurrent;

namespace TokenGateway;

public interface ITokenStore
{
    void Save(Token token);

    Token? Find(string value);
}

// SATD(type=design, spec=AC-13):
// The token store keeps the tokens in memory.
// Use a shared store when the system runs on more than one instance.
public sealed class InMemoryTokenStore : ITokenStore
{
    private readonly ConcurrentDictionary<string, Token> _tokens = new(StringComparer.Ordinal);

    public void Save(Token token) => _tokens[token.Value] = token;

    public Token? Find(string value) => _tokens.TryGetValue(value, out var token) ? token : null;
}
