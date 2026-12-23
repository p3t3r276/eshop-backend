using Eshop.Api.Data;
using Eshop.Domain.Data;
using Microsoft.EntityFrameworkCore;

namespace Eshop.Api.Features.Products;

public static class GetAll
{
    public record Item(Guid Id, string Name, string Category, ProductStatus Status, decimal? PriceFrom, int TotalStock, string? ImageUrl);

    public record Response(List<Item> Items, int Page, int PageSize, int TotalCount);

    public static void Map(IEndpointRouteBuilder api) => api.MapGet("/", Handle);

    private static async Task<IResult> Handle(
        EshopDbContext db, IConfiguration config, CancellationToken ct,
        string? q = null, Guid? categoryId = null, ProductStatus? status = null,
        int page = 1, int pageSize = 20)
    {
        pageSize = Math.Clamp(pageSize, 1, 100);
        var query = db.Products.AsNoTracking();

        if (categoryId is not null)
            query = query.Where(p => p.CategoryId == categoryId);

        if (status is not null)
            query = query.Where(p => p.Status == status);

        if (!string.IsNullOrWhiteSpace(q))
        {
            var name = $"%{EscapeLike(q.Trim())}%";
            var sku = ProductVariant.NormalizeSku(q);
            query = query.Where(p => EF.Functions.ILike(p.Name, name) || p.Variants.Any(p => p.Sku.StartsWith(sku)));
        }
        
        var totalCount = await query.CountAsync(ct);
    
        var rows = await query
            .OrderByDescending(p => p.CreatedAt).ThenByDescending(p => p.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(p => new
            {
                p.Id, p.Name, Category = p.Category!.Name, p.Status, p.ImageBlobName,
                PriceFrom = p.Variants.Where(v => v.IsActive).Min(v => (decimal?)v.Price),
                TotalStock = p.Variants.Sum(v => v.Inventory!.Quantity)
            })
            .ToListAsync(ct);
            
        return Results.Ok(new Response(
                rows.Select(p => new Item(p.Id, p.Name, p.Category, p.Status,
                    p.PriceFrom, p.TotalStock, ProductImages.Url(config, p.ImageBlobName))).ToList(),
                page, pageSize, totalCount));
    }
    
    private static string EscapeLike(string s) =>
        s.Replace(@"\", @"\\").Replace("%", @"\%").Replace("_", @"\_");
}
