using BooksApi.Infrastructure;
using BooksApi.Services;
using BooksApi.Tests.Fakes;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace BooksApi.Tests;

/// <summary>
/// Hosts the API in-memory (Production environment) and swaps MongoDB for <see cref="InMemoryBookService"/>
/// and a controllable health check, so HTTP-level tests run without any external dependency.
/// </summary>
public class TestAppFactory : WebApplicationFactory<Program>
{
    public InMemoryBookService Books { get; } = new();

    /// <summary>Result reported by the fake "mongodb" readiness check.</summary>
    public HealthStatus MongoStatus { get; set; } = HealthStatus.Healthy;

    protected virtual bool EnableTestEndpoints => true;
    protected virtual bool AllowDeleteAll => true;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Production");
        builder.UseSetting("BooksApi:EnableTestEndpoints", EnableTestEndpoints.ToString());
        builder.UseSetting("BooksApi:AllowDeleteAll", AllowDeleteAll.ToString());
        builder.UseSetting("BooksApi:MaxPageSize", "100");

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IBookService>();
            services.AddSingleton<IBookService>(Books);

            services.Configure<HealthCheckServiceOptions>(o =>
            {
                var mongo = o.Registrations.Single(r => r.Name == MongoHealthCheck.Name);
                o.Registrations.Remove(mongo);
                o.Registrations.Add(new HealthCheckRegistration(
                    MongoHealthCheck.Name,
                    _ => new DelegateHealthCheck(() => new HealthCheckResult(MongoStatus)),
                    HealthStatus.Unhealthy,
                    mongo.Tags));
            });
        });
    }

    private sealed class DelegateHealthCheck(Func<HealthCheckResult> check) : IHealthCheck
    {
        public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken ct = default) =>
            Task.FromResult(check());
    }
}

/// <summary>Same app with the production defaults: test endpoints hidden, bulk delete disabled.</summary>
public class ProductionDefaultsAppFactory : TestAppFactory
{
    protected override bool EnableTestEndpoints => false;
    protected override bool AllowDeleteAll => false;
}
