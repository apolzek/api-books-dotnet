# Changelog

## 2.0

Added pagination on GET /api/Books with ?page=1&pageSize=50 (default 50, max BooksApi:MaxPageSize=100). Total count in the X-Total-Count header. Invalid values return 400.

Added health endpoints: /health/live (process only), /health/ready (MongoDB ping) and /health (all checks). k8s and Helm probes now use live/ready, so a MongoDB outage removes pods from the Service instead of restarting them.

Added OpenTelemetry with ASP.NET Core and HttpClient traces plus runtime metrics, exported via OTLP when OTEL_EXPORTER_OTLP_ENDPOINT is set. Service name comes from OTEL_SERVICE_NAME (default api-books).

DELETE /api/Books (delete all) is disabled by default and returns 403. Enable with BooksApi:AllowDeleteAll=true (on in Development).

/api/test/* is hidden by default (404, not in Swagger). Enable with BooksApi:EnableTestEndpoints=true (on in Development and docker-compose).

Image registry moved from Docker Hub apolzek/api-books to GHCR ghcr.io/apolzek/api-books-dotnet, published by CI (GITHUB_TOKEN) on push to main and v* tags.

k8s and Helm use image 2.0, uid/gid 1654 (built-in app user of .NET images) and readOnlyRootFilesystem with an emptyDir on /tmp. Helm exposes config.* flags and otlpEndpoint.

Fixed helm test, which pointed to a non-existent host (api-books-dotnet5:6000).

docker-compose.yaml now makes the API wait for the MongoDB healthcheck.

## .NET 11 upgrade

Target framework changed from net9.0 to net11.0 (.NET 9 is EOL). SDK pinned via global.json.

Hosting model changed from Startup with WebHost.CreateDefaultBuilder to minimal hosting (WebApplication.CreateBuilder) in Program.cs.

BookService is fully async (*Async methods with CancellationToken), exposed through IBookService. MongoClient is registered once as a singleton.

PUT and DELETE /api/Books/{id} use a single round trip to MongoDB (MatchedCount and DeletedCount decide the 404).

JSON serialization moved from Newtonsoft.Json to System.Text.Json, keeping the PascalCase contract.

GET /api/test/Status returns 400 for codes outside 100 to 599 (previously crashed with 500).

Removed the unused Serilog and Microsoft.AspNetCore.Mvc.NewtonsoftJson packages.

Removed UseHttpsRedirection and UseHsts. The app only listens on HTTP and TLS is terminated at the ingress or load balancer.

Bumped MongoDB.Driver from 2.24 to 3.14 and Swashbuckle.AspNetCore from 6.5 to 11.0. Nullable fully enabled.

Dockerfile uses sdk:11.0 and aspnet:11.0, caches the restore layer and runs as the image's built-in non-root user ($APP_UID).

docker-compose.yaml builds the image locally (build: .) and no longer has the obsolete version and links keys.

Added the BooksApi.slnx solution. CI now restores, builds and tests the solution (tests were previously not built) and builds the Docker image.

## Security and hardening

Removed GET /api/test/ConnectionString, which exposed the MongoDB connection string.

GET /api/test/PrintHostname and GET /api/test/IP now use System.Net.Dns and NetworkInterface instead of shelling out to /bin/bash.

Added Book model validation ([Required], [StringLength], [Range]). Invalid POST and PUT requests return 400 with a ProblemDetails body listing each field error.

Added a global exception handler (UseExceptionHandler and AddProblemDetails). Unhandled exceptions return RFC 9457 ProblemDetails in Production instead of a raw stack trace.

Dockerfile runs as the non-root app user.

.dockerignore excludes bin/, obj/, .git/, .github/, tests/, helm/, k8s/ and IDE folders.

k8s/api-books.yml has liveness and readiness probes, resource requests and limits, a runAsNonRoot pod securityContext and drops all capabilities.

k8s/mongo.yml bumped from mongo:4.0.8 to mongo:7.0, with TCP probes and resource limits.

docker-compose.yaml pins mongo:7.0 (was mongo:latest).

helm/values.yaml now fills podSecurityContext, securityContext and resources (were empty).

.github/workflows/dotnet.yml upgraded actions/checkout to v4 and actions/setup-dotnet to v4, and enabled the dotnet build and dotnet test steps.

BooksController actions are annotated with [ProducesResponseType] so Swagger documents 200, 201, 204, 400 and 404.

## Tests

Added tests in tests/BooksApi.Tests (xUnit v3 on Microsoft.Testing.Platform).

BooksControllerTests cover CRUD, pagination, validation (400), 404 and PascalCase JSON. They run the API in memory with WebApplicationFactory and an in-memory IBookService, so no MongoDB is needed.

TestControllerTests cover the /api/test/* endpoints, the Swagger document and ProblemDetails on unhandled exceptions.

HealthCheckTests and MongoHealthCheckTests cover /health, /health/live and /health/ready with MongoDB up and down.

ProductionDefaultsTests check the production defaults: bulk delete returns 403 and /api/test/* is hidden.

Integration/BookServiceTests run BookService against a real MongoDB started by Testcontainers. They need Docker and are skipped automatically when Docker is not available.
