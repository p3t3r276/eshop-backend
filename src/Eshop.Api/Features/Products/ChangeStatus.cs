using Eshop.Api.Common;
using Eshop.Api.Data;
using Eshop.Domain.Data;
using Microsoft.EntityFrameworkCore;

namespace Eshop.Api.Features.Products;

public static class ChangeStatus
{
    public record Request(ProductStatus Status);

    public static void Map(IEndpointRouteBuilder api) => api.MapPut("/{id:guid}/status", Handle);

    private static async Task<IResult> Handle(
        Guid id, Request req, EshopDbContext db, HttpContext http, CancellationToken ct)
    {
        if (ETag.Read(http.Request, out var expectedVersion) is { } etagError)
            return etagError;
        var product = await db.Products.Include(p => p.Variants)
            .SingleOrDefaultAsync(p => p.Id == id, ct);
        if (product is null) return Results.Problem(statusCode: 404, title: "Product not found");
        if (product.Version != expectedVersion)
            return ETag.Conflict();

        product.ChangeStatus(req.Status);
        product.Touch();
        await db.SaveChangesAsync(ct);

        ETag.Write(http.Response, product.Version);
        return Results.NoContent();
    }
}
