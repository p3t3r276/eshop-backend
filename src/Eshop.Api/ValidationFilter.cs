using FluentValidation;

public class ValidationFilter<T>(IValidator<T> validator) : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(
        EndpointFilterInvocationContext ctx, EndpointFilterDelegate next)
    {
        var request = ctx.Arguments.OfType<T>().First();
        var result = await validator.ValidateAsync(request, ctx.HttpContext.RequestAborted);

        return result.IsValid
            ? await next(ctx)
            : Results.ValidationProblem(result.ToDictionary());
    }
}