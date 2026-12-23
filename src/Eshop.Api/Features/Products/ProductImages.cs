namespace Eshop.Api.Features.Products;

public static class ProductImages
{
    public const string Container = "product-images";

    public static string? Url(IConfiguration config, string? blobName) =>
        blobName is null
            ? null
            : $"{config["Storage:BlobEndpoint"]?.TrimEnd('/')}/{Container}/{blobName}";
}
