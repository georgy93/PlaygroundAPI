namespace Playground.UnitTests.Domain.Mocks;

internal sealed class MockedCurrencyLookupService : ICurrencyLookupService
{
    public bool IsSupported(string currencyCode) => true;
}