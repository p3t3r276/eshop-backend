using System.Text.Json;
using Eshop.Api.Common;
using Eshop.Api.Data;
using Eshop.Domain.Data;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace Eshop.Api.Features.Products;

public static class CreateProduct
{
    public record Request(
        Guid CategoryId, string Name, string? Description,
        JsonElement Attributes, List<VariantInput> Variants);

    public record Response(Guid Id);

    public class Validator : AbstractValidator<Request>
    {
        public Validator()
        {
            RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
            RuleFor(x => x.Description).MaximumLength(2000);
            RuleFor(x => x.Variants).NotEmpty();
            RuleForEach(x => x.Variants).SetValidator(new VariantInputValidator());
        }
    }

    public static void Map(IEndpointRouteBuilder api) =>
        api.MapPost("/", Handle).AddEndpointFilter<ValidationFilter<Request>>();

    private static async Task<IResult> Handle(
        Request req, EshopDbContext db, HttpResponse response, CancellationToken ct)
    {
        if (!await db.Categories.AnyAsync(c => c.Id == req.CategoryId, ct))
            return Results.Problem(statusCode: 400, title: "Category does not exist");

        var definitions = await db.AttributeDefinitions.AsNoTracking()
            .Where(a => a.CategoryId == req.CategoryId)
            .ToDictionaryAsync(a => a.Key, ct);
        if (AttributeValidator.Validate(req.Attributes, definitions) is { } error)
            return AttributeValidator.Problem(error);

        var product = new Product
        {
            CategoryId = req.CategoryId,
            Name = req.Name.Trim(),
            Description = req.Description?.Trim(),
            Attributes = req.Attributes
        };
        foreach (var v in req.Variants)
        {
            product.Variants.Add(new ProductVariant
            {
                Sku = ProductVariant.NormalizeSku(v.Sku),
                Options = ProductVariant.NormalizeOptions(v.Options),
                Price = v.Price,
                IsActive = v.IsActive,
                Inventory = new()
            });
        }

        db.Products.Add(product);
        await db.SaveChangesAsync(ct);

        ETag.Write(response, product.Version);
        return Results.Created($"/api/v1/products/{product.Id}", new Response(product.Id));
    }
}
