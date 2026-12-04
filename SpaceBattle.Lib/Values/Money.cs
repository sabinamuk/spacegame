using System.Globalization;

namespace SpaceBattle.Lib.Values;

public sealed record Money
{
    public int Amount { get; }

    public Money(int amount)
    {
        if (amount < 0)
            throw new ArgumentOutOfRangeException(nameof(amount), "Amount cannot be negative.");

        Amount = amount;
    }

    public static Money Zero => new(0);

    public static Money operator +(Money left, Money right)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);

        return new Money(checked(left.Amount + right.Amount));
    }

    public static Money operator -(Money left, Money right)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);

        if (left.Amount < right.Amount)
            throw new InvalidOperationException("Insufficient funds.");

        return new Money(left.Amount - right.Amount);
    }

    public static bool operator >(Money left, Money right) => left.Amount > right.Amount;

    public static bool operator <(Money left, Money right) => left.Amount < right.Amount;

    public static bool operator >=(Money left, Money right) => left.Amount >= right.Amount;

    public static bool operator <=(Money left, Money right) => left.Amount <= right.Amount;

    public override string ToString() => Amount.ToString(CultureInfo.InvariantCulture);
}
