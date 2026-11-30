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

## Configuration

| Key (appsettings) | Env var | Default | Development |
|---|---|---|---|
| `BooksApi:AllowDeleteAll` | `BooksApi__AllowDeleteAll` | `false` | `true` |
| `BooksApi:EnableTestEndpoints` | `BooksApi__EnableTestEndpoints` | `false` | `true` |
| `BooksApi:MaxPageSize` | `BooksApi__MaxPageSize` | `100` | `100` |
| `BookstoreDatabaseSettings:ConnectionString` | `BookstoreDatabaseSettings__ConnectionString` | `mongodb://mongo-example:27017` | `mongodb://localhost:27017` |

## Telemetry

The API is instrumented with OpenTelemetry. It collects ASP.NET Core and HttpClient traces (requests to `/health` are not traced) and ASP.NET Core, HttpClient and .NET runtime metrics.

Export is disabled by default. Set `OTEL_EXPORTER_OTLP_ENDPOINT` to send traces and metrics over OTLP to a collector or backend:

| Env var | Default | Description |
|---|---|---|
| `OTEL_EXPORTER_OTLP_ENDPOINT` | unset (export disabled) | OTLP endpoint, e.g. `http://otel-collector:4317` |
| `OTEL_SERVICE_NAME` | `api-books` | Service name reported with traces and metrics |
| `OTEL_EXPORTER_OTLP_PROTOCOL` | `grpc` | Use `http/protobuf` for an HTTP endpoint (port `4318`) |

Docker
```
docker run -p 4000:4000 \
  -e OTEL_EXPORTER_OTLP_ENDPOINT=http://otel-collector:4317 \
  -e OTEL_SERVICE_NAME=api-books \
  ghcr.io/apolzek/api-books-dotnet:2.0
```

Helm (the service name is set to the release fullname)
```
helm upgrade --install api-books-dotnet helm/ --set otlpEndpoint=http://otel-collector:4317
```

## Tests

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
