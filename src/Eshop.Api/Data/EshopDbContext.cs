using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;

namespace Eshop.Api.Data;

public class EshopDbContext(DbContextOptions<EshopDbContext> options): IdentityDbContext<EShopUser>(options)
{
    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
    }
}

public class EShopUser : IdentityUser;
