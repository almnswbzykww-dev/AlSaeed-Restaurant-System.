namespace RestaurantPOS.Models;

public enum UserRole
{
    Admin = 1,
    Cashier = 2
}

public enum ShiftStatus
{
    Open = 1,
    Closed = 2
}

public enum InventoryTransactionType
{
    Sale = 1,
    Purchase = 2,
    Adjustment = 3,
    Return = 4
}

public enum InvoiceStatus
{
    Completed = 1,
    Cancelled = 2
}

public static class PaymentMethods
{
    public const string Cash = "نقدي";
    public const string Transfer = "تحويل";
    public const string Bank = "بنك/شبكة";
    public const string Card = "بنك / شبكة";
    public const string Credit = "آجل";

    public static IReadOnlyList<string> DefaultList { get; } = new[]
    {
        Cash,
        Transfer,
        Card,
        Credit
    };
}
