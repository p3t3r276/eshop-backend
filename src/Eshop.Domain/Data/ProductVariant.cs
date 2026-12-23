using System.Text.Json;
using Eshop.Shared;

namespace Eshop.Domain.Data;

public class ProductVariant
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid ProductId { get; init; }
    public required string Sku { get; set; }
    public JsonElement Options { get; set; }
    public decimal Price { get; set; }
    public bool IsActive { get; set; } = true;

    public Inventory? Inventory { get; init; }

    public static string NormalizeSku(string sku) => sku.Trim().ToUpperInvariant();

    public static JsonElement NormalizeOptions(IReadOnlyDictionary<string, string>? options)
    {
        var normalized = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var (key, value) in options ?? new Dictionary<string, string>())
        {
            if (!normalized.TryAdd(key.Trim().ToLowerInvariant(), value.Trim().ToUpperInvariant()))
                throw new DomainException($"Option '{key}' bị lặp");
        }
        return JsonSerializer.SerializeToElement(normalized);
    }
}