# Code Explanation — FeedBackApp

This document explains the key code files, their purpose, and how they work together.

---

## Entry Point — `Program.cs`

The application entry point configures:
1. **DbContext** — SQL Server connection via `FeedBackDbContext`
2. **DI Container** — Registers `Repository<T>`, all 6 services
3. **JWT Auth** — Configures HMACSHA256 token validation
4. **Swagger** — API docs with JWT Bearer support
5. **CORS** — Allows all origins (dev mode)
6. **Middleware** — `GlobalExceptionMiddleware` as first middleware

---

## Models (`Models/`)

### Entity Models

| Model | Properties | Purpose |
|---|---|---|
| `User` | Id, Username, Email, PasswordHash, PasswordSalt, Role | User account with hashed password |
| `Survey` | Id, Title, Description, PublicToken, Status, StartDate, EndDate, AllowAnonymous, CreatedBy, IsDeleted | Survey with lifecycle management |
| `SurveyVersion` | Id, SurveyId, VersionNumber | Version tracking for published surveys |
| `Question` | Id, SurveyVersionId, Text, Type, IsRequired, Order | Survey questions linked to versions |
| `QuestionOption` | Id, QuestionId, Text, Order | Options for choice-type questions |
| `SurveyResponse` | Id, SurveyVersionId, UserId, SubmittedAt | A user's submission record |
| `Answer` | Id, ResponseId, QuestionId, SelectedOptionId, TextValue, RatingValue, SelectedOptionIds | Individual answer data |

### Enums

| Enum | Values |
|---|---|
| `UserRole` | Admin (0), Creator (1), Respondent (2) |
| `SurveyStatus` | Draft (0), Active (1), Closed (2) |
| `QuestionType` | SingleChoice (0), MultipleChoice (1), RatingScale (2), ShortText (3), LongText (4) |

---

## Database Context — `FeedBackDbContext`

Located in `Context/FeedBackDbContext.cs`:
- Defines 7 `DbSet<>` entities
- Configures **unique indexes** on `User.Username`, `User.Email`, `Survey.PublicToken`
- Sets **enum-to-int conversions** for `UserRole`, `SurveyStatus`, `QuestionType`
- **Query filter** on `Survey`: `HasQueryFilter(s => !s.IsDeleted)` for soft delete
- **Cascade deletes** for versions, questions, options, responses
- **Duplicate prevention**: unique constraint on `(SurveyVersionId, UserId)` for responses

---

## Repository — `Repository<T>`

A **generic** data access layer implementing `IRepository<T>`:
- `GetByIdAsync(int id)` — Find by primary key
- `FindAsync(predicate)` — Filter with LINQ expression
- `FirstOrDefaultAsync(predicate)` — Get first match
- `AnyAsync(predicate)` — Check existence
- `Query()` — Returns `IQueryable<T>` for complex LINQ queries
- CRUD: `AddAsync`, `Update`, `Remove`, `SaveChangesAsync`

Services call `Query()` for complex queries with `.Include()`, `.Where()`, `.OrderBy()`, etc.

---

## Services (Business Logic)

### `AuthService`
- **Register** — Validates uniqueness, hashes password with HMACSHA512, creates user, generates JWT
- **Login** — Finds user, verifies password hash, returns JWT token
- JWT contains: `NameIdentifier` (userId), `Name` (username), `Role` (role)

### `SurveyService`
- **Create** — Creates survey + first version, returns DTO with creator info
- **Update** — Only Draft surveys can be edited
- **Publish** — Changes status to Active, creates new version
- **Unpublish** — Reverts Active → Draft
- **Close** — Changes to Closed status
- **Delete** — Soft delete (sets `IsDeleted = true`)
- **GetByPublicToken** — Public endpoint for respondents
- **CloneQuestions** — Copies questions + options between surveys

### `QuestionService`
- CRUD for questions — only on **Draft** surveys
- Validates question type against `QuestionType` enum
- Manages options (replaces all on update)
- Access control: owner or Admin only

### `ResponseService`
- **Submit** — Validates survey status, date range, anonymous rules, duplicate check, required questions
- **GetResponses** — Paginated list with answer details, access control

### `AnalyticsService`
- Aggregates: total responses, option distributions, average ratings, text responses, date-wise counts
- Works across all survey versions

### `ExportService`
- Generates CSV using **CsvHelper** library
- Headers: ResponseId, Respondent, SubmittedAt + one column per question
- Data: flattened answer values

---

## DTOs (`DTOs/`)

All DTOs share the namespace `FeedBackApp.DTOs`:

| File | DTOs |
|---|---|
| `AuthDtos.cs` | RegisterDto, LoginDto, AuthResponseDto |
| `SurveyDtos.cs` | CreateSurveyDto, UpdateSurveyDto, SurveyResponseDto, SurveyListDto, PublicSurveyDto, PublicQuestionDto, PublicOptionDto |
| `QuestionDtos.cs` | CreateQuestionDto, UpdateQuestionDto, CreateOptionDto, QuestionResponseDto, OptionResponseDto |
| `ResponseDtos.cs` | SubmitResponseDto, SubmitAnswerDto, ResponseListDto, AnswerDto |
| `AnalyticsDtos.cs` | SurveyAnalyticsDto, QuestionAnalyticsDto, OptionDistributionDto, DateWiseCountDto |
| `CommonDtos.cs` | PaginatedResult\<T\>, PaginationParams, ApiErrorResponse |

---

## Custom Exceptions (`Exceptions/`)

| Exception | HTTP Status | Use Case |
|---|---|---|
| `NotFoundException` | 404 | Survey/Question/Resource not found |
| `BadRequestException` | 400 | Invalid input, business rule violation |
| `ForbiddenException` | 403 | User cannot access this resource |
| `ConflictException` | 409 | Duplicate entry (username, email, response) |

All inherit from `Exception` and pass the message to `base(message)`.

---

## Middleware — `GlobalExceptionMiddleware`

Flow:
1. Wraps every request in try-catch
2. On exception → maps to HTTP status code using `switch` on exception type
3. Returns consistent `ApiErrorResponse` JSON with `statusCode`, `message`, `details`, `timestamp`
4. Unhandled exceptions → 500 Internal Server Error

---

## Controllers (`Controllers/`)

| Controller | Route | Auth | Endpoints |
|---|---|---|---|
| `AuthController` | `/api/auth` | ❌ | Register, Login |
| `SurveyController` | `/api/survey` | ✅ Admin,Creator | CRUD + lifecycle |
| `QuestionController` | `/api/surveys/{id}/questions` | ✅ Admin,Creator | CRUD |
| `ResponseController` | `/api/surveys/` | Mixed | Submit (public), Get (auth) |
| `AnalyticsController` | `/api/surveys/{id}/analytics` | ✅ Admin,Creator | Get analytics |
| `ExportController` | `/api/surveys/{id}/export` | ✅ Admin,Creator | CSV export |
| `PublicSurveyController` | `/survey` | ❌ | Get by public token |

Controllers have **no try-catch** — exceptions propagate to `GlobalExceptionMiddleware`.

---

## Tests (`FeedBackApp.Tests/`)

| Test Class | Tests | Covers |
|---|---|---|
| `AuthServiceTests` | 7 | Register/Login success & failure scenarios |
| `SurveyServiceTests` | 8 | CRUD, lifecycle, access control |
| `QuestionServiceTests` | 7 | Add/Update/Delete, draft-only, validation |
| `ResponseServiceTests` | 9 | Submit validation, duplicate prevention |
| `AnalyticsServiceTests` | 3 | Not-found, forbidden, admin bypass |
| `ExportServiceTests` | 3 | Not-found, forbidden, admin bypass |

**Total: 36 tests** using NUnit + Moq + MockQueryable.Moq for mocking `IRepository<T>`.
