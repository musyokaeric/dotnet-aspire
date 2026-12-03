# Outdoor Shop | .NET Aspire + GenAI

A distributed e-commerce application built with **.NET Aspire**, **ASP.NET Core Minimal APIs**, **Blazor Server**, and local **GenAI** services. The project demonstrates how a small product experience can be decomposed into independently running services while retaining a single-command local development experience.

## What the application does

- Displays a seeded catalog of outdoor products through a Blazor Server UI.
- Exposes catalog CRUD endpoints backed by PostgreSQL and Entity Framework Core.
- Supports traditional keyword search and AI-powered semantic search.
- Provides a stateless product-support chat experience using a local Ollama chat model.
- Stores shopping baskets in Redis.
- Publishes product price-change events through RabbitMQ and MassTransit.
- Uses Keycloak JWT authentication for basket endpoints.
- Provides service discovery, HTTP resilience, health checks, and OpenTelemetry telemetry through
  the shared `ServiceDefaults` project.
- Gives the whole system a local service dashboard through Aspire.

## Architecture

```mermaid
flowchart LR
    UI["WebApp<br/>Blazor Server"] -->|service discovery| Catalog["Catalog API"]
    UI -->|service discovery| Basket["Basket API"]
    Catalog --> PostgreSQL[("PostgreSQL<br/>catalogdb")]
    Catalog --> RabbitMQ[("RabbitMQ")]
    Catalog --> Ollama[["Ollama<br/>llama3.2 + all-minilm"]]
    Catalog --> Vector[("In-memory<br/>vector store")]
    Basket --> Redis[("Redis")]
    Basket --> RabbitMQ
    Basket --> Keycloak[["Keycloak<br/>JWT authentication"]]
    Catalog -. "price changed event" .-> RabbitMQ
    RabbitMQ -. "consumer updates basket prices" .-> Basket
```

### Runtime topology

| Component | Responsibility | Main technology |
| --- | --- | --- |
| `AppHost` | Composes the distributed application and its dependencies | .NET Aspire |
| `WebApp` | Customer-facing product, search, and support experience | Blazor Server |
| `Catalog` | Product CRUD, keyword search, semantic search, and AI support | ASP.NET Core Minimal API, EF Core |
| `Basket` | Authenticated basket read/write/delete operations | ASP.NET Core Minimal API, Redis |
| `ServiceDefaults` | Shared resilience, discovery, health, telemetry, and messaging setup | OpenTelemetry, MassTransit |
| PostgreSQL | Catalog persistence | PostgreSQL + Npgsql |
| Redis | Basket storage and WebApp output caching | Redis |
| RabbitMQ | Integration-event transport | RabbitMQ + MassTransit |
| Keycloak | JWT authentication provider for Basket | Keycloak |
| Ollama | Local chat and embedding models | `llama3.2`, `all-minilm` |

## Repository layout

```text
.
├── AppHost/             Aspire orchestration and infrastructure definition
├── Basket/              Authenticated basket API and RabbitMQ consumer
├── Catalog/             Product API, EF Core persistence, and GenAI features
├── ServiceDefaults/     Shared hosting, telemetry, resilience, and messaging extensions
├── WebApp/              Blazor Server frontend and typed Catalog API client
└── dotnet-aspire.slnx  Solution file
```

## Prerequisites

- .NET 10 SDK
- Docker Desktop with Linux containers enabled
- Git
- Enough local resources for PostgreSQL, Redis, RabbitMQ, Keycloak, and Ollama containers

The Aspire AppHost provisions the supporting services and uses persistent container volumes. No
separate PostgreSQL, Redis, RabbitMQ, or Keycloak installation is required for the default local
workflow.

## Run locally

From the repository root:

```powershell
dotnet run --project .\AppHost\AppHost.csproj
```

Aspire will start the application resources and print the dashboard URL. Open the dashboard to
inspect resource status, logs, traces, metrics, and generated service endpoints.

The AppHost configures:

- PostgreSQL database: `catalogdb`
- Redis resource: `cache`
- RabbitMQ resource: `rabbitmq`
- Keycloak resource: `keycloak`
- Ollama models: `llama3.2` for chat and `all-minilm` for embeddings

On first startup, Catalog applies the existing EF Core migration and seeds nine outdoor products.
The first semantic-search request may take longer because the product embeddings are generated
lazily.

### Authentication note

The Basket service is configured for the Keycloak realm `eshop` and expects JWT bearer
authentication. If that realm and its client are not already provisioned in the running Keycloak
instance, create/configure them before calling the Basket API. Catalog and the public WebApp
experience do not require authentication.

## Use the application

The Blazor frontend exposes these routes:

| Route | Purpose |
| --- | --- |
| `/products` | Lists catalog products |
| `/search` | Searches by product name or semantic similarity |
| `/support` | Sends an outdoor-product question to the Ollama chat model |

The default Home, Counter, and Weather pages are retained from the Blazor template for learning
purposes.

## HTTP API

### Catalog

| Method | Route | Description |
| --- | --- | --- |
| `GET` | `/products` | List all products |
| `GET` | `/products/{id}` | Get one product |
| `POST` | `/products` | Create a product |
| `PUT` | `/products/{id}` | Update a product |
| `DELETE` | `/products/{id}` | Delete a product |
| `GET` | `/products/search/{query}` | Keyword search |
| `GET` | `/products/aisearch/{query}` | Embedding-based semantic search |
| `GET` | `/products/support/{query}` | AI product-support response |

OpenAPI is mapped in development for both APIs. The Aspire dashboard is the preferred way to find
the current generated endpoint URLs.

### Basket

| Method | Route | Description |
| --- | --- | --- |
| `GET` | `/basket/{userName}` | Retrieve a basket |
| `POST` | `/basket` | Create or replace a basket |
| `DELETE` | `/basket/{userName}` | Delete a basket |

All Basket routes require a valid Keycloak JWT.

## Key technical decisions

### Service-to-service communication

`WebApp` and `Basket` use Aspire service discovery with typed `HttpClient` registrations. The
shared defaults enable standard HTTP resilience and service discovery without hard-coding
container addresses.

### Persistence and initialization

Catalog uses PostgreSQL through EF Core. On startup it applies migrations and seeds demo data.
Basket data is serialized into Redis. The vector index is intentionally in-memory for a simple
local learning experience and is initialized from catalog data on first semantic-search use.

### GenAI and semantic search

Catalog registers two Ollama-backed clients:

- `llama3.2` provides the product-support chat response.
- `all-minilm` produces 384-dimensional embeddings for product and query text.

Semantic search uses cosine similarity and currently returns the nearest product result. The
support prompt is deliberately constrained to outdoor-product questions and does not persist chat
history.

### Integration events

When a product price changes, Catalog publishes `ProductPriceChangedIntegrationEvent` through
MassTransit/RabbitMQ. Basket consumes the event and updates the matching cached basket item. This
illustrates eventual consistency between independently deployed services.

### Observability

`ServiceDefaults` adds:

- `/health` readiness checks and `/alive` liveness checks in development
- ASP.NET Core, HTTP client, runtime, and MassTransit tracing/metrics
- OpenTelemetry Protocol export when `OTEL_EXPORTER_OTLP_ENDPOINT` is configured
- Standard HTTP resilience and Aspire service discovery

## Development workflow

Build the solution:

```powershell
dotnet build .\dotnet-aspire.slnx
```

Run a specific service when working on it in isolation:

```powershell
dotnet run --project .\Catalog\Catalog.csproj
dotnet run --project .\Basket\Basket.csproj
dotnet run --project .\WebApp\WebApp.csproj
```

For normal development, prefer the AppHost because the individual services depend on Aspire
resource wiring and service-discovery configuration.

## Current scope and production hardening

This is a course project and intentionally favors clarity over production completeness. Before
using it as a production baseline, address at least the following:

- Replace the in-memory vector store with a durable, operationally managed vector database.
- Move model provisioning, Keycloak realm/client setup, and other bootstrap configuration into
  repeatable infrastructure or deployment automation.
- Enforce that an authenticated caller can access only the basket associated with its own identity.
- Replace the Basket price-update example's fixed lookup key with a real basket-key strategy that
  can find all affected baskets.
- Add automated unit, integration, and API contract tests.
- Add validation, pagination, cancellation, structured error responses, and stronger input
  handling to the APIs.
- Replace remote demo image URLs and template pages with owned application assets.
- Review secrets, HTTPS, health endpoint exposure, rate limiting, and model-serving capacity for
  the target deployment environment.

## Learning goals

This project is a practical reference for exploring:

1. Aspire resource orchestration and service discovery.
2. Distributed application composition with PostgreSQL, Redis, RabbitMQ, and Keycloak.
3. Shared .NET service defaults for resilience and observability.
4. Event-driven consistency with MassTransit.
5. Local LLM chat and embedding-based search with Ollama.
6. The trade-offs between a teaching prototype and a production-ready platform.

