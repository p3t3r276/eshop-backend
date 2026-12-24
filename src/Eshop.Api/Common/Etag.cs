namespace Eshop.Api.Common;

public static class ETag
{
    public static void Write(HttpResponse response, int version) =>
        response.Headers.ETag = $"\"{version}\"";

    public static IResult? Read(HttpRequest request, out int version)
    {
        version = 0;
        var value = request.Headers.IfMatch.ToString();
        if (string.IsNullOrEmpty(value))
            return Results.Problem(statusCode: 428, title: "If-Match header is required");

        return int.TryParse(value.Trim('"'), out version)
            ? null
            : Results.Problem(statusCode: 400, title: "Invalid If-Match header");
    }

    public static IResult Conflict() =>
        Results.Problem(statusCode: 412, title: "The product was modified by someone else");
}
