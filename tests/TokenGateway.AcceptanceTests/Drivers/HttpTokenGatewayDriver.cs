using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Time.Testing;

namespace TokenGateway.AcceptanceTests.Drivers;

// Layer 3 - HTTP protocol driver.
// It starts the system under test (layer 4) in memory, with a fake clock and a fake log.
// The agent can change this layer to follow the implementation.
public sealed class HttpTokenGatewayDriver : ITokenGatewayDriver, IDisposable
{
    private readonly FakeTimeProvider _clock = new(new DateTimeOffset(2026, 1, 15, 9, 0, 0, TimeSpan.Zero));
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;

    public HttpTokenGatewayDriver()
    {
        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(host =>
        {
            host.ConfigureServices(services => services.AddSingleton<TimeProvider>(_clock));
            host.ConfigureLogging(logging => logging.AddFakeLogging());
        });
        _client = _factory.CreateClient();
    }

    public DateTimeOffset Now => _clock.GetUtcNow();

    public async Task<IssuedToken> RequestTokenAsync(string user)
    {
        using var response = await _client.PostAsJsonAsync("/tokens", new TokenRequest(user));
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<TokenResponse>()
            ?? throw new InvalidOperationException("The system returned an empty token.");
        return new IssuedToken(body.Token, body.ExpiresAt);
    }

    public async Task<RequestOutcome> SendRequestAsync(string? token)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/orders");
        if (token is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        using var response = await _client.SendAsync(request);
        return response.StatusCode switch
        {
            HttpStatusCode.OK => RequestOutcome.Accepted,
            HttpStatusCode.Unauthorized => RequestOutcome.Rejected,
            var other => throw new InvalidOperationException($"Unexpected status code: {other}."),
        };
    }

    public void MoveClockTo(DateTimeOffset instant) => _clock.SetUtcNow(instant);

    public IReadOnlyList<string> ReadErrorLog() =>
        _factory.Services.GetFakeLogCollector()
            .GetSnapshot()
            .Where(record => record.Level == LogLevel.Error)
            .Select(record => record.Message)
            .ToList();

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }
}
