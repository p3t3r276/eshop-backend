using System.Text.Json;
using Eshop.Domain;

namespace Eshop.Api.Features.Products;

public static class AttributeValidator
{
    public static string? Validate(JsonElement attributes, IReadOnlyDictionary<string, AttributeDefinition> definitions)
    {
        if (attributes.ValueKind != JsonValueKind.Object) return "attributes must be object";

        foreach(var attr in attributes.EnumerateObject())
        {
            if (!definitions.TryGetValue(attr.Name, out var def))
                return $"This category has no attribute '{attr.Name}'";

            var kind = attr.Value.ValueKind;
            var valid = def.DataType switch
            {
                "text" => kind == JsonValueKind.String,
                "number" => kind == JsonValueKind.Number,
                "boolean" => kind is JsonValueKind.True or JsonValueKind.False,
                "select" => kind == JsonValueKind.String
                            && def.Options.Contains(attr.Value.GetString()!),
                _ => false
            };

            if (!valid) return $"'{attr.Name} is invalid, expected type {def.DataType}";
        }
        return null;
    }

    public static IResult Problem(string error) => Results.ValidationProblem(new Dictionary<string, string[]> { ["attributes"] = [error] });
}
