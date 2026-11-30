using TokenGateway;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<ITokenStore, InMemoryTokenStore>();
builder.Services.AddSingleton<TokenService>();

var app = builder.Build();

app.MapPost("/tokens", TokenEndpoints.Issue);
app.MapGet("/orders", OrderEndpoints.List);

app.Run();

public partial class Program;
