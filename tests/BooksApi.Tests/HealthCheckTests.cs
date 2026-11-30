using System.Net;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace BooksApi.Tests;

public class HealthCheckTests : IClassFixture<TestAppFactory>, IDisposable
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly TestAppFactory _factory;
    private readonly HttpClient _client;

    public HealthCheckTests(TestAppFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    public void Dispose() => _factory.MongoStatus = HealthStatus.Healthy;

    [Theory]
    [InlineData("/health")]
    [InlineData("/health/live")]
    [InlineData("/health/ready")]
    public async Task AllEndpoints_ReturnHealthy_WhenMongoIsUp(string path)
    {
        var response = await _client.GetAsync(path, Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync(Ct));
    }

    [Fact]
    public async Task Ready_Returns503_WhenMongoIsDown()
    {
        _factory.MongoStatus = HealthStatus.Unhealthy;

        var ready = await _client.GetAsync("/health/ready", Ct);
        var all = await _client.GetAsync("/health", Ct);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, ready.StatusCode);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, all.StatusCode);
    }

    [Fact]
    public async Task Live_StaysHealthy_WhenMongoIsDown()
    {
        // liveness must not depend on MongoDB, otherwise k8s would restart pods during a DB outage
        _factory.MongoStatus = HealthStatus.Unhealthy;

        var response = await _client.GetAsync("/health/live", Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
