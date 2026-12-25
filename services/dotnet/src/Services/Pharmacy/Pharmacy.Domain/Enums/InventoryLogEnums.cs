namespace Pharmacy.Domain.Enums;

public enum InventoryChangeType
{
    InitialStock = 1,
    ManualRestock = 2,
    ManualAdjustment = 3,
    OrderReserved = 4,
    OrderCommitted = 5,
    OrderReleased = 6
}

public enum InventoryChangeSource
{
    Dashboard = 1,
    OrderCheckout = 2,
    OrderCancellation = 3,
    System = 4,
    ExternalIntegration = 5
}
