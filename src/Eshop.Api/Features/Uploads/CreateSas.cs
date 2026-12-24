using Azure.Storage.Blobs;
using Azure.Storage.Sas;
using Eshop.Api.Features.Products;

namespace Eshop.Api.Features.Uploads;

public static class CreateSas
{
    public record Request(string ContentType);
    public record Response(string BlobName, Uri UploadUrl);

    public static void Map(IEndpointRouteBuilder api) =>
        api.MapPost("/sas", Handle).RequireRateLimiting("uploads");

    private static async Task<IResult> Handle(
        Request req, BlobServiceClient service, CancellationToken ct)
    {
        var ext = req.ContentType switch
        {
            "image/jpeg" => ".jpg",
            "image/png" => ".png",
            "image/webp" => ".webp",
            _ => null
        };
        if (ext is null) return Results.Problem(statusCode: 400, title: "Only JPG, PNG and WebP are allowed");

        var blobName = $"{Guid.NewGuid()}{ext}";
        var blob = service.GetBlobContainerClient(ProductImages.Container).GetBlobClient(blobName);
        var expires = DateTimeOffset.UtcNow.AddMinutes(10);
        var sas = new BlobSasBuilder(BlobSasPermissions.Create, expires)
        {
            BlobContainerName = ProductImages.Container,
            BlobName = blobName,
            Resource = "b"
        };

        if (blob.CanGenerateSasUri)
            return Results.Ok(new Response(blobName, blob.GenerateSasUri(sas)));

        var key = await service.GetUserDelegationKeyAsync(null, expires, ct);
        var url = new BlobUriBuilder(blob.Uri)
        {
            Sas = sas.ToSasQueryParameters(key.Value, service.AccountName)
        }.ToUri();
        return Results.Ok(new Response(blobName, url));
    }
}
