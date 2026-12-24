using System.Text.Json;
using Eshop.Api.Common;
using Eshop.Api.Data;
using Eshop.Domain.Data;
using Microsoft.EntityFrameworkCore;

namespace Eshop.Api.Features.Products;

public static class GetProduct
{
    public record VariantDto(Guid Id, string Sku, JsonElement Options, decimal Price, bool IsActive);

    public record Response(
        Guid Id, Guid CategoryId, string Name, string? Description, ProductStatus Status,
        JsonElement Attributes, string? ImageUrl, int Version, List<VariantDto> Variants);

    public static void Map(IEndpointRouteBuilder api) => api.MapGet("/{id:guid}", Handle);

    private static async Task<IResult> Handle(
        Guid id, EshopDbContext db, IConfiguration config, HttpResponse response, CancellationToken ct)
    {
        var p = await db.Products.AsNoTracking()
            .Include(x => x.Variants)
            .SingleOrDefaultAsync(x => x.Id == id, ct);
        if (p is null) return Results.Problem(statusCode: 404, title: "Product not found");

        ETag.Write(response, p.Version);
        return Results.Ok(new Response(
            p.Id, p.CategoryId, p.Name, p.Description, p.Status, p.Attributes,
            ProductImages.Url(config, p.ImageBlobName), p.Version,
            p.Variants.OrderBy(v => v.Sku)
                .Select(v => new VariantDto(v.Id, v.Sku, v.Options, v.Price, v.IsActive))
                .ToList()));
    }
}
