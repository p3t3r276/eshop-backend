using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Eshop.IntegrationTests;

public class ProductApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client = factory.Client;

    [Fact]
    public async Task Fifty_requests_for_ten_items_never_oversell()
    {
        var (productId, _) = await CreateProductAsync();
        var variantId = (await GetInventoryAsync(productId)).GetProperty("variantId").GetGuid();
        var url = $"/api/v1/variants/{variantId}/stock-adjustments";
        (await _client.PostAsJsonAsync(url, new { delta = 10 })).EnsureSuccessStatusCode();

        var responses = await Task.WhenAll(
            Enumerable.Range(0, 50).Select(_ => _client.PostAsJsonAsync(url, new { delta = -1 })));

        Assert.Equal(10, responses.Count(r => r.StatusCode == HttpStatusCode.NoContent));
        Assert.Equal(40, responses.Count(r => r.StatusCode == HttpStatusCode.Conflict));
        Assert.Equal(0, (await GetInventoryAsync(productId)).GetProperty("quantity").GetInt32());
    }

    [Fact]
    public async Task Second_editor_with_stale_version_gets_412()
    {
        var (id, sku) = await CreateProductAsync();
        var product = await _client.GetFromJsonAsync<JsonElement>($"/api/v1/products/{id}");
        var variantId = product.GetProperty("variants")[0].GetProperty("id").GetGuid();

        Task<HttpResponseMessage> SaveAsync(string name)
        {
            var request = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/products/{id}")
            {
                Content = JsonContent.Create(new
                {
                    name,
                    attributes = new { material = "cotton" },
                    variants = new[] { new { id = variantId, sku, price = 150_000 } }
                })
            };
            request.Headers.TryAddWithoutValidation("If-Match", "\"1\"");
            return _client.SendAsync(request);
        }

        var responses = await Task.WhenAll(SaveAsync("Editor A"), SaveAsync("Editor B"));

        Assert.Single(responses, r => r.StatusCode == HttpStatusCode.NoContent);
        Assert.Single(responses, r => r.StatusCode == HttpStatusCode.PreconditionFailed);
    }

    [Fact]
    public async Task Anonymous_user_gets_401()
    {
        var response = await factory.CreateHttpsClient().GetAsync("/api/v1/products");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private async Task<(Guid Id, string Sku)> CreateProductAsync()
    {
        var categories = await _client.GetFromJsonAsync<JsonElement>("/api/v1/categories");
        var categoryId = categories.EnumerateArray()
            .Single(c => c.GetProperty("name").GetString() == "Shirts").GetProperty("id").GetGuid();
        var sku = $"T-{Guid.NewGuid():N}".ToUpperInvariant();

        var response = await _client.PostAsJsonAsync("/api/v1/products", new
        {
            categoryId,
            name = "Test shirt",
            attributes = new { material = "cotton" },
            variants = new[] { new { sku, price = 100_000 } }
        });
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        return (body.GetProperty("id").GetGuid(), sku);
    }

    private async Task<JsonElement> GetInventoryAsync(Guid productId) =>
        (await _client.GetFromJsonAsync<JsonElement>($"/api/v1/products/{productId}/inventory"))[0];
}
