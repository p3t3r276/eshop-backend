using Azure;
using Azure.Storage.Blobs;
using Eshop.Api.Data;
using Microsoft.EntityFrameworkCore;
using ETag = Eshop.Api.Common.ETag;

namespace Eshop.Api.Features.Products;

public static class AttachImage
{
    private const long MaxBytes = 5 * 1024 * 1024;
    private static readonly string[] AllowedTypes = ["image/jpeg", "image/png", "image/webp"];

    public record Request(string BlobName);

    public static void Map(IEndpointRouteBuilder api) => api.MapPut("/{id:guid}/image", Handle);

    private static async Task<IResult> Handle(
        Guid id, Request req, EshopDbContext db, BlobServiceClient service,
        HttpContext http, CancellationToken ct)
    {
        if (ETag.Read(http.Request, out var expected) is { } etagError) return etagError;

        if (Path.GetFileName(req.BlobName) != req.BlobName
            || !Guid.TryParse(Path.GetFileNameWithoutExtension(req.BlobName), out _))
            return Results.Problem(statusCode: 400, title: "Invalid file name");

        try
        {
            var blob = service.GetBlobContainerClient(ProductImages.Container)
                .GetBlobClient(req.BlobName);
            var props = (await blob.GetPropertiesAsync(cancellationToken: ct)).Value;
            if (props.ContentLength > MaxBytes || !AllowedTypes.Contains(props.ContentType))
                return Results.Problem(statusCode: 400, title: "Image exceeds 5 MB or has an unsupported type");
        }
        catch (RequestFailedException e) when (e.Status == 404)
        {
            return Results.Problem(statusCode: 400, title: "This file has not been uploaded");
        }

        var product = await db.Products.SingleOrDefaultAsync(p => p.Id == id, ct);
        if (product is null) return Results.Problem(statusCode: 404, title: "Product not found");
        if (product.Version != expected) return ETag.Conflict();

        product.ImageBlobName = req.BlobName;
        product.Touch();
        await db.SaveChangesAsync(ct);

        ETag.Write(http.Response, product.Version);
        return Results.NoContent();
    }
}
