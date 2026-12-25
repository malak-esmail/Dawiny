using Dawiny.BuildingBlocks.Common;
using Pharmacy.Domain.Enums;

namespace Pharmacy.Domain.Entities;

public class InventoryLog : BaseEntity
{
    public Guid InventoryId { get; private set; }
    public int ChangeQuantity { get; private set; }
    public int StockAfter { get; private set; }
    public InventoryChangeType ChangeType { get; private set; }
    public InventoryChangeSource Source { get; private set; }
    public Guid? ActorUserId { get; private set; }
    public Guid? OrderId { get; private set; }

    public BranchInventory Inventory { get; private set; } = null!;

    private InventoryLog() { }

    public static InventoryLog Create(
        Guid inventoryId,
        int changeQuantity,
        int stockAfter,
        InventoryChangeType changeType,
        InventoryChangeSource source,
        Guid? actorUserId = null,
        Guid? orderId = null)
    {
        return new InventoryLog
        {
            InventoryId = inventoryId,
            ChangeQuantity = changeQuantity,
            StockAfter = Math.Max(0, stockAfter),
            ChangeType = changeType,
            Source = source,
            ActorUserId = actorUserId,
            OrderId = orderId
        };
    }
}
