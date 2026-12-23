namespace Eshop.Api.Features.Auth;

public static class AuthEndpoints
{
    public static IEndpointRouteBuilder MapAuth(this IEndpointRouteBuilder api)
    {
        var group = api.MapGroup("/auth").WithTags("Auth");

        Login.Map(group);
        Logout.Map(group);
        Me.Map(group);

        return api;
    }
}