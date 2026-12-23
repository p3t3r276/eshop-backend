using FluentValidation;

namespace Eshop.Api.Features.Products;

public record VariantInput(Guid? Id, string Sku, Dictionary<string, string>? Options, decimal Price, bool IsActive = true);

public class VariantInputValidator: AbstractValidator<VariantInput>
{
    public VariantInputValidator()
    {
        RuleFor(x => x.Sku).NotEmpty().MaximumLength(64);
        RuleFor(x => x.Price).GreaterThan(0).LessThan(1_000_000_000)
            .Must(p => p == decimal.Truncate(p)).WithMessage("VND price must be a whole number");;
        RuleForEach(x => x.Options)
            .Must(o => !string.IsNullOrWhiteSpace(o.Key) && !string.IsNullOrWhiteSpace(o.Value))
            .WithMessage("Option key and value must not be empty");;
    }
}
