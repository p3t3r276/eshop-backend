using System.Text.Json;
using Eshop.Api.Common;
using Eshop.Api.Data;
using Eshop.Domain.Data;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace Eshop.Api.Features.Products;

public static class UpdateProduct
{
    public record Request(
        string Name, string? Description, JsonElement Attributes, List<VariantInput> Variants);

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
        api.MapPut("/{id:guid}", Handle).AddEndpointFilter<ValidationFilter<Request>>();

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

        var definitions = await db.AttributeDefinitions.AsNoTracking()
            .Where(a => a.CategoryId == product.CategoryId)
            .ToDictionaryAsync(a => a.Key, ct);
        if (AttributeValidator.Validate(req.Attributes, definitions) is { } error)
            return AttributeValidator.Problem(error);

        var sentVariantIds = req.Variants.Where(v => v.Id is not null).Select(v => v.Id!.Value).ToList();
        if (sentVariantIds.Count != product.Variants.Count
            || !sentVariantIds.ToHashSet().SetEquals(product.Variants.Select(v => v.Id)))
            return Results.Problem(statusCode: 400,
                title: "All existing variants must be sent. To stop selling one, set isActive = false");

        product.Name = req.Name.Trim();
        product.Description = req.Description?.Trim();
        product.Attributes = req.Attributes;

        foreach (var input in req.Variants)
        {
            var sku = ProductVariant.NormalizeSku(input.Sku);
            var options = ProductVariant.NormalizeOptions(input.Options);

            if (input.Id is null)
            {
                product.Variants.Add(new ProductVariant
                {
                    Sku = sku, Options = options, Price = input.Price,
                    IsActive = input.IsActive, Inventory = new()
                });
                continue;
            }

            var variant = product.Variants.Single(v => v.Id == input.Id);
            variant.Sku = sku;
            variant.Options = options;
            variant.Price = input.Price;
            variant.IsActive = input.IsActive;
        }

        product.EnsureValid();

        product.Touch();
        await db.SaveChangesAsync(ct);

        ETag.Write(http.Response, product.Version);
        return Results.NoContent();
    }
}
