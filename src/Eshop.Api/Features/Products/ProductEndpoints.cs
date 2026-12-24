namespace Eshop.Api.Features.Products;

public static class ProductEndpoints
{
    public static IEndpointRouteBuilder MapProducts(this IEndpointRouteBuilder api)
    {
        var group = api.MapGroup("/products").WithTags("Products");
        GetAll.Map(group);
        GetProduct.Map(group);
        CreateProduct.Map(group);
        UpdateProduct.Map(group);
        ChangeStatus.Map(group);
        AttachImage.Map(group);
        return api;
    }
}
