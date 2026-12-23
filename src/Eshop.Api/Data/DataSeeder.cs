using System.Text.Json;
using Eshop.Domain;
using Eshop.Domain.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Eshop.Api.Data;

public static class DataSeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        await SeedAdminAsync(services);
        await SeedCatalogAsync(services.GetRequiredService<EshopDbContext>());
    }

    private static async Task SeedAdminAsync(IServiceProvider services)
    {
        var config = services.GetRequiredService<IConfiguration>();
        var users = services.GetRequiredService<UserManager<EShopUser>>();
        var roles = services.GetRequiredService<RoleManager<IdentityRole>>();

        var email = config["Seed:AdminEmail"]
            ?? throw new InvalidOperationException("Missing configuration Seed:AdminEmail");
        var password = config["Seed:AdminPassword"]
            ?? throw new InvalidOperationException("Missing configuration Seed:AdminPassword");

        if (!await roles.RoleExistsAsync("Admin"))
            Check(await roles.CreateAsync(new IdentityRole("Admin")));

        if (await users.FindByNameAsync(email) is not null) return;

        var admin = new EShopUser { UserName = email, Email = email };
        Check(await users.CreateAsync(admin, password));
        Check(await users.AddToRoleAsync(admin, "Admin"));
    }

    private static async Task SeedCatalogAsync(EshopDbContext db)
    {
        if (await db.Categories.AnyAsync()) return;

        var shirts = new Category { Name = "Shirts" };
        shirts.Attributes.Add(new() { Key = "material", Label = "Material", DataType = "text" });
        shirts.Attributes.Add(new()
        {
            Key = "neck", Label = "Neck style", DataType = "select", Options = ["round", "v", "polo"]
        });

        var shoes = new Category { Name = "Shoes" };
        shoes.Attributes.Add(new() { Key = "heel_cm", Label = "Heel height (cm)", DataType = "number" });
        shoes.Attributes.Add(new() { Key = "waterproof", Label = "Waterproof", DataType = "boolean" });

        db.Categories.AddRange(shirts, shoes);
        db.Products.AddRange(
            Sample(shirts, "Basic T-shirt", new { material = "cotton", neck = "round" }, "TEE", 199_000),
            Sample(shirts, "Polo shirt", new { material = "cotton", neck = "polo" }, "POLO", 349_000),
            Sample(shoes, "Sneakers", new { heel_cm = 3, waterproof = false }, "SNK", 899_000));

        await db.SaveChangesAsync();
    }

    private static Product Sample(
        Category category, string name, object attributes, string sku, decimal price)
    {
        var product = new Product
        {
            CategoryId = category.Id,
            Name = name,
            Attributes = JsonSerializer.SerializeToElement(attributes)
        };
        foreach (var size in new[] { "M", "L" })
        {
            product.Variants.Add(new ProductVariant
            {
                Sku = $"{sku}-{size}",
                Price = price,
                Options = ProductVariant.NormalizeOptions(
                    new Dictionary<string, string> { ["size"] = size, ["color"] = "black" }),
                Inventory = new Inventory { Quantity = 20 }
            });
        }
        product.ChangeStatus(ProductStatus.Active);
        return product;
    }

    private static void Check(IdentityResult result)
    {
        if (!result.Succeeded)
            throw new InvalidOperationException(
                string.Join("; ", result.Errors.Select(e => e.Description)));
    }
}
