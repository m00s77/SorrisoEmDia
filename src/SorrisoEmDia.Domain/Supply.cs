namespace SorrisoEmDia.Domain;

/// <summary>Unused items at home. The aligner being worn is not counted.</summary>
public sealed class Supply
{
    public Supply(int quantity, int alertAt = 0)
    {
        if (quantity < 0 || alertAt < 0) throw new DomainException(DomainError.InvalidQuantity);
        Quantity = quantity;
        AlertAt = alertAt;
    }

    public int Quantity { get; private set; }

    /// <summary>Alert at this quantity or below. 0: on the last aligner. 1: on the second to last.</summary>
    public int AlertAt { get; private set; }

    public bool IsLow => Quantity <= AlertAt;

    public void Add(int amount)
    {
        if (amount <= 0) throw new DomainException(DomainError.InvalidQuantity);
        Quantity = checked(Quantity + amount);
    }

    /// <summary>Corrects a miscount: sets the exact number of unused items at home.</summary>
    public void SetQuantity(int quantity)
    {
        if (quantity < 0) throw new DomainException(DomainError.InvalidQuantity);
        Quantity = quantity;
    }

    public void SetAlertAt(int alertAt)
    {
        if (alertAt < 0) throw new DomainException(DomainError.InvalidQuantity);
        AlertAt = alertAt;
    }

    internal void TakeOne()
    {
        if (Quantity == 0) throw new DomainException(DomainError.OutOfStock);
        Quantity--;
    }
}
