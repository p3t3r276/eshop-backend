namespace Eshop.Api.Features.Inventory;

public static class InventoryEndpoints
{
    public static IEndpointRouteBuilder MapInventory(this IEndpointRouteBuilder api)
    {
        var group = api.MapGroup("").WithTags("Inventory");
        GetInventory.Map(group);
        AdjustStock.Map(group);
        return api;
    }
}
