using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Testcontainers.PostgreSql;

namespace Eshop.IntegrationTests;

public class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private const string Email = "admin@test.local";
    private const string Password = "Test@12345";
    private readonly PostgreSqlContainer _db =
        new PostgreSqlBuilder("postgres:17").Build();

    public HttpClient Client { get; private set; } = null!;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Default", _db.GetConnectionString());
        builder.UseSetting("Seed:AdminEmail", Email);
        builder.UseSetting("Seed:AdminPassword", Password);
    }

    public HttpClient CreateHttpsClient() =>
        CreateClient(new() { BaseAddress = new Uri("https://localhost") });
    async Task IAsyncLifetime.InitializeAsync()
    {
        await _db.StartAsync();
        Client = CreateHttpsClient();
        var login = await Client.PostAsJsonAsync(
            "/api/v1/auth/login", new { email = Email, password = Password });
        login.EnsureSuccessStatusCode();
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await base.DisposeAsync();
        await _db.DisposeAsync();
    }
}
