using BooksApi.Models;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;

namespace BooksApi.Infrastructure;

/// <summary>Readiness check: runs <c>{ ping: 1 }</c> against the configured database.</summary>
public class MongoHealthCheck(IMongoClient client, IOptions<BookstoreDatabaseSettings> settings) : IHealthCheck
{
    public const string Name = "mongodb";

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken ct = default)
    {
        try
        {
            await client.GetDatabase(settings.Value.DatabaseName)
                .RunCommandAsync<BsonDocument>(new BsonDocument("ping", 1), cancellationToken: ct);
            return HealthCheckResult.Healthy();
        }
        catch (Exception ex)
        {
            return new HealthCheckResult(context.Registration.FailureStatus, "MongoDB ping failed", ex);
        }
    }
}
