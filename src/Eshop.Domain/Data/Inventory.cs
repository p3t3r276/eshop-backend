namespace Eshop.Domain.Data;

public class Inventory
{
    public Guid VariantId { get; init; }
    public int Quantity { get; init; }
    public DateTimeOffset UpdatedAt { get; init; } = DateTimeOffset.UtcNow;
}
