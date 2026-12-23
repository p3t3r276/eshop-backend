using Eshop.Domain;
using Eshop.Domain.Data;
using Eshop.Shared;

namespace Eshop.UnitTests;

public class ProductTests
{
    private static Product NewProduct(bool variantActive) => new()
    {
        Name = "T-shirt",
        Variants = { new ProductVariant { Sku = "TEE-M", Price = 100_000, IsActive = variantActive } }
    };

    [Fact]
    public void Cannot_activate_without_active_variant()
    {
        var product = NewProduct(variantActive: false);
        Assert.Throws<DomainException>(() => product.ChangeStatus(ProductStatus.Active));
    }

    [Fact]
    public void Cannot_go_from_archived_to_active()
    {
        var product = NewProduct(variantActive: true);
        product.ChangeStatus(ProductStatus.Archived);
        Assert.Throws<DomainException>(() => product.ChangeStatus(ProductStatus.Active));
    }

    [Fact]
    public void Options_are_equal_after_normalizing()
    {
        var a = ProductVariant.NormalizeOptions(new Dictionary<string, string> { ["Size"] = " m " });
        var b = ProductVariant.NormalizeOptions(new Dictionary<string, string> { ["size"] = "M" });
        Assert.Equal(a.GetRawText(), b.GetRawText());
    }
}
