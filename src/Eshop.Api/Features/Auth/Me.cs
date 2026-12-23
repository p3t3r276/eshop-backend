using System.Security.Claims;

namespace Eshop.Api.Features.Auth;

public static class Me
{
    public record Response(string Email);

    public static void Map(IEndpointRouteBuilder api) =>
        api.MapGet("/auth/me", (ClaimsPrincipal user) =>
            Results.Ok(new Response(user.Identity!.Name!)));
}
