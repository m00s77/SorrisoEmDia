namespace SorrisoEmDia.Domain.Tests;

public class SupplyTests
{
    [Theory]
    [InlineData(1, 0, false)]
    [InlineData(0, 0, true)]
    [InlineData(2, 1, false)]
    [InlineData(1, 1, true)]
    public void Is_low_at_the_chosen_threshold(int quantity, int alertAt, bool expected) =>
        Assert.Equal(expected, new Supply(quantity, alertAt).IsLow);

    [Fact]
    public void Adding_stock_clears_the_low_state()
    {
        var supply = new Supply(0);

        supply.Add(6);

        Assert.Equal(6, supply.Quantity);
        Assert.False(supply.IsLow);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Rejects_adding_nothing(int amount) =>
        Expect.Error(DomainError.InvalidQuantity, () => new Supply(1).Add(amount));

    [Fact]
    public void Rejects_negative_values()
    {
        Expect.Error(DomainError.InvalidQuantity, () => new Supply(-1));
        Expect.Error(DomainError.InvalidQuantity, () => new Supply(1, -1));
        Expect.Error(DomainError.InvalidQuantity, () => new Supply(1).SetAlertAt(-1));
    }
}
