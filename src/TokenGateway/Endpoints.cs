namespace TokenGateway;

public sealed record TokenRequest(string User);

public sealed record TokenResponse(string Token, DateTimeOffset ExpiresAt);

public static class TokenEndpoints
{
    public static IResult Issue(TokenRequest request, TokenService tokens)
    {
        if (string.IsNullOrWhiteSpace(request.User))
        {
            return Results.BadRequest();
        }

        var token = tokens.Issue(request.User);
        return Results.Ok(new TokenResponse(token.Value, token.ExpiresAt));
    }
}

public static class OrderEndpoints
{
    private static readonly string[] Orders = ["order-1", "order-2"];

    public static IResult List(HttpRequest request, TokenService tokens, ILoggerFactory loggers)
    {
        var logger = loggers.CreateLogger("TokenGateway.Orders");
        var status = tokens.Validate(ReadBearerToken(request));

        switch (status)
        {
            case TokenStatus.Valid:
                return Results.Ok(Orders);

            case TokenStatus.Expired:
                // AC-12: the system rejects the request and writes an error in the log.
                logger.LogError("Request rejected: the token is expired.");
                return Results.Unauthorized();

            default:
                // AC-11: the system rejects a request without a valid token.
                logger.LogWarning("Request rejected: token status is {Status}.", status);
                return Results.Unauthorized();
        }
    }

    private static string? ReadBearerToken(HttpRequest request)
    {
        const string prefix = "Bearer ";
        var header = request.Headers.Authorization.ToString();
        return header.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
            ? header[prefix.Length..].Trim()
            : null;
    }
}
