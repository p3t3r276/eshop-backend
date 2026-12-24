namespace Eshop.Api.Features.Uploads;

public static class UploadEndpoints
{
    public static IEndpointRouteBuilder MapUploads(this IEndpointRouteBuilder api)
    {
        var group = api.MapGroup("/uploads").WithTags("Uploads");
        CreateSas.Map(group);
        return api;
    }
}
