using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Eshop.Domain;
using Eshop.Domain.Data;

namespace Eshop.Api.Data;

public class EshopDbContext(DbContextOptions<EshopDbContext> options): IdentityDbContext<EShopUser>(options)
{
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<AttributeDefinition> AttributeDefinitions => Set<AttributeDefinition>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<ProductVariant> Variants => Set<ProductVariant>();
    public DbSet<Inventory> Inventory => Set<Inventory>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ApplyConfigurationsFromAssembly(typeof(EshopDbContext).Assembly);
    }
}

public class EShopUser : IdentityUser;
