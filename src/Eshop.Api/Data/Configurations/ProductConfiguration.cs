using System.Text.Json;
using Eshop.Domain;
using Eshop.Domain.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Eshop.Api.Data.Configurations;

public class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> b)
    {
        b.ToTable("products");
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Name).HasMaxLength(200);
        b.Property(x => x.Description).HasMaxLength(2000);
        b.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
        b.Property(x => x.Attributes).HasColumnType("jsonb");
        b.Property(x => x.Version).IsConcurrencyToken();

        b.HasOne(x => x.Category).WithMany()
            .HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.Restrict);

        b.HasIndex(x => new { x.CreatedAt, x.Id }).IsDescending();
        b.HasIndex(x => new { x.Status, x.CategoryId });
    }
}

public class ProductVariantConfiguration : IEntityTypeConfiguration<ProductVariant>
{
    public void Configure(EntityTypeBuilder<ProductVariant> b)
    {
        b.ToTable("product_variants", t =>
            t.HasCheckConstraint("ck_variants_price", "\"Price\" > 0"));

        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Sku).HasMaxLength(64);
        b.Property(x => x.Options)
            .HasConversion(
                v => v.GetRawText(),
                s => JsonSerializer.Deserialize<JsonElement>(s, JsonSerializerOptions.Default),
                new ValueComparer<JsonElement>(
                    (a, b) => JsonElement.DeepEquals(a, b),
                    v => 0,
                    v => v.Clone()))
            .HasColumnType("jsonb");
        b.Property(x => x.Price).HasPrecision(12, 0);

        b.HasIndex(x => x.Sku).IsUnique();
        b.HasIndex(x => new { x.ProductId, x.Options }).IsUnique();

        b.HasOne<Product>().WithMany(x => x.Variants).HasForeignKey(x => x.ProductId);
        b.HasOne(x => x.Inventory).WithOne()
            .HasForeignKey<Inventory>(x => x.VariantId);
    }
}

public class InventoryConfiguration : IEntityTypeConfiguration<Inventory>
{
    public void Configure(EntityTypeBuilder<Inventory> b)
    {
        b.ToTable("inventory", t =>
            t.HasCheckConstraint("ck_inventory_quantity", "\"Quantity\" >= 0"));
        b.HasKey(x => x.VariantId);
        b.Property(x => x.VariantId).ValueGeneratedNever();
    }
}
