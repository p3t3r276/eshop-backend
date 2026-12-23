using Eshop.Api.Data;
using FluentValidation;
using Microsoft.AspNetCore.Identity;

namespace Eshop.Api.Features.Auth;

public static class Login
{
    public record Request(string Email, string Password);

    public class Validator: AbstractValidator<Request>
    {
        public Validator()
        {
            RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(256);
            RuleFor(x => x.Password).NotEmpty().MaximumLength(128);
        }
    }

    public static void Map(IEndpointRouteBuilder api) =>
        api.MapPost("/auth/login", Handle)
            .AddEndpointFilter<ValidationFilter<Request>>()
            .AllowAnonymous()
            .RequireRateLimiting("login");

    private static async Task<IResult> Handle(Request req, SignInManager<EShopUser> signIn)
    {
        var result = await signIn.PasswordSignInAsync(
            req.Email, req.Password, isPersistent: false, lockoutOnFailure: false);

        return result.Succeeded
            ? Results.NoContent()
            : Results.Problem(statusCode: 401, title: "Wrong email or password");
    }
}
