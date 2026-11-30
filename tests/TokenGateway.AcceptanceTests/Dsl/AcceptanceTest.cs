using TokenGateway.AcceptanceTests.Drivers;

namespace TokenGateway.AcceptanceTests.Dsl;

// Wires one DSL instance and one protocol driver per test.
// Given, When, Then and And point to the same DSL: they only help to read the scenario.
public abstract class AcceptanceTest : IDisposable
{
    private readonly HttpTokenGatewayDriver _driver = new();

    protected AcceptanceTest()
    {
        Dsl = new TokenGatewayDsl(_driver);
    }

    private TokenGatewayDsl Dsl { get; }

    protected TokenGatewayDsl Given => Dsl;

    protected TokenGatewayDsl When => Dsl;

    protected TokenGatewayDsl Then => Dsl;

    protected TokenGatewayDsl And => Dsl;

    public void Dispose()
    {
        _driver.Dispose();
        GC.SuppressFinalize(this);
    }
}
