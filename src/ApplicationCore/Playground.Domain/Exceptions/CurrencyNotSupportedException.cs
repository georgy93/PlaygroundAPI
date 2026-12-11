namespace Playground.Domain.Exceptions;

internal sealed class CurrencyNotSupportedException(string currencyCode) : BusinessException($"Currency: '{currencyCode}' is not supported!")
{
}