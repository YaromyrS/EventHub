# EventHub — Full Project Retrospective

**Date:** 2026-03-02
**Facilitated by:** Bob (Scrum Master)
**Project Lead:** Yaromyr
**Scope:** Full project retrospective — all 4 epics, 15 stories

---

## Epic Summary

| Epic | Title | Stories | Status |
|------|-------|---------|--------|
| Epic 1 | Event Ingestion Pipeline | 5 / 5 | ✅ Done |
| Epic 2 | Event Browsing & Filtering | 4 / 4 | ✅ Done |
| Epic 3 | Event Creation UI | 3 / 3 | ✅ Done |
| Epic 4 | Infrastructure & Documentation | 3 / 3 | ✅ Done |
| **Total** | | **15 / 15** | ✅ **Complete** |

**Story Points Delivered:** 45 SP across 2 sprints (planned)
**PRD Success Criteria:** SC-1 through SC-5 — all met

---

## Team Participants

| Role | Agent |
|------|-------|
| 🏃 Scrum Master (Facilitator) | Bob |
| 📋 Product Owner | Alice |
| 💻 Senior Developer | Charlie |
| 🧪 QA Engineer | Dana |
| 💻 Junior Developer | Elena |
| 👤 Project Lead | Yaromyr |

---

## What Went Well

### Architecture & Structure
- Project structure is clean and follows the prescribed architecture exactly: `EventHub.Api` → `EventHub.Shared` → `EventHub.Functions` → `EventHub.Web`
- Shared library pattern held throughout all four epics — single source of truth for DTOs, entities, and models
- Dependency Injection used consistently across all backend components
- EF Core properly scoped to both API and Functions projects via shared DbContext

### Test Coverage
Backend test project covers five distinct concern areas — above average for this project scope:
- `EventServiceTests` — API service layer
- `ExceptionHandlingMiddlewareTests` — error handling middleware
- `EventProcessorFunctionTests` — Azure Function trigger logic
- `EventPersistenceServiceTests` — database persistence service
- `CreateEventRequestValidationTests` — DTO validation rules
- `DbContextModelConfigurationTests` — EF Core model configuration

### Feature Delivery
- All 15 stories implemented across all 4 epics
- Angular feature set complete: `event-form`, `event-list`, `layout` components; error interceptor; event service
- Bicep IaC defined for all required Azure resources

---

## Challenges & Patterns Identified

### Pattern 1: ACs not used as a verification checklist
**Frequency:** 7 HIGH severity AI-Review items across all epics

The most significant process failure of the project. Acceptance criteria were well-written and specific, but implementation did not use them as a line-by-line verification checklist before marking stories done. Examples:
- Story 1.1 AC explicitly required DB-level defaults for `Id` and `CreatedAt` — not implemented
- Story 1.2 AC explicitly required rejected 400 for invalid/missing `type` — not implemented (silently defaulted to `PageView`)
- Story 4.1 AC explicitly required no hardcoded credentials — credentials hardcoded in Bicep

**Root cause:** No per-story verification gate before status changed to `done`.

### Pattern 2: Local development environment broken
Both `dotnet run` and `dotnet ef database update` fail in the current state (exit code 1). A project that documents local setup instructions must have those instructions actually work. This is a trust-level issue for any developer picking up the project.

### Pattern 3: Infrastructure security gap
Hardcoded SQL admin credentials in `infra/main.bicep:134-135`. For a project specifically designed to demonstrate Azure cloud-native architecture, this is a meaningful credibility issue.

### Pattern 4: Cross-cutting consistency gaps
- Service Bus deduplication: README claims `MessageId` deduplication behavior, but the queue in Bicep does not have duplicate detection enabled — these contradict each other
- Application Insights defined in Bicep but not wired into App Service or Function App runtime settings — renders observability non-functional

### Genuine Strengths (not just shipped, but done right)
- Isolated worker model for Azure Functions (not deprecated in-process)
- `@secure()` and `@description()` patterns present in Bicep (partially)
- Error interceptor in Angular centralized for consistent handling
- HTTP error middleware in API covers development vs production detail exposure

---

## Action Items

### 🔴 Critical — Fix before any handoff or deployment

| # | Action | File(s) | Priority |
|---|--------|---------|----------|
| C-1 | Fix `dotnet run` failure — diagnose API startup error | `src/api/EventHub.Api/` | 🔴 Blocker |
| C-2 | Fix `dotnet ef database update` failure — LocalDB unavailable or connection string misconfigured | `src/api/EventHub.Api/appsettings.Development.json` | 🔴 Blocker |
| C-3 | Remove hardcoded SQL admin credentials from Bicep; use `@secure()` param | `infra/main.bicep:134-135` | 🔴 Security |
| C-4 | Fix enum validation: `POST /api/events` with missing or invalid `type` must return 400, not silently default to `PageView` | `src/shared/EventHub.Shared/DTOs/CreateEventRequest.cs` | 🔴 Required AC |
| C-5 | Align Service Bus dedup: either enable duplicate detection on the queue in Bicep, or remove dedup claim from README | `infra/main.bicep:62-67`, `README.md:255-259` | 🔴 Consistency |

### 🟠 High — Address before production-ready

| # | Action | File(s) | Priority |
|---|--------|---------|----------|
| H-1 | Add DB-level defaults for `Events.Id` (`newid()`) and `Events.CreatedAt` (`getutcdate()`) in EF Core migration | `src/api/EventHub.Api/Data/Migrations/` | 🟠 High |
| H-2 | Wire Application Insights instrumentation key/connection string into App Service and Function App settings in Bicep | `infra/main.bicep:38-47`, `infra/main.bicep:103-123` | 🟠 High |
| H-3 | Fix `app.spec.ts` — replace broken scaffold assertion with real AppComponent rendering test | `src/web/EventHub.Web/src/app/app.spec.ts` | 🟠 High |
| H-4 | Remove Angular scaffold placeholder content from `app.html` | `src/web/EventHub.Web/src/app/app.html` | 🟠 High |

### 🟡 Medium — Polish

| # | Action | File(s) | Priority |
|---|--------|---------|----------|
| M-1 | Return `Accepted(response)` instead of `AcceptedAtAction(..., null, response)` | `src/api/EventHub.Api/Controllers/EventsController.cs:32` | 🟡 Medium |
| M-2 | Fix README Service Bus local emulation guidance (Azurite covers Blob/Queue/Table — not Service Bus) | `README.md:48` | 🟡 Medium |
| M-3 | Document or implement managed identity for SQL auth in deployed environment; do not rely on password-based SQL auth in production Bicep | `infra/main.bicep:31-47`, `infra/main.bicep:95-123` | 🟡 Medium |

---

## Process Agreements (How We Work Differently)

1. **AC-as-checklist rule**: Before marking any story `done`, developer walks through every acceptance criterion line by line and verifies it explicitly — not from memory, not by feel.
2. **Local-run gate**: No story is `done` if the relevant component doesn't start and respond locally without errors.
3. **Security review at story level**: Any story touching infrastructure, credentials, or configuration gets a focused security check before `done`.

---

## Critical Readiness Assessment

| Dimension | Status | Required Action |
|-----------|--------|----------------|
| Local dev environment | ❌ Broken | Fix C-1, C-2 |
| API correctness | ⚠️ Gap | Fix C-4 |
| Infrastructure security | ❌ Gap | Fix C-3 |
| Infrastructure consistency | ⚠️ Gap | Fix C-5, H-2 |
| Test suite | ✅ Good | H-3 for Angular spec |
| Feature completeness | ✅ Done | — |
| Deployment readiness | ❌ Not ready | All C-items |

**Overall status:** Feature-complete. Not shippable until C-1 through C-5 are resolved.

---

## Next Steps

1. **Execute critical fixes** (C-1 through C-5) — these block any handoff or deployment
2. **Execute high-priority fixes** (H-1 through H-4) — needed for production-quality bar
3. **End-to-end smoke test** after local env is restored:
   - `POST /api/events` → 202 Accepted
   - Verify message on Service Bus queue
   - Verify Azure Function processes message → DB record created
   - `GET /api/events` → event appears in list
   - Form create → list refreshes
4. **Growth Phase decision**: SignalR live updates, CI/CD pipeline, App Insights dashboards — tracked in backlog, not yet planned

---

## Key Takeaways

1. **Feature delivery was complete** — 15/15 stories, clean architecture, all PRD success criteria met.
2. **Definition of Done needs enforcement** — HIGH severity AC violations slipped through because ACs weren't used as a per-story verification checklist.
3. **Local dev is broken** — developer experience is only as good as the setup instructions actually working. Must fix before any handoff.
4. **IaC security gap** — hardcoded credentials in a project demonstrating cloud-native architecture is a real issue, not cosmetic.
5. **Tests are a genuine strength** — five backend test concern areas, covering API, Function, middleware, validation, and DB config. Above average for this scope.

---

*Retrospective facilitated by Bob (Scrum Master) · EventHub · 2026-03-02*
