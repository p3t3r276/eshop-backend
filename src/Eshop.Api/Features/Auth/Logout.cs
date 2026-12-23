using Eshop.Api.Data;
using Microsoft.AspNetCore.Identity;

namespace Eshop.Api.Features.Auth;

public static class Logout
{
    public static void Map(IEndpointRouteBuilder api) =>
        api.MapPost("/auth/logout", async (SignInManager<EShopUser> signIn) =>
        {
            await signIn.SignOutAsync();
            return Results.NoContent();
        });
}
