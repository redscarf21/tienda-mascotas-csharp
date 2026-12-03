using TiendaMascotas.Core;

namespace TiendaMascotas.Tests;

public class MoneyTests
{
    [Theory]
    [InlineData("12.50", 1250)]
    [InlineData("12.5", 1250)]
    [InlineData("20", 2000)]
    [InlineData("0.01", 1)]
    [InlineData(" 999999.99 ", 99999999)]
    public void Lee_montos_validos(string text, long expected)
    {
        Assert.True(Money.TryParse(text, out var cents));
        Assert.Equal(expected, cents);
    }

    [Theory]
    [InlineData("12.505")]
    [InlineData("12,50")]
    [InlineData("1,250")]
    [InlineData("-5")]
    [InlineData("abc")]
    [InlineData("12.")]
    [InlineData(".50")]
    [InlineData("")]
    [InlineData(null)]
    [InlineData("1000000")]
    public void Rechaza_montos_invalidos(string? text) => Assert.False(Money.TryParse(text, out _));

    [Theory]
    [InlineData(750, "S/ 7.50")]
    [InlineData(0, "S/ 0.00")]
    [InlineData(-5, "-S/ 0.05")]
    [InlineData(123456, "S/ 1234.56")]
    public void Muestra_soles(long cents, string expected) => Assert.Equal(expected, Money.Format(cents));
}
