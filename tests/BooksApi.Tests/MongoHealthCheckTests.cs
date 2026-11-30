using BooksApi.Infrastructure;
using BooksApi.Models;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using MongoDB.Driver;

namespace BooksApi.Tests;

public class MongoHealthCheckTests
{
    [Fact]
    public async Task ReportsRegistrationFailureStatus_WhenServerIsUnreachable()
    {
        // nothing listens on port 1; fail fast instead of the default 30s server selection timeout
        var client = new MongoClient("mongodb://127.0.0.1:1/?serverSelectionTimeoutMS=300&connectTimeoutMS=300");
        var check = new MongoHealthCheck(client, Options.Create(new BookstoreDatabaseSettings()));
        var context = new HealthCheckContext
        {
            Registration = new HealthCheckRegistration(MongoHealthCheck.Name, check, HealthStatus.Unhealthy, ["ready"]),
        };

        var result = await check.CheckHealthAsync(context, TestContext.Current.CancellationToken);

        Assert.Equal(HealthStatus.Unhealthy, result.Status);
        Assert.NotNull(result.Exception);
    }
}
