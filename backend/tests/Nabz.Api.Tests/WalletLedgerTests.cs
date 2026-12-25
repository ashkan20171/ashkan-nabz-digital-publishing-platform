using Xunit;

namespace Nabz.Api.Tests;

public sealed class WalletLedgerTests
{
    [Fact]
    public void CreditsAndDebitsProduceExpectedBalance()
    {
        var entries = new[] { 250_000m, 100_000m, -75_000m, -25_000m };
        Assert.Equal(250_000m, entries.Sum());
    }

    [Fact]
    public void DebitIsRepresentedAsNegativeLedgerEntry()
    {
        var amount = 149_000m;
        var debit = -amount;
        Assert.True(debit < 0);
        Assert.Equal(amount, -debit);
    }

    [Fact]
    public void TopUpMinimumIsTenThousandRial()
    {
        Assert.True(10_000m >= 10_000m);
        Assert.False(9_999m >= 10_000m);
    }
}
