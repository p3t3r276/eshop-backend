using Eshop.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace Eshop.Api.Features.Inventory;

public static class AdjustStock
{
    public record Request(int Delta);

    public static void Map(IEndpointRouteBuilder api) =>
        api.MapPost("/variants/{id:guid}/stock-adjustments", Handle);

    private static async Task<IResult> Handle(
        Guid id, Request req, EshopDbContext db, CancellationToken ct)
    {
        if (req.Delta is 0 or < -10_000 or > 10_000)
            return Results.Problem(statusCode: 400, title: "Delta must be non-zero and between -10,000 and 10,000");

        var changed = await db.Inventory
            .Where(i => i.VariantId == id && i.Quantity + req.Delta >= 0)
            .ExecuteUpdateAsync(s => s
                .SetProperty(i => i.Quantity, i => i.Quantity + req.Delta)
                .SetProperty(i => i.UpdatedAt, DateTimeOffset.UtcNow), ct);
        if (changed == 1) return Results.NoContent();

        return await db.Inventory.AnyAsync(i => i.VariantId == id, ct)
            ? Results.Problem(statusCode: 409, title: "Insufficient stock")
            : Results.Problem(statusCode: 404, title: "Variant not found");
    }
}
