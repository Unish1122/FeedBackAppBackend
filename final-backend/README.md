# FeedBackApp — Survey & Feedback Management API

A complete **.NET 8 Web API** for creating, managing, and analyzing surveys with real-time feedback collection.

## Tech Stack

| Layer | Technology |
|---|---|
| Framework | .NET 8 Web API |
| Database | Microsoft SQL Server + EF Core 8 |
| Auth | JWT (HMACSHA512) |
| CSV Export | CsvHelper |
| API Docs | Swagger / Swashbuckle |
| Testing | NUnit + Moq + MockQueryable |

## Features

- **JWT Authentication** — Register/Login with role-based access (Admin, Creator, Respondent)
- **Survey Lifecycle** — Draft → Active → Closed with versioning
- **Question Builder** — 5 question types (SingleChoice, MultipleChoice, RatingScale, ShortText, LongText)
- **Response Collection** — Public link sharing, anonymous submissions, duplicate prevention
- **Analytics** — Response counts, option distributions, date-wise trends, average ratings
- **CSV Export** — Download survey responses as CSV
- **Global Exception Handling** — Custom exceptions with consistent error responses
- **Pagination** — Paginated results for surveys and responses

## Project Structure

```
FeedBackApp/
├── Context/              # EF Core DbContext
├── Controllers/          # API Controllers (7)
├── DTOs/                 # Data Transfer Objects (6 files)
├── Exceptions/           # Custom Exceptions (4)
├── Interfaces/           # Service & Repository Interfaces
├── Middleware/            # Global Exception Middleware
├── Models/               # Entity Models + Enums
├── Repository/           # Generic Repository
├── Services/             # Business Logic (6 services)
├── FeedBackApp.Tests/    # NUnit Test Project (36 tests)
├── Program.cs            # App Entry Point & DI Configuration
└── appsettings.json      # Configuration
```

## Getting Started

### Prerequisites
- .NET 8 SDK
- SQL Server (local or remote)

### Setup

1. **Clone the repository**
   ```bash
   git clone <repo-url>
   cd FeedBackApp
   ```

2. **Update connection string** in `appsettings.json`:
   ```json
   "ConnectionStrings": {
     "DefaultConnection": "Server=localhost;Database=FeedBackAppDb;Trusted_Connection=true;TrustServerCertificate=true;"
   }
   ```

3. **Apply migrations & run**
   ```bash
   dotnet ef database update
   dotnet run
   ```

4. **Open Swagger** → `https://localhost:<port>/swagger`

### Running Tests
```bash
dotnet test FeedBackApp.Tests/FeedBackApp.Tests.csproj
```

## API Endpoints Overview

| Method | Endpoint | Auth | Description |
|---|---|---|---|
| POST | `/api/auth/register` | ❌ | Register a new user |
| POST | `/api/auth/login` | ❌ | Login and get JWT token |
| POST | `/api/survey` | ✅ Admin/Creator | Create a new survey |
| GET | `/api/survey` | ✅ Admin/Creator | Get all surveys (paginated) |
| GET | `/api/survey/{id}` | ✅ Admin/Creator | Get survey by ID |
| PUT | `/api/survey/{id}` | ✅ Admin/Creator | Update a survey (Draft only) |
| PATCH | `/api/survey/{id}/publish` | ✅ Admin/Creator | Publish a survey |
| PATCH | `/api/survey/{id}/unpublish` | ✅ Admin/Creator | Unpublish a survey |
| PATCH | `/api/survey/{id}/close` | ✅ Admin/Creator | Close a survey |
| DELETE | `/api/survey/{id}` | ✅ Admin/Creator | Soft delete a survey |
| POST | `/api/surveys/{surveyId}/questions` | ✅ Admin/Creator | Add question |
| GET | `/api/surveys/{surveyId}/questions` | ✅ Admin/Creator | Get questions |
| PUT | `/api/surveys/{surveyId}/questions/{questionId}` | ✅ Admin/Creator | Update question |
| DELETE | `/api/surveys/{surveyId}/questions/{questionId}` | ✅ Admin/Creator | Delete question |
| POST | `/api/surveys/{publicToken}/responses` | Optional | Submit response |
| GET | `/api/surveys/{surveyId}/responses` | ✅ Admin/Creator | Get responses |
| GET | `/api/surveys/{surveyId}/analytics` | ✅ Admin/Creator | Get analytics |
| GET | `/api/surveys/{surveyId}/export/csv` | ✅ Admin/Creator | Export CSV |
| GET | `/survey/{publicToken}` | ❌ | Get public survey |

## Roles

| Role | Permissions |
|---|---|
| **Admin** | Full access to all surveys |
| **Creator** | Manage own surveys, questions, responses |
| **Respondent** | Submit responses to active surveys |

## License

This project is for educational purposes.
