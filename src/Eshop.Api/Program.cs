using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Azure.Identity;
using Azure.Storage.Blobs;
using Eshop.Api.Common;
using Eshop.Api.Data;
using Eshop.Api.Features.Auth;
using Eshop.Api.Features.Categories;
using Eshop.Api.Features.Inventory;
using Eshop.Api.Features.Products;
using Eshop.Api.Features.Uploads;
using FluentValidation;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddEndpointsApiExplorer();

builder.Services.AddAuthorization();
builder.Services.AddAuthentication();
builder.Services.AddOpenApi();

builder.Services.AddDbContext<EshopDbContext>(o =>
    o.UseNpgsql(builder.Configuration.GetConnectionString("Default")));

builder.Services.AddSingleton(_ =>
{
    var connectionString = builder.Configuration["Storage:ConnectionString"];
    return string.IsNullOrEmpty(connectionString)
        ? new BlobServiceClient(new Uri(builder.Configuration["Storage:BlobEndpoint"]!), new DefaultAzureCredential())
        : new BlobServiceClient(connectionString);
});

builder.Services.AddIdentity<EShopUser, IdentityRole>()
    .AddEntityFrameworkStores<EshopDbContext>();

builder.Services.ConfigureApplicationCookie(o =>
{
    o.Cookie.HttpOnly = true;
    o.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    o.Cookie.SameSite = SameSiteMode.Strict;
    o.Events.OnRedirectToLogin = ctx =>
    {
        ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
        return Task.CompletedTask;
    };
    o.Events.OnRedirectToAccessDenied = ctx =>
    {
        ctx.Response.StatusCode = StatusCodes.Status403Forbidden;
        return Task.CompletedTask;
    };
});

builder.Services.AddValidatorsFromAssemblyContaining<Program>();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.ConfigureHttpJsonOptions(o =>
    o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddHealthChecks();

builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.AddPolicy("login", ctx => PerIp(ctx, 5));
    o.AddPolicy("uploads", ctx => PerIp(ctx, 20));
});

builder.Host.UseSerilog((context, services, configuration) =>
    {
        configuration
#if DEBUG
        .MinimumLevel.Debug()
#else
        .MinimumLevel.Information()
#endif
        .ReadFrom.Configuration(context.Configuration)
        .ReadFrom.Services(services);
    });

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
} else
{
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.MapHealthChecks("/health").AllowAnonymous();

var api = app.MapGroup("/api/v1").RequireAuthorization(p => p.RequireRole("Admin"));

api.MapAuth()
    .MapCategories()
    .MapProducts()
    .MapInventory()
    .MapUploads();

app.Map("/api/{**rest}", () => Results.Problem(statusCode: 404, title: "API endpoint not found"));

await using (var scope = app.Services.CreateAsyncScope())
{
    await scope.ServiceProvider.GetRequiredService<EshopDbContext>().Database.MigrateAsync();
    await DataSeeder.SeedAsync(scope.ServiceProvider);
}

app.Run();

static RateLimitPartition<string> PerIp(HttpContext ctx, int permits) =>
    RateLimitPartition.GetFixedWindowLimiter(
        ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = permits,
            Window = TimeSpan.FromMinutes(1)
        });
