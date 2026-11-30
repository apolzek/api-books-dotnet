# api-books-dotnet

REST API with .NET and MongoDB

:whale2: **image**: ghcr.io/apolzek/api-books-dotnet:2.0

Create a web API that performs Create, Read, Update, and Delete (CRUD) operations on a MongoDB NoSQL database

- [x] Health Check (liveness/readiness with MongoDB ping)
- [x] MongoDB Persistence 
- [x] Dockerfile and docker-compose
- [x] Kubernetes manifests
- [x] Swagger
- [x] Unit and integration tests (xUnit v3 + Testcontainers)
- [x] Pagination
- [x] OpenTelemetry (traces + metrics via OTLP)

## Prerequisites

- [.NET 11.0](https://dotnet.microsoft.com/download) (SDK pinned in `global.json`)
- MongoDB
- Docker Engine >= 28.0.4
- Docker Compose >= v2.34.0
- Helm >= v3.17.0

## Getting started

Start MongoDB
```
docker run --rm --name mongodb -d -p 27017:27017 mongo:7.0
```

Run application
```
dotnet restore
export ASPNETCORE_ENVIRONMENT=Development && dotnet run
```
> browser: http://localhost:4000/swagger

Checking
```
curl http://0.0.0.0:4000/health
curl -X GET "http://0.0.0.0:4000/api/Books?page=1&pageSize=10"
```

## Changelog (2.0 - improvements)

- **Added** pagination on `GET /api/Books` — `?page=1&pageSize=50` (default `50`, max `BooksApi:MaxPageSize`=`100`); total in the `X-Total-Count` header; invalid values return `400`.
- **Added** health endpoints — `/health/live` (process only), `/health/ready` (MongoDB `ping`), `/health` (all checks). k8s/Helm probes now use live/ready, so a MongoDB outage removes pods from the Service instead of restarting them.
- **Added** OpenTelemetry — ASP.NET Core/HttpClient traces and runtime metrics, exported via OTLP when `OTEL_EXPORTER_OTLP_ENDPOINT` is set (service name from `OTEL_SERVICE_NAME`, default `api-books`).
- **Changed** `DELETE /api/Books` (delete all) — disabled by default, returns `403`; enable with `BooksApi:AllowDeleteAll=true` (on in Development).
- **Changed** `/api/test/*` — hidden by default (`404`, not in Swagger); enable with `BooksApi:EnableTestEndpoints=true` (on in Development and docker-compose).
- **Changed** image registry — Docker Hub `apolzek/api-books` → GHCR `ghcr.io/apolzek/api-books-dotnet`, published by CI (`GITHUB_TOKEN`) on push to `main` and `v*` tags.
- **Changed** k8s/Helm — image `2.0`, uid/gid `1654` (built-in `app` user of .NET images), `readOnlyRootFilesystem` with an `emptyDir` on `/tmp`; Helm exposes `config.*` flags and `otlpEndpoint`.
- **Fixed** `helm test` — pointed to a non-existent host (`api-books-dotnet5:6000`).
- **Changed** `docker-compose.yaml` — API waits for MongoDB healthcheck.

## Configuration

| Key (appsettings) | Env var | Default | Development |
|---|---|---|---|
| `BooksApi:AllowDeleteAll` | `BooksApi__AllowDeleteAll` | `false` | `true` |
| `BooksApi:EnableTestEndpoints` | `BooksApi__EnableTestEndpoints` | `false` | `true` |
| `BooksApi:MaxPageSize` | `BooksApi__MaxPageSize` | `100` | `100` |
| `BookstoreDatabaseSettings:ConnectionString` | `BookstoreDatabaseSettings__ConnectionString` | `mongodb://mongo-example:27017` | `mongodb://localhost:27017` |
| - | `OTEL_EXPORTER_OTLP_ENDPOINT` | unset (export disabled) | unset |
| - | `OTEL_SERVICE_NAME` | `api-books` | `api-books` |

## Changelog (.NET 11 upgrade)

- **Changed** target framework `net9.0` → `net11.0` (.NET 9 is EOL); SDK pinned via `global.json`.
- **Changed** hosting model — `Startup` + `WebHost.CreateDefaultBuilder` replaced by minimal hosting (`WebApplication.CreateBuilder`) in `Program.cs`.
- **Changed** `BookService` — fully async (`*Async` + `CancellationToken`), exposed through `IBookService`; `MongoClient` registered once as a singleton.
- **Changed** `PUT`/`DELETE /api/Books/{id}` — single round-trip to MongoDB (uses `MatchedCount`/`DeletedCount` to decide `404`).
- **Changed** JSON serialization — `Newtonsoft.Json` replaced by `System.Text.Json` (PascalCase contract preserved).
- **Changed** `GET /api/test/Status` — returns `400` for codes outside `100-599` (previously crashed with `500`).
- **Removed** unused `Serilog` package and `Microsoft.AspNetCore.Mvc.NewtonsoftJson`.
- **Removed** `UseHttpsRedirection`/`UseHsts` — the app only listens on HTTP; TLS is terminated at the ingress/load balancer.
- **Bumped** `MongoDB.Driver` 2.24 → 3.14, `Swashbuckle.AspNetCore` 6.5 → 11.0, `Nullable` fully enabled.
- **Changed** Dockerfile — `sdk:11.0`/`aspnet:11.0`, cached restore layer, runs as the image's built-in non-root user (`$APP_UID`).
- **Changed** `docker-compose.yaml` — builds the image locally (`build: .`), removed obsolete `version` and `links`.
- **Added** `BooksApi.slnx` solution; CI now restores/builds/tests the solution (tests were previously not built) and builds the Docker image.

## Changelog (security & hardening)

- **Removed** `GET /api/test/ConnectionString` (exposed MongoDB connection string).
- **Changed** `GET /api/test/PrintHostname` and `GET /api/test/IP` — now use `System.Net.Dns` / `NetworkInterface` instead of shelling out to `/bin/bash`.
- **Added** `Book` model validation (`[Required]`, `[StringLength]`, `[Range]`) — invalid POST/PUT now returns `400` with a ProblemDetails body listing each field error.
- **Added** global exception handler (`UseExceptionHandler` + `AddProblemDetails`) — unhandled exceptions now return RFC 9457 ProblemDetails in Production instead of a raw stack trace.
- **Changed** Dockerfile — runs as non-root `app` user (uid 1000).
- **Changed** `.dockerignore` — now excludes `bin/`, `obj/`, `.git/`, `.github/`, `tests/`, `helm/`, `k8s/`, IDE/editor folders.
- **Changed** `k8s/api-books.yml` — added liveness/readiness probes on `/health`, resource requests/limits, `runAsNonRoot` pod securityContext, drop-all capabilities.
- **Changed** `k8s/mongo.yml` — bumped `mongo:4.0.8` → `mongo:7.0`, added TCP probes and resource limits.
- **Changed** `docker-compose.yaml` — pinned `mongo:7.0` (was floating `mongo:latest`).
- **Changed** `helm/values.yaml` — `podSecurityContext`, `securityContext`, and `resources` now populated (were `{}`).
- **Changed** `.github/workflows/dotnet.yml` — upgraded `actions/checkout@v2` → `@v4`, `actions/setup-dotnet@v1` → `@v4`, enabled `dotnet build` and `dotnet test` steps.
- **Changed** `BooksController` — annotated every action with `[ProducesResponseType]` so Swagger documents 200/201/204/400/404.
- **Changed** `BooksApi.csproj` — opted into `<Nullable>warnings</Nullable>`.

## Tests

Tests live in `tests/BooksApi.Tests` (xUnit v3 on Microsoft.Testing.Platform):

- `BooksControllerTests` — CRUD, pagination, validation (`400`), `404`, PascalCase JSON. Runs the API in-memory with `WebApplicationFactory` and an in-memory `IBookService` — no MongoDB required.
- `TestControllerTests` — `/api/test/*` endpoints, Swagger document and ProblemDetails on unhandled exceptions.
- `HealthCheckTests` / `MongoHealthCheckTests` — `/health`, `/health/live`, `/health/ready` with MongoDB up/down.
- `ProductionDefaultsTests` — production defaults: bulk delete returns `403`, `/api/test/*` hidden.
- `Integration/BookServiceTests` — `BookService` against a real MongoDB started by [Testcontainers](https://dotnet.testcontainers.org/). Requires Docker; **skipped** automatically when Docker is not available.

Run with the local .NET SDK:
```
dotnet test --solution BooksApi.slnx
```

Only unit tests (skip integration)
```
dotnet test --solution BooksApi.slnx -- --filter-not-trait "Category=Integration"
```

Or, without installing .NET locally, run inside the official SDK container (integration tests need the Docker socket):
```
docker run --rm -v "$PWD":/src -w /src -v /var/run/docker.sock:/var/run/docker.sock \
  mcr.microsoft.com/dotnet/sdk:11.0 dotnet test --solution BooksApi.slnx
```

## Create/Publish a Docker Image

Images are published to the GitHub Container Registry by the CI workflow (`.github/workflows/dotnet.yml`):

| Event | Tags |
|---|---|
| push to `main` | `latest`, `main`, `sha-<short>` |
| push to `feature/**` | `feature-<name>`, `sha-<short>` |
| tag `v2.0.0` | `2.0.0`, `2.0` |
| pull request | build only (no push) |

Release a new version
```
git tag v2.0.0
git push origin v2.0.0
```

Pull
```
docker pull ghcr.io/apolzek/api-books-dotnet:2.0
```

> OBS: GHCR packages are private on first publish. Make it public in *GitHub > Packages > api-books-dotnet > Package settings*, or create an `imagePullSecret` for Kubernetes.

Manual build/push (optional)
```
docker build -t ghcr.io/<user>/api-books-dotnet:<tagname> .
echo $GITHUB_TOKEN | docker login ghcr.io -u <user> --password-stdin   # PAT with write:packages
docker push ghcr.io/<user>/api-books-dotnet:<tagname>
```

## Docker Compose

```
docker compose up -d --build
```

## kubernetes

Create a local cluster with kind
```
kind create cluster --name k8s-local-with-kind --config kind.yaml
kind get clusters
```

### Deploy Yaml

Deploy api-books and mongo-example
```
kubectl apply -f ./k8s
```

or
```
kubectl apply -f https://raw.githubusercontent.com/apolzek/api-books-dotnet/main/k8s/api-books.yml
kubectl apply -f https://raw.githubusercontent.com/apolzek/api-books-dotnet/main/k8s/mongo.yml
```

### Deploy with Helm

```
# deploy app
helm install api-books-dotnet helm/

# deploy database
helm repo add bitnami https://charts.bitnami.com/bitnami
helm install mongo-example bitnami/mongodb --set fullnameOverride=mongo-example --set auth.enabled=false
```

### Port-forward

```
kubectl port-forward svc/api-books-dotnet 4000:4000
```

Helm test
```
helm test api-books-dotnet
```

## API Details

### Mongo object example(Books)

```javascript
{
  "_id" : ObjectId("5bfd996f7b8e48dc15ff215d"),
  "BookName" : "Design Patterns",
  "Price" : 54.93,
  "Category" : "Computers",
  "Author" : "Ralph Johnson"
}
{
  "_id" : ObjectId("5bfd996f7b8e48dc15ff215e"),
  "BookName" : "Clean Code",
  "Price" : 43.15,
  "Category" : "Computers",
  "Author" : "Robert C. Martin"
}
```

### Change port

Edit *Program.cs* file
```
builder.WebHost.UseUrls("http://0.0.0.0:4000");
```
> OBS: Impacts Docker image. change port in Dockerfile

### Insert manually(mongo)

MongoDB cli
```
docker exec -it $(docker ps | grep mongo | awk '{print $1}')  bash
mongosh
use BookstoreDb
db.Books.insertMany([{'BookName':'Design Patterns','Price':54.93,'Category':'Computers','Author':'Ralph Johnson'}, {'BookName':'Clean Code','Price':43.15,'Category':'Computers','Author':'Robert C. Martin'}])
```

### Swagger(open on browser)

  - Navigate to `http://localhost:<port>/swagger/index.html`
  - Example: `http://localhost:4000/swagger/index.html`

### HealthCheck

  - All checks: http://localhost:4000/health
  - Liveness: http://localhost:4000/health/live
  - Readiness (MongoDB): http://localhost:4000/health/ready
