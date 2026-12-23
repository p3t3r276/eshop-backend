using System.Text.Json;
using Eshop.Shared;

namespace Eshop.Domain.Data;

public enum ProductStatus { Draft = 0, Active = 1, Archived = 2 }

public class Product
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid CategoryId { get; init; }
    public Category? Category { get; init; }
    public required string Name { get; set; }
    public string? Description { get; set; }
    public ProductStatus Status { get; private set; } = ProductStatus.Draft;
    public JsonElement Attributes { get; set; }
    public string? ImageBlobName { get; set; }
    public int Version { get; private set; } = 1;
    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; private set; } = DateTimeOffset.UtcNow;
    public List<ProductVariant> Variants { get; } = [];

    public void ChangeStatus(ProductStatus next)
    {
        var allowed = (Status, next) is
            (ProductStatus.Draft, ProductStatus.Active) or
            (ProductStatus.Active, ProductStatus.Draft) or
            (ProductStatus.Draft or ProductStatus.Active, ProductStatus.Archived) or
            (ProductStatus.Archived, ProductStatus.Draft);

        if (!allowed)
            throw new DomainException($"Cannot change status from {Status} to {next}");

        Status = next;
        EnsureValid();
    }

    public void EnsureValid()
    {
        if (Status == ProductStatus.Active && !Variants.Any(v => v.IsActive))
            throw new DomainException("An active product must have at least one active variant");
    }
    public void Touch()
    {
        Version++;
        UpdatedAt = DateTimeOffset.UtcNow;
    }
}
