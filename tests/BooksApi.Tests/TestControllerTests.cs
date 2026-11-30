using System.Net;
using System.Net.Http.Json;

namespace BooksApi.Tests;

public class TestControllerTests : IClassFixture<TestAppFactory>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly HttpClient _client;

    public TestControllerTests(TestAppFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task LoggingLevels_ReturnsExpectedString()
    {
        var response = await _client.GetAsync("/api/test/LoggingLevels", Ct);
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadAsStringAsync(Ct);
        Assert.Contains("api-books logging-levels", body);
    }

    [Fact]
    public async Task GetAllHeaders_ReturnsDictionary()
    {
        _client.DefaultRequestHeaders.Add("X-Test-Header", "abc123");
        var response = await _client.GetAsync("/api/test/GetAllHeaders", Ct);
        response.EnsureSuccessStatusCode();
        var headers = await response.Content.ReadFromJsonAsync<Dictionary<string, string>>(Ct);
        Assert.NotNull(headers);
        Assert.Contains(headers!, kv => kv.Key.Equals("X-Test-Header", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task QueryString_EchoesParameter()
    {
        var response = await _client.GetAsync("/api/test/QueryString?querystring=hello", Ct);
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadAsStringAsync(Ct);
        Assert.Equal("query testing: hello", body);
    }

    [Theory]
    [InlineData(2, 3, 5)]
    [InlineData(-1, 1, 0)]
    [InlineData(100, 200, 300)]
    public async Task SumNumbers_ReturnsCorrectSum(int a, int b, int expected)
    {
        var response = await _client.GetAsync($"/api/test/SumNumbers?num1={a}&num2={b}", Ct);
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadAsStringAsync(Ct);
        Assert.Equal(expected.ToString(), body);
    }

    [Fact]
    public async Task Status_ReturnsRequestedStatusCode()
    {
        var response = await _client.GetAsync("/api/test/Status?response=404", Ct);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Status_Returns500ForServerError()
    {
        var response = await _client.GetAsync("/api/test/Status?response=500", Ct);
        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
    }

    [Fact]
    public async Task Delay_ReturnsOkAfterWaiting()
    {
        var response = await _client.GetAsync("/api/test/time/50", Ct);
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadAsStringAsync(Ct);
        Assert.Contains("50 milissegundos", body);
    }

    [Fact]
    public async Task Delay_RejectsNegativeValue()
    {
        var response = await _client.GetAsync("/api/test/time/-1", Ct);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Delay_RejectsTooLargeValue()
    {
        var response = await _client.GetAsync("/api/test/time/30001", Ct);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData(99)]
    [InlineData(600)]
    [InlineData(0)]
    public async Task Status_Returns400ForOutOfRangeCode(int code)
    {
        var response = await _client.GetAsync($"/api/test/Status?response={code}", Ct);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GenerateException_ReturnsProblemDetailsWithoutStackTrace()
    {
        var response = await _client.GetAsync("/api/test/GenerateException", Ct);

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var body = await response.Content.ReadAsStringAsync(Ct);
        Assert.DoesNotContain("InvalidOperationException", body);
    }

    [Fact]
    public async Task PrintHostname_ReturnsMachineName()
    {
        var body = await _client.GetStringAsync("/api/test/PrintHostname", Ct);
        Assert.Equal(System.Net.Dns.GetHostName(), body);
    }

    [Fact]
    public async Task Swagger_ExposesOpenApiDocument()
    {
        var response = await _client.GetAsync("/swagger/v1/swagger.json", Ct);
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadAsStringAsync(Ct);
        Assert.Contains("/api/Books", body);
    }
}
