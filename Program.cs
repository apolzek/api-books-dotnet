using BooksApi.Infrastructure;
using BooksApi.Models;
using BooksApi.Services;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using MongoDB.Driver;
using OpenTelemetry;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.UseUrls("http://0.0.0.0:4000");

builder.Services.Configure<BookstoreDatabaseSettings>(
    builder.Configuration.GetSection(nameof(BookstoreDatabaseSettings)));
builder.Services.Configure<BooksApiOptions>(
    builder.Configuration.GetSection(BooksApiOptions.SectionName));

// MongoClient is thread-safe and designed to be reused for the lifetime of the app.
builder.Services.AddSingleton<IMongoClient>(sp =>
    new MongoClient(sp.GetRequiredService<IOptions<BookstoreDatabaseSettings>>().Value.ConnectionString));

builder.Services.AddSingleton<IBookService, BookService>();

var enableTestEndpoints = builder.Configuration.GetValue<bool>($"{BooksApiOptions.SectionName}:EnableTestEndpoints");

builder.Services.AddControllers()
    .ConfigureApplicationPartManager(apm =>
    {
        // swap the default controller discovery for one that can hide TestController
        var defaults = apm.FeatureProviders.OfType<Microsoft.AspNetCore.Mvc.Controllers.ControllerFeatureProvider>().ToList();
        defaults.ForEach(p => apm.FeatureProviders.Remove(p));
        apm.FeatureProviders.Add(new TestEndpointsFeatureProvider(enableTestEndpoints));
    })
    // Keep PascalCase property names in JSON (same contract as previous versions).
    .AddJsonOptions(options => options.JsonSerializerOptions.PropertyNamingPolicy = null);

builder.Services.AddProblemDetails();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddHealthChecks()
    .AddCheck<MongoHealthCheck>(MongoHealthCheck.Name, tags: ["ready"], timeout: TimeSpan.FromSeconds(3));

// OpenTelemetry: traces + metrics. Exported via OTLP only when OTEL_EXPORTER_OTLP_ENDPOINT is set.
var otel = builder.Services.AddOpenTelemetry()
    .ConfigureResource(r => r.AddService(builder.Configuration["OTEL_SERVICE_NAME"] ?? "api-books"))
    .WithTracing(t => t
        .AddAspNetCoreInstrumentation(o => o.Filter = ctx => !ctx.Request.Path.StartsWithSegments("/health"))
        .AddHttpClientInstrumentation())
    .WithMetrics(m => m
        .AddAspNetCoreInstrumentation()
        .AddHttpClientInstrumentation()
        .AddRuntimeInstrumentation());

if (!string.IsNullOrWhiteSpace(builder.Configuration["OTEL_EXPORTER_OTLP_ENDPOINT"]))
{
    otel.UseOtlpExporter();
}

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
}
else
{
    app.UseExceptionHandler();
}

app.UseSwagger();
app.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v1/swagger.json", "api-books-aspnet-core V1"));

app.MapControllers();

// /health        -> every check (process + MongoDB)
// /health/live   -> process only (liveness probe: never restart the pod because Mongo is down)
// /health/ready  -> checks tagged "ready" (readiness probe: stop routing traffic when Mongo is down)
app.MapHealthChecks("/health");
app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });
app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = c => c.Tags.Contains("ready") });

app.Run();

// Exposes the implicit Program class to WebApplicationFactory<Program> in the test project.
public partial class Program;
