# EventHub — Sprint Planning

**Project:** EventHub
**Date:** 2026-03-02
**Author:** Yaromyr
**Planning Method:** BMAD
**Input Documents:** `prd.md`, `epics.md`, `architecture.md`

---

## Summary

| # | Sprint | Goal | Stories | Story Points | Duration |
|---|--------|------|---------|--------------|----------|
| 1 | Sprint 1 — Backend Foundation | Core event ingestion pipeline + infrastructure | 1.1, 1.2, 1.3, 1.4, 1.5, 4.1, 4.3 | 21 | 2 weeks |
| 2 | Sprint 2 — Frontend & Completion | Event browsing UI, creation form, docs | 2.1, 2.2, 2.3, 2.4, 3.1, 3.2, 3.3, 4.2 | 24 | 2 weeks |

**Total:** 15 stories · 45 story points · 4 weeks

---

## Story Point Scale

| Points | Effort |
|--------|--------|
| 1 | Trivial — config change, one-liner |
| 2 | Small — single class/component, well-understood |
| 3 | Medium — multi-file, standard pattern |
| 5 | Large — cross-cutting, integration work |
| 8 | Extra-large — complex, multiple unknowns |

---

## Sprint 1 — Backend Foundation

**Sprint Goal:** The core event ingestion pipeline is operational end-to-end — a POST to the API publishes to Service Bus, the Azure Function processes the message, and the event is persisted to the database. Infrastructure is provisioned and the Angular shell app is routable.

**Duration:** 2026-03-02 → 2026-03-13
**Capacity:** 21 story points

### Sprint 1 Backlog

| # | Story | Epic | SP | Priority | Dependencies |
|---|-------|------|----|----------|--------------|
| 1 | [1.1] Shared Event Model & Database Schema | Epic 1 | 3 | 🔴 Blocker | — |
| 2 | [4.1] Bicep Infrastructure Templates | Epic 4 | 3 | 🔴 Blocker | — |
| 3 | [1.3] Service Bus Publisher Service | Epic 1 | 3 | 🟠 High | 1.1 |
| 4 | [1.2] Event Creation API Endpoint | Epic 1 | 3 | 🟠 High | 1.1, 1.3 |
| 5 | [1.5] Global Error Handling Middleware (API) | Epic 1 | 2 | 🟠 High | 1.2 |
| 6 | [1.4] Azure Function Event Processor | Epic 1 | 5 | 🟡 Medium | 1.1, 4.1 |
| 7 | [4.3] Angular App Layout & Routing | Epic 4 | 2 | 🟡 Medium | — |

**Sprint 1 Total: 21 SP**

### Sprint 1 — Story Detail

---

#### Story 1.1 · Shared Event Model & Database Schema · 3 SP

**Epic:** Epic 1 — Event Ingestion Pipeline
**Priority:** 🔴 Blocker (dependency for all other stories)
**Assignee:** Backend Dev

**Goal:** Define the canonical `Event` entity, DTOs, and database migration in `EventHub.Shared` so all components share a consistent data model.

**Deliverables:**
- `Event` entity with: `Id` (GUID, PK, auto-generated), `UserId` (string, required), `Type` (enum: PageView, Click, Purchase), `Description` (string, required), `CreatedAt` (DateTime UTC, auto-set)
- `CreateEventRequest` DTO with `DataAnnotation` validation (`[Required]`, `[EnumDataType]`, whitespace-rejection)
- `EventResponse` DTO mapping all Event fields
- `PagedResult<T>` generic wrapper with `Items`, `TotalCount`, `Page`, `PageSize`
- EF Core migration creating `Events` table with proper column types; `Id` defaulting to `newid()`, `CreatedAt` defaulting to `getutcdate()`

**Acceptance Criteria:** See `epics.md` → Story 1.1

**Definition of Done:**
- [ ] Compiles without warnings
- [ ] Migration applied successfully on local SQL
- [ ] Unit test verifies DTO validation rejects empty and whitespace-only values
- [ ] Reviewed by team

---

#### Story 4.1 · Bicep Infrastructure Templates · 3 SP

**Epic:** Epic 4 — Infrastructure & Documentation
**Priority:** 🔴 Blocker (Function App and SQL depend on provisioned resources)
**Assignee:** DevOps / Backend Dev

**Goal:** Define all Azure resources in Bicep so infrastructure is reproducible and environment-isolated.

**Deliverables:**
- `infra/main.bicep` defining: App Service + Plan (API), Service Bus namespace + `events` queue (maxDeliveryCount: 10), Function App + Consumption Plan + Storage Account, Azure SQL Server + DB, Application Insights
- `infra/parameters.dev.bicepparam` for dev environment
- No hardcoded credentials — SQL admin password must be a `@secure()` parameter; managed identity or secure Key Vault reference for connection strings
- Application Insights instrumentation key wired into App Service and Function App settings
- `az bicep build` passes with no errors

**Acceptance Criteria:** See `epics.md` → Story 4.1 + Review Follow-ups

**Definition of Done:**
- [ ] `az bicep build infra/main.bicep` exits 0
- [ ] No hardcoded secrets in any Bicep file
- [ ] Duplicate detection policy decision documented (either enabled on queue OR README updated to remove dedup claim)
- [ ] Reviewed by team

---

#### Story 1.3 · Service Bus Publisher Service · 3 SP

**Epic:** Epic 1 — Event Ingestion Pipeline
**Priority:** 🟠 High
**Assignee:** Backend Dev
**Depends On:** Story 1.1

**Goal:** Provide a testable, DI-injectable abstraction for publishing event messages to Azure Service Bus.

**Deliverables:**
- `IServiceBusPublisher` interface with `PublishEventAsync(Event event)` method
- `ServiceBusPublisher` implementation using `Azure.Messaging.ServiceBus` SDK
- Serializes event as JSON (`application/json`), sets `MessageId` to event `Id`
- Reads connection string + queue name from `ServiceBus:ConnectionString` / `ServiceBus:QueueName` config
- Registered as singleton in DI

**Acceptance Criteria:** See `epics.md` → Story 1.3

**Definition of Done:**
- [ ] Unit test mocks `IServiceBusPublisher` and verifies call contract
- [ ] Integration test (or manual verification) confirms message lands on queue
- [ ] Reviewed by team

---

#### Story 1.2 · Event Creation API Endpoint · 3 SP

**Epic:** Epic 1 — Event Ingestion Pipeline
**Priority:** 🟠 High
**Assignee:** Backend Dev
**Depends On:** Story 1.1, Story 1.3

**Goal:** Expose `POST /api/events` that validates input, publishes to Service Bus, and returns `202 Accepted`.

**Deliverables:**
- `EventsController.CreateEvent` action → `POST /api/events`
- Returns `202 Accepted` with `{ "id": "...", "message": "Event accepted for processing" }`
- Returns `400 Bad Request` (ProblemDetails) for invalid input
- Whitespace-only `UserId` and `Description` rejected with 400
- Uses `IEventService` which uses `IServiceBusPublisher`

**Acceptance Criteria:** See `epics.md` → Story 1.2

**Definition of Done:**
- [ ] Integration test covers 202 happy path and 400 validation paths
- [ ] Postman / curl smoke test passes
- [ ] Reviewed by team

---

#### Story 1.5 · Global Error Handling Middleware (API) · 2 SP

**Epic:** Epic 1 — Event Ingestion Pipeline
**Priority:** 🟠 High
**Assignee:** Backend Dev
**Depends On:** Story 1.2

**Goal:** Ensure the API never returns raw stack traces; all errors produce structured JSON.

**Deliverables:**
- `ExceptionHandlingMiddleware` registered early in the pipeline
- Maps known exception types to appropriate HTTP status codes (e.g., `ArgumentException` → 400)
- Returns `ProblemDetails` JSON body for all errors
- Development environment includes exception details; Production omits them
- Exception logged via `ILogger` with full details

**Acceptance Criteria:** See `epics.md` → Story 1.5

**Definition of Done:**
- [ ] Unit test verifies middleware catches exception and returns 500 ProblemDetails
- [ ] Development vs Production behavior verified
- [ ] Reviewed by team

---

#### Story 1.4 · Azure Function Event Processor · 5 SP

**Epic:** Epic 1 — Event Ingestion Pipeline
**Priority:** 🟡 Medium
**Assignee:** Backend Dev
**Depends On:** Story 1.1, Story 4.1 (queue must exist)

**Goal:** Implement isolated-worker Azure Function that consumes Service Bus messages and persists events to the database.

**Deliverables:**
- `EventProcessorFunction` with `[ServiceBusTrigger]` on `events` queue (isolated worker model)
- Calls `IEventPersistenceService.SaveEventAsync(event)`
- `EventPersistenceService` inserts event via EF Core DbContext
- Structured log on success (`Event {id} persisted`) and failure (exception + event details)
- On failure, message abandoned → retried by Service Bus up to `maxDeliveryCount: 10` → then dead-lettered
- `ConnectionStrings:DefaultConnection` for DB; consistent with API

**Acceptance Criteria:** See `epics.md` → Story 1.4

**Definition of Done:**
- [ ] Function triggered locally via Azurite / Service Bus emulator
- [ ] Unit test verifies persistence service and error path (abandoned message)
- [ ] Event visible in DB after end-to-end test
- [ ] Reviewed by team

---

#### Story 4.3 · Angular App Layout & Routing · 2 SP

**Epic:** Epic 4 — Infrastructure & Documentation
**Priority:** 🟡 Medium
**Assignee:** Frontend Dev
**Depends On:** —

**Goal:** Establish the Angular app shell — layout component with header, navigation, and routing — so Sprint 2 feature stories have a working home.

**Deliverables:**
- `LayoutComponent` with header ("EventHub") and nav links ("Events", "Create Event")
- `app.routes.ts`: `/events` → `EventListComponent`, `/create` → `EventFormComponent`, `` → redirect to `/events`
- `environment.ts` defines `apiUrl` (default: `http://localhost:5200`)
- Scaffold placeholder content removed from `app.html`
- Routing tested: both routes navigate without errors (stub components acceptable)

**Acceptance Criteria:** See `epics.md` → Story 4.3

**Definition of Done:**
- [ ] `ng serve` starts without errors
- [ ] Navigation works between routes
- [ ] No Angular scaffold placeholder content visible
- [ ] Reviewed by team

---

### Sprint 1 — Definition of Done (Sprint Level)

- [ ] All Sprint 1 stories meet individual DoD
- [ ] End-to-end smoke test: `POST /api/events` → Service Bus → Function → DB persisted
- [ ] `az bicep build` passes
- [ ] Angular app runs locally with correct routing
- [ ] All unit/integration tests passing in CI
- [ ] No HIGH or CRITICAL severity open bugs from this sprint

---

## Sprint 2 — Frontend & Completion

**Sprint Goal:** Users can create events through the Angular form and browse, filter, sort, and paginate the full event history. The system is fully documented and all MVP acceptance criteria are satisfied.

**Duration:** 2026-03-16 → 2026-03-27
**Capacity:** 24 story points

### Sprint 2 Backlog

| # | Story | Epic | SP | Priority | Dependencies |
|---|-------|------|----|----------|--------------|
| 1 | [2.1] Event Retrieval API Endpoint | Epic 2 | 5 | 🔴 Blocker | Sprint 1 complete |
| 2 | [3.1] Event Creation Form | Epic 3 | 3 | 🔴 Blocker | Sprint 1 (4.3) |
| 3 | [3.3] Angular HTTP Error Interceptor | Epic 3 | 2 | 🟠 High | 3.1 |
| 4 | [3.2] Event Form Submission & Feedback | Epic 3 | 3 | 🟠 High | 3.1, 3.3 |
| 5 | [2.2] Event List Angular Component | Epic 2 | 3 | 🟠 High | 2.1 |
| 6 | [2.3] Event List Filtering | Epic 2 | 3 | 🟡 Medium | 2.2 |
| 7 | [2.4] Event List Sorting & Pagination | Epic 2 | 3 | 🟡 Medium | 2.2 |
| 8 | [4.2] README Documentation | Epic 4 | 2 | 🟡 Medium | All stories |

**Sprint 2 Total: 24 SP**

### Sprint 2 — Story Detail

---

#### Story 2.1 · Event Retrieval API Endpoint · 5 SP

**Epic:** Epic 2 — Event Browsing & Filtering
**Priority:** 🔴 Blocker (all frontend list stories depend on this)
**Assignee:** Backend Dev
**Depends On:** Story 1.1 (Sprint 1)

**Goal:** Expose `GET /api/events` with filtering, sorting, and pagination that the Angular table consumes.

**Deliverables:**
- `EventsController.GetEvents` action → `GET /api/events`
- Query parameters: `type`, `userId`, `fromDate`, `toDate`, `sortBy` (createdAt | type | userId), `sortDescending`, `page`, `pageSize` (max 100, default 20)
- Returns `PagedResult<EventResponse>` with `{ items, totalCount, page, pageSize }`
- Default sort: `createdAt` descending
- Unspecified filters ignored (not applied)
- Response within 500ms for up to 10,000 events (NFR-1.1)

**Acceptance Criteria:** See `epics.md` → Story 2.1

**Definition of Done:**
- [ ] Integration tests cover: default response, all filter combinations, sort variations, pagination boundary cases, pageSize cap
- [ ] Performance spot-check with 10k seed data (~500ms)
- [ ] Reviewed by team

---

#### Story 3.1 · Event Creation Form · 3 SP

**Epic:** Epic 3 — Event Creation UI
**Priority:** 🔴 Blocker
**Assignee:** Frontend Dev
**Depends On:** Story 4.3 (Sprint 1)

**Goal:** Build the Angular Reactive Form for event creation with proper validation.

**Deliverables:**
- `EventFormComponent` with `FormGroup`: `userId` (text), `type` (dropdown: PageView, Click, Purchase), `description` (textarea)
- All fields `Validators.required` + custom whitespace validator
- Inline validation error messages on blur
- Submit button disabled when form is invalid
- Dropdown displays human-readable labels (`PageView` → `Page View`, etc.)
- Accessibility: `aria-invalid`, `aria-describedby`, `role="alert"` on error messages

**Acceptance Criteria:** See `epics.md` → Story 3.1

**Definition of Done:**
- [ ] Unit tests: form creation, validation rules, disabled state of submit button
- [ ] Whitespace-only inputs rejected
- [ ] Reviewed by team

---

#### Story 3.3 · Angular HTTP Error Interceptor · 2 SP

**Epic:** Epic 3 — Event Creation UI
**Priority:** 🟠 High
**Assignee:** Frontend Dev
**Depends On:** Story 3.1

**Goal:** Centralize HTTP error handling via an Angular interceptor so all components get consistent error objects.

**Deliverables:**
- `errorInterceptor` function registered in `app.config.ts` via `provideHttpClient(withInterceptors([errorInterceptor]))`
- 4xx/5xx errors logged to console and re-thrown
- Network errors (status === 0) produce a normalized user-friendly error object
- Unit tests for 400, 500, and network error scenarios

**Acceptance Criteria:** See `epics.md` → Story 3.3

**Definition of Done:**
- [ ] Unit tests cover all three error paths
- [ ] Reviewed by team

---

#### Story 3.2 · Event Form Submission & Feedback · 3 SP

**Epic:** Epic 3 — Event Creation UI
**Priority:** 🟠 High
**Assignee:** Frontend Dev
**Depends On:** Story 3.1, Story 3.3

**Goal:** Connect the event form to the API and provide clear submission feedback.

**Deliverables:**
- `EventService.createEvent(request)` calls `POST /api/events` via `HttpClient`
- `onSubmit()` duplicate-submit guard (flag set at start, cleared on response)
- Submit button shows loading state (disabled + spinner / text change) while in-flight
- On `202 Accepted`: success notification displayed, form reset to explicit initial values
- On `400`: API validation errors shown on form (toast or inline)
- On `500` / network error: generic error message ("Failed to create event. Please try again.")
- If events list is visible, it refreshes after successful submission

**Acceptance Criteria:** See `epics.md` → Story 3.2

**Definition of Done:**
- [ ] Unit tests: success path (form reset + notification), 400 path (error display), 500 / network error path
- [ ] Duplicate-submit guard verified (double-click test)
- [ ] Reviewed by team

---

#### Story 2.2 · Event List Angular Component · 3 SP

**Epic:** Epic 2 — Event Browsing & Filtering
**Priority:** 🟠 High
**Assignee:** Frontend Dev
**Depends On:** Story 2.1

**Goal:** Display events in a table using `GET /api/events` with loading and empty states.

**Deliverables:**
- `EventListComponent` with table columns: Id, UserId, Type, Description, CreatedAt
- `EventService.getEvents(params)` calls `GET /api/events` with query params
- Loading indicator while fetching
- Empty state message "No events found" when no results
- `CreatedAt` formatted in local timezone (human-readable)

**Acceptance Criteria:** See `epics.md` → Story 2.2

**Definition of Done:**
- [ ] Unit tests: data render, loading state, empty state
- [ ] Reviewed by team

---

#### Story 2.3 · Event List Filtering · 3 SP

**Epic:** Epic 2 — Event Browsing & Filtering
**Priority:** 🟡 Medium
**Assignee:** Frontend Dev
**Depends On:** Story 2.2

**Goal:** Let users filter the events table by type, user ID, and date range.

**Deliverables:**
- Type dropdown filter (PageView, Click, Purchase, All)
- UserId text input filter with 300ms debounce
- From-date and to-date pickers
- Clearing a filter removes it and refreshes the table
- All active filters combined and sent as query params to `GET /api/events`

**Acceptance Criteria:** See `epics.md` → Story 2.3

**Definition of Done:**
- [ ] Manual test: each filter applied individually and in combination
- [ ] Unit test: filter param construction
- [ ] Reviewed by team

---

#### Story 2.4 · Event List Sorting & Pagination · 3 SP

**Epic:** Epic 2 — Event Browsing & Filtering
**Priority:** 🟡 Medium
**Assignee:** Frontend Dev
**Depends On:** Story 2.2

**Goal:** Let users sort by column and navigate through pages of events.

**Deliverables:**
- Column header click sorts ascending; second click sorts descending; sort indicator arrow shown
- Sortable columns: CreatedAt, Type, UserId
- Pagination controls: previous/next buttons, current page info, total pages
- Page size selector: 10, 20, 50
- API called with updated `page`, `pageSize`, `sortBy`, `sortDescending` on every change
- Loading indicator shown during fetch

**Acceptance Criteria:** See `epics.md` → Story 2.4

**Definition of Done:**
- [ ] Unit test: sort direction toggle, pagination param construction
- [ ] Manual test: sort + filter + pagination combined
- [ ] Reviewed by team

---

#### Story 4.2 · README Documentation · 2 SP

**Epic:** Epic 4 — Infrastructure & Documentation
**Priority:** 🟡 Medium
**Assignee:** Tech Lead / Any Dev
**Depends On:** All stories (written last)

**Goal:** Deliver a comprehensive README that allows a developer to understand, set up, and run the project from scratch.

**Deliverables:**
- Project overview and purpose
- Architecture diagram (text/ASCII)
- Technology stack with versions
- Prerequisites: .NET 8 SDK, Node.js 20+, Angular CLI, Azure Functions Core Tools v4, Azure CLI
- Local setup — step-by-step for all three components (API, Function, Angular)
- How to run each component
- API endpoint docs: `POST /api/events`, `GET /api/events` (all query params)
- Trade-off explanations (Service Bus, Azure SQL, isolated worker, etc.)
- Project structure overview
- Correct local Service Bus emulation guidance (not Azurite for Service Bus)

**Acceptance Criteria:** See `epics.md` → Story 4.2 + Review Follow-ups

**Definition of Done:**
- [ ] A developer unfamiliar with the project can follow README and start all components
- [ ] No incorrect/misleading setup instructions (esp. Service Bus emulation)
- [ ] Reviewed by team

---

### Sprint 2 — Definition of Done (Sprint Level)

- [ ] All Sprint 2 stories meet individual DoD
- [ ] Full end-to-end user journey verified: Create event → confirm in list → filter by type/userId → sort/paginate
- [ ] All unit tests pass in CI (backend + Angular)
- [ ] No HIGH severity open bugs
- [ ] README reviewed and accurate
- [ ] All PRD Success Criteria (SC-1 through SC-5) verified

---

## Product Backlog (Post-MVP / Bonus)

> These items are **out of scope** for Sprint 1 and Sprint 2 but are tracked for future consideration per PRD Growth Phase.

| # | Item | Note |
|---|------|------|
| B-1 | SignalR live event updates | PRD Growth Phase |
| B-2 | CI/CD pipeline via GitHub Actions | PRD Growth Phase |
| B-3 | Application Insights monitoring integration | PRD Growth Phase |
| B-4 | Return `Accepted(response)` instead of `AcceptedAtAction(..., null, response)` | Low-priority AI-Review item |

---

## Risk Register

| # | Risk | Likelihood | Impact | Mitigation |
|---|------|------------|--------|------------|
| R-1 | Local Service Bus connectivity issues | Medium | High | Use Azurite for blobs only; Service Bus requires a real namespace or `ServiceBusClient` with named pipe emulator — document clearly in README |
| R-2 | EF Core migration conflicts on team branches | Low | Medium | Baseline migration in Story 1.1; team rebase before adding new migrations |
| R-3 | Azure SQL managed identity complexity in local env | Medium | Medium | Use SQL auth with secrets in `secrets.json` (excluded from git) for local dev; managed identity for deployed env |
| R-4 | Story 1.4 (Function) blocked by missing queue | Medium | High | Story 4.1 (Bicep) is parallel and day-1; local dev can start without actual Azure if queue created manually |
| R-5 | Frontend/backend API contract drift | Low | High | Shared DTOs in `EventHub.Shared` are single source of truth; reviewed in Story 1.1 |

---

## Velocity Reference

| Sprint | Committed | Completed | Velocity |
|--------|-----------|-----------|----------|
| Sprint 1 | 21 SP | — | — |
| Sprint 2 | 24 SP | — | — |

*Update velocity after each sprint retrospective.*
