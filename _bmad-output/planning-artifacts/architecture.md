---
stepsCompleted:
  - step-01-init
  - step-02-context
  - step-03-starter
  - step-04-decisions
  - step-05-patterns
  - step-06-structure
  - step-07-validation
  - step-08-complete
inputDocuments:
  - 'prd.md'
workflowType: 'architecture'
project_name: 'EventHub'
user_name: 'Yaromyr'
date: '2026-03-02'
---

# Architecture Decision Document — EventHub

_This document captures all architectural decisions for the EventHub user event collection and viewing system._

---

## 1. Project Context Analysis

### Project Overview

EventHub is a greenfield web application for user event collection and viewing. The system consists of four main components: Angular SPA frontend, .NET Web API backend, Azure Service Bus message broker, and Azure Function event processor — following an event-driven architecture pattern.

### Requirements Summary

**Functional Requirements (5 categories, 23 sub-requirements):**

| Category | Count | Scope |
|----------|-------|-------|
| FR-1: Event Creation API | 5 | POST endpoint with validation + Service Bus publish |
| FR-2: Event Retrieval API | 5 | GET endpoint with filtering, sorting, pagination |
| FR-3: Event Processing | 4 | Service Bus trigger → database persistence |
| FR-4: Event Creation Form | 5 | Angular Reactive Forms with validation |
| FR-5: Event List Table | 6 | Filterable, sortable, paginated table |

**Non-Functional Requirements:**

- Performance: API responses < 500ms, Function processing < 5s
- Reliability: Dead-letter queue, structured error responses, logging
- Maintainability: Clean structure, DI, shared models
- Developer Experience: README, IaC, local dev setup

### Complexity Assessment

| Indicator | Level | Notes |
|-----------|-------|-------|
| Real-time features | Low | No real-time in MVP (SignalR is bonus) |
| Multi-tenancy | None | Single-tenant |
| Regulatory compliance | None | No domain-specific regulations |
| Integration complexity | Medium | Service Bus + Database + Function |
| UI complexity | Low-Medium | Forms + Table with filters |
| Data complexity | Low | Single entity (Event) |

**Overall Complexity: Standard** — well-scoped project with clear boundaries and a single data entity flowing through an event-driven pipeline.

---

## 2. Technology Stack & Starter Template

### Prescribed Stack (from task requirements)

| Layer | Technology | Version |
|-------|-----------|---------|
| Frontend | Angular | 19.x |
| Frontend styling | SCSS | — |
| Backend API | ASP.NET Core Web API | .NET 8.0 |
| Azure Function | .NET Isolated Worker | .NET 8.0, Functions v4 |
| Message Broker | Azure Service Bus | Queue mode |
| Database | Azure SQL (via EF Core) | EF Core 8.x |
| IaC | Bicep | — |
| IDE Tooling | BMAD Method | v6.x |

### Version Justifications

- **.NET 8.0 (LTS):** Best compatibility with Azure Functions isolated worker model. .NET 10 is available but Azure Functions SDK support is not yet mature.
- **Angular 19:** Latest stable Angular with standalone components, signals, and improved SSR (SSR disabled for this SPA).
- **EF Core 8:** Mature ORM with excellent Azure SQL support, migrations, and LINQ query translation.
- **Azure Functions v4 Isolated Worker:** Recommended model; in-process is deprecated. Provides process isolation and full .NET 8 API surface.

---

## 3. Core Architectural Decisions

### ADR-1: Data Architecture

**Decision:** Azure SQL with Entity Framework Core (Code-First)

**Context:** Task allows Azure SQL or Cosmos DB. The Event model is a single flat entity with filtering/sorting needs.

**Rationale:**
- Relational model fits the flat Event entity perfectly
- EF Core provides strong LINQ-based filtering and sorting
- Code-first migrations enable reproducible schema management
- Lower cost and simpler setup than Cosmos DB for this use case
- SQL Server LocalDB available for local development

**Alternatives considered:**
- Cosmos DB: Better for document-oriented or globally distributed data. Overkill for a single flat entity with relational queries.

**Consequences:**
- Must manage EF Core migrations
- Connection string configuration per environment

---

### ADR-2: Messaging Architecture

**Decision:** Azure Service Bus Queue (not Topic)

**Context:** API publishes events; a single Azure Function consumes them.

**Rationale:**
- Queue provides point-to-point messaging which matches our single-consumer pattern
- Built-in dead-letter queue for failed messages
- Automatic retry with configurable max delivery count
- Topics add unnecessary complexity — no multiple subscribers needed

**Consequences:**
- Dead-letter queue monitoring should be considered
- Queue name: `events`

---

### ADR-3: API Communication Pattern

**Decision:** Asynchronous write (fire-and-forget to queue), synchronous read (direct DB query)

**Context:** POST creates events via Service Bus; GET reads from the database.

**Rationale:**
- `POST /api/events` publishes to Service Bus and returns `202 Accepted` — decouples ingestion from persistence
- `GET /api/events` queries the database directly — no need for async read path
- This means there is **eventual consistency**: a newly created event may not appear in GET immediately (typically < 5 seconds)

**Trade-offs:**
- Pro: Reliable event processing with retry/dead-letter
- Pro: API stays responsive even if DB is slow
- Con: Eventual consistency — user may not see event immediately after creation
- Mitigation: UI can show optimistic update or poll after creation

---

### ADR-4: Frontend Architecture

**Decision:** Angular standalone components with service-based state management

**Context:** Angular 19 SPA with Reactive Forms.

**Rationale:**
- Standalone components (no NgModules) — Angular's recommended approach since v17
- Service-based state with `BehaviorSubject` — simpler than NgRx for a single-entity application
- HttpClient for API communication with centralized error interceptor
- Reactive Forms for event creation (explicit requirement)

**Consequences:**
- No state management library needed (NgRx would be overengineering)
- Services handle API calls and local state

---

### ADR-5: Error Handling Strategy

**Decision:** Layered error handling with structured responses

| Layer | Strategy |
|-------|----------|
| Angular | HTTP interceptor catches errors, displays toast notifications |
| API | Global exception middleware returns structured `ProblemDetails` (RFC 7807) |
| API Validation | FluentValidation or DataAnnotations with `400 Bad Request` |
| Service Bus | Max 3 delivery attempts, then dead-letter |
| Azure Function | Try-catch with structured logging, failed messages dead-letter automatically |

---

### ADR-6: Logging Strategy

**Decision:** Structured logging with `ILogger` and Application Insights

**Rationale:**
- `ILogger<T>` across all .NET components (API + Function)
- Application Insights for centralized telemetry (bonus item, but wired by default)
- Correlation via `Activity` / `OperationId` where applicable
- Angular: `console.error` + error interceptor for API failures

---

### ADR-7: CORS Configuration

**Decision:** Allow Angular dev server origin in development

**Rationale:**
- Angular dev server runs on `http://localhost:4200`
- API runs on `https://localhost:5001` (or similar)
- CORS must be configured for development; in production, both would be behind the same domain or App Service

---

## 4. Implementation Patterns & Consistency Rules

### Naming Conventions

| Area | Convention | Example |
|------|-----------|---------|
| C# classes | PascalCase | `EventsController`, `EventService` |
| C# interfaces | I-prefix PascalCase | `IEventService`, `IServiceBusPublisher` |
| C# methods | PascalCase async suffix | `GetEventsAsync()`, `PublishEventAsync()` |
| C# private fields | _camelCase | `_eventService`, `_logger` |
| DB tables | PascalCase plural | `Events` |
| DB columns | PascalCase | `CreatedAt`, `UserId` |
| API endpoints | lowercase kebab-case | `/api/events` |
| API query params | camelCase | `?sortBy=createdAt&pageSize=20` |
| Angular components | kebab-case | `event-form`, `event-list` |
| Angular services | camelCase file | `event.service.ts` |
| Angular models | PascalCase | `Event`, `CreateEventRequest` |
| TypeScript props | camelCase | `userId`, `createdAt` |
| SCSS files | component-scoped | `event-form.component.scss` |

### API Response Formats

**Success Response (list with pagination):**
```json
{
  "items": [...],
  "totalCount": 150,
  "page": 1,
  "pageSize": 20
}
```

**Success Response (single creation):**
```json
{
  "id": "guid-value",
  "message": "Event accepted for processing"
}
```

**Error Response (ProblemDetails RFC 7807):**
```json
{
  "type": "https://tools.ietf.org/html/rfc7807",
  "title": "Validation Error",
  "status": 400,
  "detail": "One or more validation errors occurred.",
  "errors": {
    "UserId": ["UserId is required."]
  }
}
```

### Date/Time Handling

- All dates stored and transmitted as **UTC** (ISO 8601 format: `2026-03-02T14:30:00Z`)
- Frontend converts to local timezone for display
- API accepts and returns ISO 8601 strings
- Database stores `datetime2` in UTC

### Service Bus Message Format

```json
{
  "id": "guid",
  "userId": "string",
  "type": "PageView|Click|Purchase",
  "description": "string",
  "createdAt": "2026-03-02T14:30:00Z"
}
```

- Content type: `application/json`
- Message ID: Event GUID (for idempotency)

### Dependency Injection Pattern

All services registered in `Program.cs`:
```csharp
// Services
builder.Services.AddScoped<IEventService, EventService>();
builder.Services.AddSingleton<IServiceBusPublisher, ServiceBusPublisher>();

// DbContext
builder.Services.AddDbContext<EventHubDbContext>(options =>
    options.UseSqlServer(connectionString));
```

### Validation Pattern

- API uses **DataAnnotations** on DTOs (keeps it simple for this project scope)
- `[Required]`, `[EnumDataType]`, `[StringLength]` attributes
- Controller model state validation via `[ApiController]` attribute (automatic 400)

---

## 5. Project Structure & Boundaries

### Complete Directory Tree

```
EventHub/
├── EventHub.slnx
├── README.md
├── .gitignore
│
├── docs/                                    # Project documentation
│   └── architecture.md                      # This document
│
├── infra/                                   # Infrastructure as Code
│   ├── main.bicep                           # Main Bicep template
│   └── parameters.dev.bicepparam            # Dev environment parameters
│
├── src/
│   ├── api/EventHub.Api/                    # ASP.NET Core Web API
│   │   ├── EventHub.Api.csproj
│   │   ├── Program.cs                       # App configuration & DI
│   │   ├── appsettings.json                 # Production config
│   │   ├── appsettings.Development.json     # Dev config
│   │   ├── Controllers/
│   │   │   └── EventsController.cs          # POST + GET /api/events
│   │   ├── Services/
│   │   │   ├── IEventService.cs             # Event business logic interface
│   │   │   ├── EventService.cs              # Event business logic
│   │   │   ├── IServiceBusPublisher.cs      # Service Bus abstraction
│   │   │   └── ServiceBusPublisher.cs       # Azure Service Bus publisher
│   │   ├── Data/
│   │   │   ├── EventHubDbContext.cs          # EF Core DbContext
│   │   │   └── Migrations/                  # EF Core migrations
│   │   └── Middleware/
│   │       └── ExceptionHandlingMiddleware.cs # Global error handling
│   │
│   ├── functions/EventHub.Functions/        # Azure Function App
│   │   ├── EventHub.Functions.csproj
│   │   ├── Program.cs                       # Host builder & DI
│   │   ├── host.json                        # Function host config
│   │   ├── local.settings.json              # Local dev settings
│   │   ├── Functions/
│   │   │   └── EventProcessorFunction.cs    # Service Bus trigger
│   │   ├── Services/
│   │   │   ├── IEventPersistenceService.cs  # DB persistence interface
│   │   │   └── EventPersistenceService.cs   # DB persistence implementation
│   │   └── Data/
│   │       └── EventHubDbContext.cs          # Shared or own DbContext
│   │
│   ├── shared/EventHub.Shared/              # Shared class library
│   │   ├── EventHub.Shared.csproj
│   │   ├── Models/
│   │   │   ├── Event.cs                     # Event entity
│   │   │   └── EventType.cs                 # EventType enum
│   │   └── DTOs/
│   │       ├── CreateEventRequest.cs        # POST request DTO
│   │       ├── EventResponse.cs             # GET response DTO
│   │       ├── EventFilterRequest.cs        # GET query parameters DTO
│   │       └── PagedResult.cs               # Pagination wrapper
│   │
│   └── web/EventHub.Web/                    # Angular SPA
│       ├── angular.json
│       ├── package.json
│       ├── tsconfig.json
│       ├── src/
│       │   ├── main.ts                      # Bootstrap
│       │   ├── app/
│       │   │   ├── app.component.ts         # Root component
│       │   │   ├── app.routes.ts            # Route definitions
│       │   │   ├── components/
│       │   │   │   ├── event-form/          # Event creation form
│       │   │   │   │   ├── event-form.component.ts
│       │   │   │   │   ├── event-form.component.html
│       │   │   │   │   └── event-form.component.scss
│       │   │   │   ├── event-list/          # Events table
│       │   │   │   │   ├── event-list.component.ts
│       │   │   │   │   ├── event-list.component.html
│       │   │   │   │   └── event-list.component.scss
│       │   │   │   └── layout/              # Shell / navigation
│       │   │   │       ├── layout.component.ts
│       │   │   │       ├── layout.component.html
│       │   │   │       └── layout.component.scss
│       │   │   ├── services/
│       │   │   │   └── event.service.ts     # API communication
│       │   │   ├── models/
│       │   │   │   ├── event.model.ts       # TypeScript interfaces
│       │   │   │   └── event-type.enum.ts   # EventType enum
│       │   │   ├── interceptors/
│       │   │   │   └── error.interceptor.ts # HTTP error handling
│       │   │   └── environments/
│       │   │       ├── environment.ts
│       │   │       └── environment.development.ts
│       │   ├── styles.scss                  # Global styles
│       │   └── assets/
│       └── public/
│
├── _bmad/                                   # BMAD methodology files
├── _bmad-output/
│   ├── planning-artifacts/
│   │   └── prd.md                           # Product Requirements Document
│   └── implementation-artifacts/
│       └── architecture.md                  # Architecture Decision Document
│
└── .github/
    └── copilot-instructions.md              # BMAD Copilot config
```

### Component Boundaries & Data Flow

```
┌─────────────────────────────────────────────────────────────────────┐
│                        Angular SPA                                  │
│  ┌──────────────┐  ┌──────────────┐  ┌─────────────────────┐       │
│  │  EventForm   │  │  EventList   │  │  EventService       │       │
│  │  Component   │──│  Component   │──│  (HttpClient)       │       │
│  └──────────────┘  └──────────────┘  └─────────┬───────────┘       │
└────────────────────────────────────────────────│────────────────────┘
                                                 │ HTTP
┌────────────────────────────────────────────────│────────────────────┐
│                   .NET Web API                 │                    │
│  ┌──────────────────┐                          │                    │
│  │ ExceptionMiddleware│                        ▼                    │
│  └────────┬─────────┘   ┌──────────────────────────────┐           │
│           ▼              │    EventsController          │           │
│                          │  POST /api/events            │           │
│                          │  GET  /api/events            │           │
│                          └──────────┬───────────────────┘           │
│                                     │                               │
│                          ┌──────────▼───────────────────┐           │
│                          │      EventService             │          │
│                          │  - PublishEventAsync (POST)    │          │
│                          │  - GetEventsAsync   (GET)     │          │
│                          └───┬──────────────────┬───────┘           │
│                              │                  │                   │
│               ┌──────────────▼──┐    ┌──────────▼──────────┐       │
│               │ ServiceBus      │    │  EventHubDbContext   │       │
│               │ Publisher       │    │  (EF Core → SQL)     │       │
│               └──────────┬──────┘    └─────────────────────┘       │
└──────────────────────────│─────────────────────────────────────────┘
                           │ Publish message
┌──────────────────────────▼─────────────────────────────────────────┐
│              Azure Service Bus Queue ("events")                     │
│  ┌──────────┐  ┌──────────┐  ┌───────────────────┐                │
│  │ Message 1 │  │ Message 2 │  │ Dead Letter Queue │                │
│  └──────────┘  └──────────┘  └───────────────────┘                │
└──────────────────────────┬─────────────────────────────────────────┘
                           │ ServiceBusTrigger
┌──────────────────────────▼─────────────────────────────────────────┐
│              Azure Function (Isolated Worker)                       │
│  ┌────────────────────────────────────┐                             │
│  │  EventProcessorFunction            │                             │
│  │  [ServiceBusTrigger("events")]     │                             │
│  └──────────────┬─────────────────────┘                             │
│                 │                                                    │
│  ┌──────────────▼─────────────────────┐                             │
│  │  EventPersistenceService            │                             │
│  │  → EventHubDbContext → Azure SQL    │                             │
│  └─────────────────────────────────────┘                             │
└─────────────────────────────────────────────────────────────────────┘
```

### Integration Points

| From | To | Protocol | Data |
|------|----|----------|------|
| Angular → API | HTTP REST | JSON | CreateEventRequest / EventFilterRequest |
| API → Service Bus | AMQP (SDK) | JSON | Event message |
| Service Bus → Function | ServiceBusTrigger | JSON | Event message |
| Function → Azure SQL | EF Core | SQL | Event entity |
| API → Azure SQL | EF Core | SQL | Event entity (read) |

### Shared Library Boundaries

`EventHub.Shared` contains ONLY:
- **Models/** — Entity classes mapped to DB (used by API + Function)
- **DTOs/** — Request/Response objects (used by API; event message contract for Function)

It does NOT contain: services, DbContext, controllers, or any business logic.

---

## 6. Architecture Validation

### Requirements Coverage Matrix

| Requirement | Architectural Support | Component |
|-------------|----------------------|-----------|
| FR-1 Event Creation API | EventsController → EventService → ServiceBusPublisher | API |
| FR-2 Event Retrieval API | EventsController → EventService → DbContext | API |
| FR-3 Event Processing | EventProcessorFunction → EventPersistenceService → DbContext | Function |
| FR-4 Event Creation Form | EventFormComponent → EventService (Angular) | SPA |
| FR-5 Event List Table | EventListComponent → EventService (Angular) | SPA |
| NFR-1 Performance | Direct DB queries with pagination; async Service Bus | API + Function |
| NFR-2 Reliability | Dead-letter queue, ExceptionMiddleware, structured logging | All |
| NFR-3 Maintainability | Shared library, DI, clean project structure | All |
| NFR-4 Developer Experience | README, Bicep, local.settings.json | Infra + Docs |

### Coherence Check

| Check | Status | Notes |
|-------|--------|-------|
| All tech versions compatible | PASS | .NET 8 across API + Function + Shared |
| Patterns align with stack | PASS | EF Core + DI + Controllers pattern |
| Structure supports all decisions | PASS | Separate projects for each concern |
| Naming conventions consistent | PASS | Defined for C#, DB, API, Angular |
| Integration points defined | PASS | HTTP, AMQP, EF Core clearly mapped |
| Error handling covers all layers | PASS | Middleware, interceptor, dead-letter |
| All FRs architecturally covered | PASS | Every FR maps to specific component |
| All NFRs addressed | PASS | Performance, reliability, maintainability |

### Risks & Mitigations

| Risk | Impact | Mitigation |
|------|--------|------------|
| Eventual consistency (POST → GET delay) | User may not see new event immediately | UI optimistic update or polling after creation |
| Service Bus unavailability | Events cannot be created | API returns 503; implement circuit breaker pattern if needed |
| Azure Function cold start | Processing delay up to 10-15s | Acceptable for this use case; premium plan if production |
| EF Core migration conflicts | API and Function share same DB schema | Single migration source (API project); Function uses read/write only |

---

## 7. Environment Configuration

### Local Development

| Component | Local Setup |
|-----------|-------------|
| API | `dotnet run` on `https://localhost:5001` |
| Angular | `ng serve` on `http://localhost:4200` |
| SQL Database | SQL Server LocalDB or Docker `mcr.microsoft.com/mssql/server` |
| Service Bus | Azure Service Bus emulator or actual dev namespace |
| Azure Function | Azure Functions Core Tools (`func start`) |

### Configuration Keys

**API (appsettings.json):**
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=(localdb)\\mssqllocaldb;Database=EventHubDb;Trusted_Connection=True;"
  },
  "ServiceBus": {
    "ConnectionString": "Endpoint=sb://...",
    "QueueName": "events"
  }
}
```

**Function (local.settings.json):**
```json
{
  "Values": {
    "AzureWebJobsStorage": "UseDevelopmentStorage=true",
    "FUNCTIONS_WORKER_RUNTIME": "dotnet-isolated",
    "ServiceBusConnection": "Endpoint=sb://..."
  },
  "ConnectionStrings": {
    "DefaultConnection": "Server=(localdb)\\mssqllocaldb;Database=EventHubDb;Trusted_Connection=True;"
  }
}
```
