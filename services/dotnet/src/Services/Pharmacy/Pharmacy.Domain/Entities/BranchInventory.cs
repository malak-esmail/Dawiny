using Dawiny.BuildingBlocks.Common;

namespace Pharmacy.Domain.Entities;

public class BranchInventory : BaseEntity, ISoftDeletable
{
    public Guid BranchId { get; private set; }
    public Guid ProductId { get; private set; }
    public string ProductNameSnapshot { get; private set; } = string.Empty;
    public decimal Price { get; private set; }
    public int StockQuantity { get; private set; }
    public int ReservedQuantity { get; private set; }
    public bool IsAvailable { get; private set; }
    public bool IsDeleted { get; private set; }
    public DateTime? DeletedAt { get; private set; }

    public PharmacyBranch Branch { get; private set; } = null!;
    public StoreProduct Product { get; private set; } = null!;
    public ICollection<InventoryLog> Logs { get; private set; } = new List<InventoryLog>();

    public int AvailableQuantity => Math.Max(0, StockQuantity - ReservedQuantity);

    private BranchInventory() { }

    public static BranchInventory Create(
        Guid branchId,
        Guid productId,
        string productNameSnapshot,
        decimal price,
        int stockQuantity,
        bool? requestedAvailable = null)
    {
        var qty = Math.Max(0, stockQuantity);
        var isAvailable = qty > 0 && (requestedAvailable ?? true);

        return new BranchInventory
        {
            BranchId = branchId,
            ProductId = productId,
            ProductNameSnapshot = productNameSnapshot.Trim(),
            Price = decimal.Round(Math.Max(0m, price), 2),
            StockQuantity = qty,
            ReservedQuantity = 0,
            IsAvailable = isAvailable
        };
    }

    public void UpdateInventory(decimal price, int stockQuantity, bool? requestedAvailable = null)
    {
        if (stockQuantity < ReservedQuantity)
            throw new InvalidOperationException("Stock quantity cannot be lower than reserved quantity.");

        Price = decimal.Round(Math.Max(0m, price), 2);
        StockQuantity = stockQuantity;

        var available = AvailableQuantity;
        if (available == 0)
        {
            IsAvailable = false;
        }
        else if (requestedAvailable.HasValue)
        {
            IsAvailable = requestedAvailable.Value;
        }
        else
        {
            // Automatically reopen availability when stock becomes > 0 unless explicitly disabled
            IsAvailable = true;
        }

        Touch();
    }

    public void UpdatePrice(decimal price)
    {
        Price = decimal.Round(Math.Max(0m, price), 2);
        Touch();
    }

    public void SetAvailability(bool isAvailable)
    {
        if (isAvailable && AvailableQuantity == 0)
            throw new InvalidOperationException("Cannot mark item available when available quantity is 0.");

        IsAvailable = isAvailable;
        Touch();
    }

    public void SoftDelete()
    {
        if (IsDeleted)
            return;

        IsDeleted = true;
        DeletedAt = DateTime.UtcNow;
        IsAvailable = false;
        Touch();
    }
}
