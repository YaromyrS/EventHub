---
stepsCompleted:
  - step-01-validate-prerequisites
  - step-02-design-epics
  - step-03-create-stories
  - step-04-final-validation
inputDocuments:
  - 'prd.md'
  - 'architecture.md'
---

# EventHub - Epic Breakdown

## Overview

This document provides the complete epic and story breakdown for EventHub, decomposing the requirements from the PRD and Architecture decisions into implementable stories organized by user value.

## Requirements Inventory

### Functional Requirements

- **FR-1:** Event Creation API (5 sub-requirements) — POST /api/events with validation + Service Bus publish
- **FR-2:** Event Retrieval API (5 sub-requirements) — GET /api/events with filtering, sorting, pagination
- **FR-3:** Event Processing (4 sub-requirements) — Service Bus trigger → database persistence
- **FR-4:** Event Creation Form (5 sub-requirements) — Angular Reactive Forms with validation
- **FR-5:** Event List Table (6 sub-requirements) — Filterable, sortable, paginated table

### Non-Functional Requirements

- **NFR-1:** Performance — API < 500ms, Function < 5s
- **NFR-2:** Reliability — Dead-letter queue, structured errors, logging
- **NFR-3:** Maintainability — Clean structure, DI, shared models
- **NFR-4:** Developer Experience — README, IaC, local dev setup

### Additional Requirements

- Infrastructure as Code (Bicep) for all Azure resources
- README with architecture overview, setup instructions, trade-off explanations
- BMAD methodology artifacts

### FR Coverage Map

| Epic | FRs Covered | NFRs Addressed |
|------|-------------|----------------|
| Epic 1: Event Ingestion Pipeline | FR-1, FR-3 | NFR-1, NFR-2, NFR-3 |
| Epic 2: Event Browsing & Filtering | FR-2, FR-5 | NFR-1, NFR-3 |
| Epic 3: Event Creation UI | FR-4 | NFR-2, NFR-3 |
| Epic 4: Infrastructure & Documentation | — | NFR-4 |

## Epic List

1. **Epic 1: Event Ingestion Pipeline** — Users can submit events that flow through the API → Service Bus → Function → Database pipeline reliably
2. **Epic 2: Event Browsing & Filtering** — Users can browse, filter, sort, and paginate through stored events
3. **Epic 3: Event Creation UI** — Users can create events through a validated web form with feedback
4. **Epic 4: Infrastructure & Documentation** — Developers can understand, set up, and deploy the system

---

## Epic 1: Event Ingestion Pipeline

**Goal:** Enable the core event flow — from API ingestion through Service Bus to database persistence — so that events can be reliably created and stored.

**FRs:** FR-1.1, FR-1.2, FR-1.3, FR-1.4, FR-1.5, FR-3.1, FR-3.2, FR-3.3, FR-3.4
**NFRs:** NFR-1.2, NFR-1.3, NFR-2.1, NFR-2.2, NFR-2.3, NFR-3.1, NFR-3.2

---

### Story 1.1: Shared Event Model & Database Schema

As a developer,
I want the Event entity, DTOs, and database schema defined in a shared library,
So that all components use a consistent data model.

**Acceptance Criteria:**

**Given** the EventHub.Shared project exists
**When** the Event model is defined with Id (GUID), UserId (string), Type (enum: PageView, Click, Purchase), Description (string), CreatedAt (DateTime)
**Then** the model compiles and is referenceable from both API and Functions projects
**And** CreateEventRequest DTO has UserId, Type, Description with DataAnnotation validation ([Required], [EnumDataType])
**And** EventResponse DTO maps all Event fields
**And** PagedResult<T> generic wrapper includes Items, TotalCount, Page, PageSize

**Given** the EventHub.Api project has an EF Core DbContext
**When** the DbContext is configured with the Event entity
**Then** an EF Core migration creates the Events table with proper column types
**And** CreatedAt defaults to UTC now
**And** Id is auto-generated as a new GUID

---

### Story 1.2: Event Creation API Endpoint

As an application operator,
I want to submit events via a POST API endpoint,
So that events are accepted for asynchronous processing.

**Acceptance Criteria:**

**Given** the API is running
**When** a POST request is sent to `/api/events` with valid JSON body `{ "userId": "user1", "type": "Click", "description": "Button clicked" }`
**Then** the API returns `202 Accepted` with `{ "id": "guid-value", "message": "Event accepted for processing" }`
**And** the event message is published to the Azure Service Bus queue named `events`

**Given** the API is running
**When** a POST request is sent with missing or invalid fields (empty userId, invalid type, empty description)
**Then** the API returns `400 Bad Request` with ProblemDetails format including field-level validation errors

**Given** the EventsController uses IEventService
**When** the service is called
**Then** it generates a new GUID, sets CreatedAt to UTC now, serializes the event, and publishes to Service Bus via IServiceBusPublisher

---

### Story 1.3: Service Bus Publisher Service

As a developer,
I want a Service Bus publisher service abstracted behind an interface,
So that the API can publish event messages to Azure Service Bus reliably.

**Acceptance Criteria:**

**Given** IServiceBusPublisher interface is defined with `PublishEventAsync(Event event)` method
**When** ServiceBusPublisher is registered as a singleton in DI
**Then** it uses `ServiceBusClient` and `ServiceBusSender` from `Azure.Messaging.ServiceBus` SDK

**Given** a valid event is passed to `PublishEventAsync`
**When** the method executes
**Then** it serializes the event as JSON with content type `application/json`
**And** sets the ServiceBusMessage.MessageId to the event's Id (for idempotency)
**And** sends the message to the `events` queue

**Given** the Service Bus connection string is configured in `appsettings.json` under `ServiceBus:ConnectionString`
**When** the publisher is instantiated
**Then** it reads the connection string and queue name from configuration

---

### Story 1.4: Azure Function Event Processor

As an application operator,
I want events from the Service Bus queue to be automatically processed and saved to the database,
So that all submitted events are persisted reliably.

**Acceptance Criteria:**

**Given** a message arrives in the `events` Service Bus queue
**When** the EventProcessorFunction triggers
**Then** it deserializes the JSON message into an Event object
**And** calls IEventPersistenceService to save the event to the database

**Given** the event is valid
**When** EventPersistenceService.SaveEventAsync is called
**Then** the event is inserted into the Events table via EF Core DbContext
**And** a success log entry is written with the event Id

**Given** the event processing fails (deserialization error, DB error)
**When** the exception is caught
**Then** the error is logged with event details
**And** the message is abandoned (Service Bus retries up to maxDeliveryCount: 10, then dead-letters)

**Given** the Function project references EventHub.Shared
**When** the Function's DbContext is configured
**Then** it uses the same connection string pattern as the API (`ConnectionStrings:DefaultConnection`)

---

### Story 1.5: Global Error Handling Middleware (API)

As a developer,
I want unhandled exceptions in the API to return structured error responses,
So that the API never returns raw stack traces and always produces JSON error bodies.

**Acceptance Criteria:**

**Given** an unhandled exception occurs in any API endpoint
**When** the ExceptionHandlingMiddleware catches it
**Then** it returns a `500 Internal Server Error` with ProblemDetails JSON body
**And** the exception is logged with full details via ILogger

**Given** the middleware is registered in the pipeline
**When** a request triggers a known exception type (e.g., `ArgumentException`)
**Then** the middleware maps it to an appropriate HTTP status code (400 for argument errors)

**Given** the API is in Development environment
**When** an error occurs
**Then** the ProblemDetails includes exception details
**And** in Production, exception details are omitted

### Review Follow-ups (AI)

- [x] [AI-Review][HIGH] Add DB-level defaults for `Events.Id` (new GUID) and `Events.CreatedAt` (UTC now); align EF model and migration with Story 1.1 AC. [src/api/EventHub.Api/Data/EventHubDbContext.cs:25,40] [src/api/EventHub.Api/Data/Migrations/20260302112955_InitialCreate.cs:18,22]
- [x] [AI-Review][HIGH] Ensure missing `type` in `POST /api/events` is rejected with 400 instead of silently defaulting enum to `PageView`; update request model binding/validation accordingly. [src/shared/EventHub.Shared/DTOs/CreateEventRequest.cs:12-14]
- [x] [AI-Review][MEDIUM] Define and document Service Bus retry/dead-letter policy to match AC (`maxDeliveryCount: 10`), and ensure deployment/runtime config reflects it. [infra/main.bicep:57-60] [README.md:293-294]
- [x] [AI-Review][MEDIUM] Add backend automated tests for Epic 1 (API, ServiceBus publisher contract, function persistence/error paths) and map tests to Story 1.1–1.5 ACs. [EventHub.slnx:1-11]
- [x] [AI-Review][MEDIUM] Improve request validation for whitespace-only values (UserId/Description) to satisfy invalid-field handling expectations. [src/shared/EventHub.Shared/DTOs/CreateEventRequest.cs:8-17]
- [ ] [AI-Review][LOW] Return `Accepted(response)` instead of `AcceptedAtAction(..., null, response)` unless a concrete `Location` target is intended. [src/api/EventHub.Api/Controllers/EventsController.cs:32]

---

## Epic 2: Event Browsing & Filtering

**Goal:** Enable users to browse, filter, sort, and paginate through stored events via the API and Angular table component.

**FRs:** FR-2.1, FR-2.2, FR-2.3, FR-2.4, FR-2.5, FR-5.1, FR-5.2, FR-5.3, FR-5.4, FR-5.5, FR-5.6
**NFRs:** NFR-1.1, NFR-3.3

---

### Story 2.1: Event Retrieval API Endpoint

As an application operator,
I want to retrieve a paginated list of events with filtering and sorting,
So that I can browse through event history efficiently.

**Acceptance Criteria:**

**Given** events exist in the database
**When** a GET request is sent to `/api/events`
**Then** the API returns `200 OK` with `{ "items": [...], "totalCount": N, "page": 1, "pageSize": 20 }`
**And** events are sorted by CreatedAt descending by default

**Given** query parameters are provided: `?type=Click&userId=user1&fromDate=2026-01-01&toDate=2026-03-01`
**When** the request is processed
**Then** only events matching ALL provided filters are returned
**And** unspecified filters are ignored (not applied)

**Given** sorting parameters are provided: `?sortBy=type&sortDescending=false`
**When** the request is processed
**Then** events are sorted by the specified field in the specified direction
**And** sortBy accepts: `createdAt`, `type`, `userId`

**Given** pagination parameters are provided: `?page=2&pageSize=10`
**When** the request is processed
**Then** the response contains the correct page of results
**And** totalCount reflects the total matching events (not just the page)
**And** pageSize is capped at 100

---

### Story 2.2: Event List Angular Component

As an application operator,
I want to see a table of events in the web application,
So that I can view all recorded events at a glance.

**Acceptance Criteria:**

**Given** the EventHub web application is open
**When** the user navigates to the events page
**Then** a table is displayed with columns: Id, UserId, Type, Description, CreatedAt
**And** data is loaded from `GET /api/events` via EventService

**Given** data is being fetched from the API
**When** the request is in-flight
**Then** a loading indicator is displayed

**Given** no events exist or no events match current filters
**When** the table renders
**Then** an empty state message "No events found" is displayed

**Given** events are loaded
**When** the table renders
**Then** CreatedAt is formatted in local timezone (human-readable format)

---

### Story 2.3: Event List Filtering

As an application operator,
I want to filter the events table by type, user ID, and date range,
So that I can find specific events quickly.

**Acceptance Criteria:**

**Given** the events table is displayed
**When** the user selects a Type from the filter dropdown (PageView, Click, Purchase, or All)
**Then** the table refreshes showing only events of the selected type
**And** the API is called with the `type` query parameter

**Given** the events table is displayed
**When** the user enters a UserId in the filter text input
**Then** the table refreshes showing only events for that user (debounced 300ms)
**And** the API is called with the `userId` query parameter

**Given** the events table is displayed
**When** the user selects a from-date and/or to-date
**Then** the table refreshes showing only events within the date range
**And** the API is called with `fromDate` and/or `toDate` query parameters

**Given** multiple filters are applied
**When** the user clears a filter
**Then** that filter is removed and the table refreshes with remaining filters

---

### Story 2.4: Event List Sorting & Pagination

As an application operator,
I want to sort the events table by column and navigate through pages,
So that I can organize and browse large datasets.

**Acceptance Criteria:**

**Given** the events table is displayed
**When** the user clicks a column header (CreatedAt, Type, UserId)
**Then** the table sorts by that column ascending
**And** clicking the same header again toggles to descending
**And** a sort indicator arrow is shown on the active column

**Given** more events exist than the current page size
**When** the table renders
**Then** pagination controls are displayed showing current page, total pages, and navigation buttons (previous/next)
**And** a page size selector allows choosing between 10, 20, 50

**Given** the user changes page or page size
**When** the table refreshes
**Then** the API is called with updated `page` and `pageSize` parameters
**And** the loading indicator shows during fetch

---

## Epic 3: Event Creation UI

**Goal:** Enable users to create new events through a validated web form with clear feedback.

**FRs:** FR-4.1, FR-4.2, FR-4.3, FR-4.4, FR-4.5
**NFRs:** NFR-2.2

---

### Story 3.1: Event Creation Form

As an application operator,
I want to fill in an event creation form and submit it,
So that I can record new events in the system.

**Acceptance Criteria:**

**Given** the EventHub web application is open
**When** the user navigates to the event creation page (or section)
**Then** a form is displayed with:
- UserId: text input field
- Type: dropdown with options PageView, Click, Purchase
- Description: textarea field
- Submit button

**Given** the form is built with Angular Reactive Forms
**When** the component initializes
**Then** a FormGroup is created with FormControls for userId, type, and description
**And** all fields have `Validators.required`

**Given** a field is empty or invalid
**When** the user touches the field and moves away (blur)
**Then** an inline validation error message is displayed below the field (e.g., "UserId is required")

**Given** the form is invalid (any required field empty)
**When** the user looks at the submit button
**Then** the button is disabled

---

### Story 3.2: Event Form Submission & Feedback

As an application operator,
I want to receive clear feedback when I submit an event,
So that I know whether my event was accepted or if something went wrong.

**Acceptance Criteria:**

**Given** the form is valid and the user clicks Submit
**When** the POST request is sent to `/api/events`
**Then** the submit button shows a loading state (disabled + spinner or text change)
**And** the button remains disabled while the request is in-flight

**Given** the API returns `202 Accepted`
**When** the response is received
**Then** a success notification is displayed (e.g., "Event created successfully")
**And** the form is reset to empty state
**And** optionally the events list refreshes if visible

**Given** the API returns `400 Bad Request` with validation errors
**When** the response is received
**Then** the error messages from the API are displayed on the form (toast or inline)

**Given** the API returns a server error (500) or network error
**When** the response is received
**Then** a generic error message is displayed (e.g., "Failed to create event. Please try again.")

---

### Story 3.3: Angular HTTP Error Interceptor

As a developer,
I want HTTP errors to be intercepted and handled centrally,
So that error handling is consistent across all API calls.

**Acceptance Criteria:**

**Given** an Angular HttpInterceptor is registered
**When** any HTTP request returns a 4xx or 5xx error
**Then** the error is logged to the console
**And** the error is re-thrown so individual components can handle it

**Given** the interceptor is configured
**When** a network error occurs (no response)
**Then** it is caught and a user-friendly error is created

**Given** the interceptor is registered in `app.config.ts`
**When** the application bootstraps
**Then** the interceptor is active for all HttpClient requests via `provideHttpClient(withInterceptors([...]))`

### Review Follow-ups (AI)

- [x] [AI-Review][HIGH] Add unit tests for EventForm component (form creation, validation, submission success/error paths), EventService.createEvent(), and errorInterceptor. [src/web/EventHub.Web/src/app/components/event-form/event-form.spec.ts] [src/web/EventHub.Web/src/app/services/event.service.spec.ts] [src/web/EventHub.Web/src/app/interceptors/error.interceptor.spec.ts]
- [x] [AI-Review][HIGH] Fix broken scaffold test in app.spec.ts to assert actual app rendering behavior. [src/web/EventHub.Web/src/app/app.spec.ts]
- [x] [AI-Review][HIGH] Reject whitespace-only input for UserId and Description client-side via custom validator. [src/web/EventHub.Web/src/app/components/event-form/event-form.ts]
- [x] [AI-Review][HIGH] Remove unused Angular scaffold placeholder content from app.html. [src/web/EventHub.Web/src/app/app.html]
- [x] [AI-Review][MEDIUM] Reset form to explicit initial values after successful submission. [src/web/EventHub.Web/src/app/components/event-form/event-form.ts]
- [x] [AI-Review][MEDIUM] Add duplicate-submit guard at start of onSubmit(). [src/web/EventHub.Web/src/app/components/event-form/event-form.ts]
- [x] [AI-Review][MEDIUM] Create user-friendly normalized error object for network errors (status === 0) in interceptor. [src/web/EventHub.Web/src/app/interceptors/error.interceptor.ts]
- [x] [AI-Review][MEDIUM] Refresh event list when a new event is created and list is visible. [src/web/EventHub.Web/src/app/services/event.service.ts] [src/web/EventHub.Web/src/app/components/event-list/event-list.ts]
- [x] [AI-Review][MEDIUM] Add display formatting for EventType dropdown values (`PageView` → `Page View`). [src/web/EventHub.Web/src/app/components/event-form/event-form.ts] [src/web/EventHub.Web/src/app/components/event-form/event-form.html]
- [x] [AI-Review][MEDIUM] Add accessibility attributes (`aria-invalid`, `aria-describedby`, `role="alert"`, live regions) to form and notifications. [src/web/EventHub.Web/src/app/components/event-form/event-form.html]
- [x] [AI-Review][LOW] Standardize component metadata to `styleUrls` convention. [src/web/EventHub.Web/src/app/components/event-form/event-form.ts] [src/web/EventHub.Web/src/app/components/layout/layout.ts] [src/web/EventHub.Web/src/app/components/event-list/event-list.ts]
- [x] [AI-Review][LOW] Add runtime response-shape validation for `CreateEventResponse`. [src/web/EventHub.Web/src/app/models/event.model.ts] [src/web/EventHub.Web/src/app/services/event.service.ts]
- [x] [AI-Review][LOW] Add form initialization/loading-state scaffolding for future pre-fetch scenarios. [src/web/EventHub.Web/src/app/components/event-form/event-form.ts] [src/web/EventHub.Web/src/app/components/event-form/event-form.html]

---

## Epic 4: Infrastructure & Documentation

**Goal:** Provide Infrastructure as Code and documentation so developers can understand, set up, and deploy the system.

**NFRs:** NFR-4.1, NFR-4.2, NFR-4.3

---

### Story 4.1: Bicep Infrastructure Templates

As a developer,
I want Azure infrastructure defined as Bicep templates,
So that I can provision all required Azure resources reproducibly.

**Acceptance Criteria:**

**Given** the `infra/main.bicep` file exists
**When** the template is reviewed
**Then** it defines: Azure App Service (API), App Service Plan, Azure Service Bus namespace + queue, Azure Function App + consumption plan + storage account, Azure SQL Server + database, Application Insights

**Given** Bicep parameters are defined
**When** the `environment` parameter is set (e.g., `dev`)
**Then** all resource names include the environment suffix for isolation

**Given** the template is valid Bicep
**When** `az bicep build` is run
**Then** it compiles without errors

---

### Story 4.2: README Documentation

As a developer,
I want a comprehensive README,
So that I can understand the architecture, set up local development, and run the application.

**Acceptance Criteria:**

**Given** the README.md file exists at the project root
**When** a developer reads it
**Then** it contains:
- Project overview and purpose
- Architecture diagram (text-based)
- Technology stack with versions
- Prerequisites (Node.js, .NET 8 SDK, Angular CLI, Azure Functions Core Tools)
- Local development setup instructions (step-by-step)
- How to run each component (API, Function, Angular)
- API endpoint documentation (POST /api/events, GET /api/events with parameters)
- Trade-off explanations and design decisions
- Project structure overview

**Given** the README setup instructions are followed
**When** a developer with the prerequisites runs the commands
**Then** all three components start successfully

---

### Story 4.3: Angular App Layout & Routing

As an application operator,
I want a clean navigation layout with routing between event creation and event list views,
So that I can navigate the application intuitively.

**Acceptance Criteria:**

**Given** the Angular application loads
**When** the root URL is accessed
**Then** a layout component renders with a header showing "EventHub" and navigation links

**Given** the layout has navigation
**When** the user clicks "Events" link
**Then** they are routed to the event list view

**Given** the layout has navigation
**When** the user clicks "Create Event" link
**Then** they are routed to the event creation form view

**Given** app routes are configured in `app.routes.ts`
**When** routes are defined
**Then** `/events` maps to EventListComponent
**And** `/create` maps to EventFormComponent
**And** `` redirects to `/events`

**Given** the Angular app needs to call the API
**When** environment configuration is set up
**Then** `environment.ts` defines `apiUrl` pointing to the API base URL

### Review Follow-ups (AI)

- [x] [AI-Review][HIGH] Remove hardcoded SQL admin credentials from Bicep and replace with secure parameterization + Key Vault/secret reference pattern. [infra/main.bicep:134-135]
- [x] [AI-Review][HIGH] Align Azure SQL authentication strategy: either enable managed identity for App Service/Function and grant SQL access, or switch connection strings to SQL auth with securely sourced credentials (do not use `Authentication=Active Directory Default` without identity setup). [infra/main.bicep:31-47] [infra/main.bicep:95-123]
- [x] [AI-Review][HIGH] Resolve Service Bus deduplication mismatch: either enable duplicate detection on queue or update README claim about dedup behavior with `MessageId`. [infra/main.bicep:62-67] [README.md:255-259]
- [x] [AI-Review][MEDIUM] Wire Application Insights into App Service and Function App settings (instrumentation/connection string) to support documented observability goals. [infra/main.bicep:38-47] [infra/main.bicep:103-123] [infra/main.bicep:149-164]
- [x] [AI-Review][MEDIUM] Fix README prerequisite wording: remove Azurite as Service Bus emulation guidance and provide correct local Service Bus option(s). [README.md:48]
