# Project Explanation — FeedBackApp

## Overview

FeedBackApp is a **Survey & Feedback Management System** built with .NET 8 Web API. It enables users to create surveys, collect responses through shareable links, and analyze the data — all secured with JWT-based role-based access control.

---

## Architecture

The project follows a **Layered Architecture** pattern:

```
┌─────────────────────────────────────┐
│          Controllers                │  ← HTTP request handling
├─────────────────────────────────────┤
│          Interfaces                 │  ← Abstraction contracts
├─────────────────────────────────────┤
│          Services                   │  ← Business logic
├─────────────────────────────────────┤
│          Repository                 │  ← Data access (Generic)
├─────────────────────────────────────┤
│          EF Core (DbContext)        │  ← ORM / SQL Server
└─────────────────────────────────────┘
```

### Key Design Decisions

1. **Generic Repository Pattern** — `Repository<T>` provides CRUD operations for all entities, reducing data access boilerplate.
2. **Dependency Injection** — All services and repositories are registered as scoped services in `Program.cs`.
3. **Interface Segregation** — Each service has its own interface (`IAuthService`, `ISurveyService`, etc.) for testability.
4. **Global Exception Handling** — `GlobalExceptionMiddleware` catches all exceptions and returns consistent `ApiErrorResponse` JSON.

---

## Folder Structure

| Folder | Purpose |
|---|---|
| `Context/` | `FeedBackDbContext` — EF Core DbContext with entity configurations, relationships, query filters |
| `Controllers/` | 7 API controllers handling HTTP requests. No try-catch — exceptions propagate to middleware |
| `DTOs/` | 6 files containing all Data Transfer Objects for API input/output |
| `Exceptions/` | 4 custom exceptions: `NotFoundException`, `BadRequestException`, `ForbiddenException`, `ConflictException` |
| `Interfaces/` | Service interfaces + `IRepository<T>` generic repository interface |
| `Middleware/` | `GlobalExceptionMiddleware` — maps exceptions to HTTP status codes |
| `Models/` | 7 entity models + 3 enums (UserRole, SurveyStatus, QuestionType) |
| `Repository/` | `Repository<T>` — generic data access with EF Core |
| `Services/` | 6 services containing all business logic |

---

## Entity Relationships

```
User (1) ──────── (N) Survey
                       │
                       ├── (N) SurveyVersion
                       │          │
                       │          ├── (N) Question
                       │          │         │
                       │          │         └── (N) QuestionOption
                       │          │         └── (N) Answer
                       │          │
                       │          └── (N) SurveyResponse
                       │                     │
                       │                     └── (N) Answer
```

---

## Survey Lifecycle

```
Draft ──► Active ──► Closed
  ▲          │
  └──────────┘
    (Unpublish)
```

- **Draft** — Survey can be edited, questions added/updated/deleted
- **Active** — Survey is live, accepting responses via public token
- **Closed** — No new responses, data available for analytics/export

---

## Authentication & Authorization

| Component | Detail |
|---|---|
| **Algorithm** | HMACSHA512 for password hashing |
| **Token** | JWT with configurable issuer, audience, expiry |
| **Roles** | Admin (full access), Creator (own surveys), Respondent (submit responses) |
| **Middleware** | `[Authorize(Roles = "Admin,Creator")]` on protected endpoints |

---

## Data Flow Example (Submit Response)

1. User opens public survey link → `GET /survey/{publicToken}`
2. User submits answers → `POST /api/surveys/{publicToken}/responses`
3. Service validates: survey active? dates valid? anonymous allowed? duplicate check?
4. If valid → creates `SurveyResponse` + `Answer` records
5. If error → custom exception thrown → middleware returns appropriate HTTP error

---

## Key Technical Features

- **Soft Delete** — Surveys use `IsDeleted` flag with EF Core query filter
- **Versioning** — Each publish creates a new `SurveyVersion`, preserving question history
- **Pagination** — `PaginatedResult<T>` with page info (total count, has next/previous)
- **Duplicate Prevention** — Unique constraint on `(SurveyVersionId, UserId)` for responses
- **Question Cloning** — Clone questions between surveys via `POST /api/survey/{sourceId}/clone-questions/{targetId}`
