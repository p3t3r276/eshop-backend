using Eshop.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace Eshop.Api.Features.Categories;

public static class GetAll
{
    public record AttributeDto(string Key, string Label, string DataType, List<string> Options);
    public record Response(Guid Id, string Name, List<AttributeDto> Attributes);

    public static void Map(IEndpointRouteBuilder api) => api.MapGet("/", Handle);

    private static async Task<IResult> Handle(EshopDbContext db, CancellationToken ct = default)
    {
        var items = await db.Categories.AsNoTracking()
        .OrderBy(c => c.Name)
        .Select(c => new Response(c.Id, c.Name, c.Attributes
            .OrderBy(a => a.Key)
            .Select(a => new AttributeDto(a.Key, a.Label, a.DataType, a.Options))
            .ToList()))
        .ToListAsync(ct);

        return Results.Ok(items);
    }

}