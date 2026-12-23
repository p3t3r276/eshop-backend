using Eshop.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace Eshop.Api.Features.Inventory;

public static class GetInventory
{
    public record Response(Guid VariantId, string Sku, int Quantity);

    public static void Map(IEndpointRouteBuilder api) =>
        api.MapGet("/products/{id:guid}/inventory", Handle);

    private static async Task<IResult> Handle(Guid id, EshopDbContext db, CancellationToken ct)
    {
        var items = await db.Variants.AsNoTracking()
            .Where(v => v.ProductId == id)
            .OrderBy(v => v.Sku)
            .Select(v => new Response(v.Id, v.Sku, v.Inventory!.Quantity))
            .ToListAsync(ct);

        return items.Count == 0
            ? Results.Problem(statusCode: 404, title: "Product not found")
            : Results.Ok(items);
    }
}
