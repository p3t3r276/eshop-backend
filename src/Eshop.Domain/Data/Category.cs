namespace Eshop.Domain;

public class Category
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public required string Name { get; set; }
    public List<AttributeDefinition> Attributes { get; } = [];
}

public class AttributeDefinition
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid CategoryId { get; init; }
    public required string Key { get; init; }
    public required string Label { get; set; }

    /// <summary>text, number, boolean or select</summary>
    public required string DataType { get; init; }

    public List<string> Options { get; init; } = [];
}