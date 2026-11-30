using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;

namespace BooksApi.Tests;

/// <summary>Behaviour with the shipped production defaults (appsettings.json).</summary>
public class ProductionDefaultsTests(ProductionDefaultsAppFactory factory) : IClassFixture<ProductionDefaultsAppFactory>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task DeleteAll_Returns403_AndKeepsBooks()
    {
        factory.Books.Seed();

        var response = await _client.DeleteAsync("/api/Books", Ct);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(Ct);
        Assert.Equal("Bulk delete is disabled", problem!.Title);
        Assert.NotEmpty(await factory.Books.GetAllAsync());
    }

    [Theory]
    [InlineData("/api/test/LoggingLevels")]
    [InlineData("/api/test/GetAllHeaders")]
    [InlineData("/api/test/IP")]
    public async Task TestEndpoints_AreNotExposed(string path)
    {
        var response = await _client.GetAsync(path, Ct);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Swagger_DoesNotDocumentTestEndpoints()
    {
        var body = await _client.GetStringAsync("/swagger/v1/swagger.json", Ct);

        Assert.Contains("/api/Books", body);
        Assert.DoesNotContain("/api/test", body);
    }
}
