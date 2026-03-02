---
stepsCompleted:
  - step-01-init
  - step-02-discovery
  - step-02b-vision
  - step-02c-executive-summary
  - step-03-success
  - step-04-journeys
  - step-05-domain
  - step-07-project-type
  - step-08-scoping
  - step-09-functional
  - step-10-nonfunctional
  - step-11-polish
  - step-12-complete
inputDocuments:
  - 'Test_Task_NET_Azure_FullStack_BMAD (1).docx'
workflowType: 'prd'
projectType: 'Web Application (SPA + API + Event-Driven Processing)'
domain: 'Analytics / Event Tracking'
domainComplexity: 'Standard'
projectContext: 'Greenfield'
---

# Product Requirements Document - EventHub

**Author:** Yaromyr
**Date:** 2026-03-02

## Executive Summary

### Product Vision

EventHub is a user event collection and viewing system that enables users to create, publish, and browse behavioral events (PageView, Click, Purchase) through a web interface. Events flow through an asynchronous pipeline — from Angular SPA to .NET API to Azure Service Bus to Azure Function — before persisting to a database. The system demonstrates a modern cloud-native, event-driven architecture on Azure.

### Target Users

- **Application operators** who need to track and review user behavioral events
- **Developers/evaluators** reviewing full-stack Azure architecture patterns

### Key Differentiator

End-to-end event-driven architecture using Azure Service Bus for decoupled, reliable event processing with a clean separation between event ingestion (API) and event persistence (Azure Function).

### Core Value Proposition

Users can create behavioral events through a web form and immediately browse, filter, and sort the full event history — backed by a reliable, asynchronous processing pipeline.

## Success Criteria

| # | Criterion | Measurement |
|---|-----------|-------------|
| SC-1 | Users can create events through the web UI | Event form submission succeeds and event appears in the events table |
| SC-2 | Events are published to Azure Service Bus | API returns 202 Accepted and message appears on the queue |
| SC-3 | Azure Function processes events reliably | Messages are consumed from the queue and persisted to the database within 5 seconds |
| SC-4 | Users can filter and sort events | Table supports filtering by Type, UserId, date range; sorting by any column |
| SC-5 | System handles errors gracefully | Failed messages route to dead-letter queue; API returns appropriate error responses |

## Product Scope

### MVP (In Scope)

- Angular SPA with event creation form and event list table
- .NET Web API with `POST /api/events` and `GET /api/events`
- Azure Service Bus integration (queue-based messaging)
- Azure Function with Service Bus trigger for event persistence
- Azure SQL or Cosmos DB storage
- Filtering and sorting on the events table
- Error handling and structured logging
- Infrastructure as Code (Bicep)
- README with architecture overview and run instructions

### Growth Phase (Bonus — Optional)

- SignalR for live event updates on the UI
- CI/CD pipeline via GitHub Actions
- Application Insights monitoring integration

### Out of Scope

- User authentication and authorization
- Multi-tenancy
- Production deployment (source code only)
- Event analytics or dashboards
- Data export functionality

## User Journeys

### UJ-1: Create an Event

**Actor:** Application Operator
**Trigger:** User wants to record a behavioral event

1. User opens the EventHub web application
2. User fills in the event creation form (UserId, Type dropdown, Description)
3. User submits the form
4. System validates input and sends event to the API
5. API publishes event to Azure Service Bus and returns confirmation
6. UI displays success feedback
7. Azure Function picks up the message and saves to database

**Success:** Event is persisted and appears in the events list

### UJ-2: Browse and Filter Events

**Actor:** Application Operator
**Trigger:** User wants to review recorded events

1. User navigates to the events list view
2. System loads and displays events in a paginated table
3. User applies filters (by event Type, UserId, date range)
4. System refreshes the table with filtered results
5. User sorts by column (CreatedAt, Type, UserId)
6. System reorders the table accordingly

**Success:** User finds the events they are looking for

### UJ-3: Handle Failed Event Submission

**Actor:** Application Operator
**Trigger:** Event submission fails (validation error, service unavailable)

1. User submits an event with invalid data
2. System displays validation errors inline on the form
3. User corrects the data and resubmits
4. If the API or Service Bus is unavailable, system shows an appropriate error message

**Success:** User understands what went wrong and can retry

## Data Model

### Event Entity

| Field | Type | Constraints |
|-------|------|-------------|
| Id | GUID | Primary key, auto-generated |
| UserId | string | Required, non-empty |
| Type | Enum (PageView, Click, Purchase) | Required |
| Description | string | Required, non-empty |
| CreatedAt | DateTime (UTC) | Auto-set on creation |

## Functional Requirements

### FR-1: Event Creation (API)

- **FR-1.1:** API exposes `POST /api/events` endpoint accepting JSON body with `UserId`, `Type`, and `Description`
- **FR-1.2:** API validates that `UserId` is non-empty, `Type` is a valid enum value, and `Description` is non-empty
- **FR-1.3:** On valid input, API publishes event message to Azure Service Bus queue named `events`
- **FR-1.4:** API returns `202 Accepted` with the generated event ID on successful publish
- **FR-1.5:** API returns `400 Bad Request` with validation error details for invalid input

### FR-2: Event Retrieval (API)

- **FR-2.1:** API exposes `GET /api/events` endpoint returning a paginated list of events
- **FR-2.2:** Endpoint supports query parameters: `type`, `userId`, `fromDate`, `toDate`, `sortBy`, `sortDescending`, `page`, `pageSize`
- **FR-2.3:** Default sort is `CreatedAt` descending
- **FR-2.4:** Default page size is 20 with a maximum of 100
- **FR-2.5:** Response includes total count for pagination support

### FR-3: Event Processing (Azure Function)

- **FR-3.1:** Azure Function triggers on messages arriving in the `events` Service Bus queue
- **FR-3.2:** Function deserializes the event message and persists it to the database
- **FR-3.3:** Failed messages (after retry) are routed to the dead-letter queue
- **FR-3.4:** Function logs processing outcome (success/failure) with event ID

### FR-4: Event Creation Form (Angular)

- **FR-4.1:** Form uses Angular Reactive Forms with fields: UserId (text input), Type (dropdown: PageView, Click, Purchase), Description (textarea)
- **FR-4.2:** All fields are required with inline validation messages
- **FR-4.3:** Form displays a success notification on successful submission
- **FR-4.4:** Form displays error messages from the API on failure
- **FR-4.5:** Submit button is disabled while request is in-flight

### FR-5: Event List Table (Angular)

- **FR-5.1:** Table displays columns: Id, UserId, Type, Description, CreatedAt
- **FR-5.2:** Table supports filter controls for Type (dropdown), UserId (text input), and date range (from/to date pickers)
- **FR-5.3:** Table supports sorting by clicking column headers
- **FR-5.4:** Table supports pagination controls (previous/next, page size selector)
- **FR-5.5:** Table displays a loading indicator while fetching data
- **FR-5.6:** Table displays an empty state message when no events match filters

## Non-Functional Requirements

### NFR-1: Performance

- **NFR-1.1:** API `GET /api/events` responds within 500ms for up to 10,000 events in the database
- **NFR-1.2:** API `POST /api/events` responds within 300ms including Service Bus publish
- **NFR-1.3:** Azure Function processes a queued message and persists to database within 5 seconds of message arrival

### NFR-2: Reliability

- **NFR-2.1:** Failed Service Bus messages retry up to 3 times before dead-lettering
- **NFR-2.2:** API returns structured error responses (JSON) for all error conditions
- **NFR-2.3:** All components implement structured logging with correlation IDs where applicable

### NFR-3: Maintainability

- **NFR-3.1:** Solution follows clean project structure with shared models in a common library
- **NFR-3.2:** API uses dependency injection for all services
- **NFR-3.3:** Angular app follows standard module/component structure with separation of services and components

### NFR-4: Developer Experience

- **NFR-4.1:** README documents architecture, local setup instructions, and trade-off explanations
- **NFR-4.2:** Infrastructure as Code (Bicep) defines all Azure resources for reproducible deployment
- **NFR-4.3:** Local development uses emulators/connection strings for Service Bus and database

## Technical Constraints

- Backend: .NET 8 (C#), ASP.NET Core Web API
- Frontend: Angular with TypeScript, Reactive Forms, SCSS
- Cloud: Azure (App Service, Service Bus, Function App, Azure SQL or Cosmos DB)
- IaC: Bicep templates
- Source code only — no deployment required
- BMAD methodology must be followed for project planning and documentation

## Architecture Overview

```
┌──────────────┐     POST /api/events     ┌──────────────┐
│  Angular SPA │ ──────────────────────── │  .NET Web API │
│  (EventHub   │     GET /api/events      │  (App Service)│
│   .Web)      │ ◄─────────────────────── │               │
└──────────────┘                          └───────┬───────┘
                                                  │ Publish
                                                  ▼
                                          ┌──────────────┐
                                          │ Azure Service│
                                          │    Bus Queue │
                                          └───────┬──────┘
                                                  │ Trigger
                                                  ▼
                                          ┌──────────────┐
                                          │Azure Function│
                                          │  (Processor) │
                                          └───────┬──────┘
                                                  │ Write
                                                  ▼
                                          ┌──────────────┐
                                          │  Azure SQL / │
                                          │  Cosmos DB   │
                                          └──────────────┘
```

## Trade-offs and Decisions

| Decision | Rationale |
|----------|-----------|
| Azure Service Bus over direct DB write | Decouples ingestion from persistence; enables retry/dead-letter; demonstrates event-driven architecture |
| Azure SQL over Cosmos DB | Simpler schema, familiar relational model, lower cost for this use case; Cosmos DB is a valid alternative for higher scale |
| net8.0 over net10.0 | LTS release with best Azure Functions isolated worker support |
| Isolated worker model for Functions | Recommended model for .NET Azure Functions v4; in-process is deprecated |
| Reactive Forms over Template-driven | Better validation control, testability, and is the requirement |
| Bicep over Terraform | Native Azure IaC, no additional tooling required |
