# Postman API Testing Guide — FeedBackApp

## Setup

1. Run the application: `dotnet run`
2. Open Swagger at `https://localhost:<port>/swagger` to verify the API is running
3. Import endpoints into Postman or use Swagger directly

**Base URL:** `https://localhost:<port>`

---

## Role-Based Access Control (RBAC)

The application has **3 roles**: `Admin`, `Creator`, and `Respondent`. Below is a complete table showing which roles can access which API endpoints:

| # | Method | Endpoint | Admin | Creator | Respondent | Anonymous |
|---|---|---|:---:|:---:|:---:|:---:|
| 1 | POST | `/api/auth/register` | ✅ | ✅ | ✅ | ✅ |
| 2 | POST | `/api/auth/login` | ✅ | ✅ | ✅ | ✅ |
| 3 | POST | `/api/survey` | ✅ | ✅ | ❌ | ❌ |
| 4 | GET | `/api/survey` | ✅ | ✅ | ❌ | ❌ |
| 5 | GET | `/api/survey/{id}` | ✅ | ✅ (own only) | ❌ | ❌ |
| 6 | PUT | `/api/survey/{id}` | ✅ | ✅ (own only) | ❌ | ❌ |
| 7 | PATCH | `/api/survey/{id}/publish` | ✅ | ✅ (own only) | ❌ | ❌ |
| 8 | PATCH | `/api/survey/{id}/unpublish` | ✅ | ✅ (own only) | ❌ | ❌ |
| 9 | PATCH | `/api/survey/{id}/close` | ✅ | ✅ (own only) | ❌ | ❌ |
| 10 | DELETE | `/api/survey/{id}` | ✅ | ✅ (own only) | ❌ | ❌ |
| 11 | POST | `/api/survey/{id}/clone-questions/{id}` | ✅ | ✅ (own only) | ❌ | ❌ |
| 12 | POST | `/api/surveys/{surveyId}/questions` | ✅ | ✅ (own only) | ❌ | ❌ |
| 13 | GET | `/api/surveys/{surveyId}/questions` | ✅ | ✅ (own only) | ❌ | ❌ |
| 14 | PUT | `/api/surveys/{surveyId}/questions/{qId}` | ✅ | ✅ (own only) | ❌ | ❌ |
| 15 | DELETE | `/api/surveys/{surveyId}/questions/{qId}` | ✅ | ✅ (own only) | ❌ | ❌ |
| 16 | POST | `/api/surveys/{publicToken}/responses` | ✅ | ✅ | ✅ | ✅* |
| 17 | GET | `/api/surveys/{surveyId}/responses` | ✅ | ✅ (own only) | ❌ | ❌ |
| 18 | GET | `/api/surveys/{surveyId}/analytics` | ✅ | ✅ (own only) | ❌ | ❌ |
| 19 | GET | `/api/surveys/{surveyId}/export/csv` | ✅ | ✅ (own only) | ❌ | ❌ |
| 20 | GET | `/survey/{publicToken}` | ✅ | ✅ | ✅ | ✅ |
| 21 | GET | `/api/user` | ✅ | ❌ | ❌ | ❌ |
| 22 | GET | `/api/user/{id}` | ✅ | ❌ | ❌ | ❌ |
| 23 | PATCH | `/api/user/{id}/role` | ✅ | ❌ | ❌ | ❌ |
| 24 | DELETE | `/api/user/{id}` | ✅ | ❌ | ❌ | ❌ |

> **✅*** = Anonymous submission is only allowed if the survey has `AllowAnonymous = true`. Otherwise, authentication is required.

### Role Summary

| Role | What They Can Do |
|---|---|
| **Admin** | Full access — can manage, view, and export ALL surveys regardless of ownership |
| **Creator** | Can create surveys, manage questions, view responses, and export — but **only for their own surveys** |
| **Respondent** | Can only register, login, submit responses to active surveys, and view public surveys |
| **Anonymous** | Can view public surveys and submit responses (only if `AllowAnonymous = true`) |

### Access Control Logic

- **Controller-Level Auth**: `[Authorize(Roles = "Admin,Creator")]` on Survey, Question, Analytics, Export, and Response (GET) controllers
- **Service-Level Ownership**: Each service checks `if (role != "Admin" && survey.CreatedBy != userId)` → throws `ForbiddenException`
- **Admin Override**: Admin role bypasses all ownership checks — can access any survey's data
- **Creator Restriction**: Creators can only access surveys they created (`CreatedBy == userId`)
- **Respondent Blocked**: Respondent role is NOT in the `Authorize(Roles)` list, so they get `403 Forbidden` at the controller level

---

## 1. Authentication — 🔓 Open to Everyone

### Register a User
```
POST /api/auth/register
Content-Type: application/json

{
  "username": "creator1",
  "email": "creator1@test.com",
  "password": "password123",
  "role": "Creator"
}
```
**Valid roles:** `Admin`, `Creator`, `Respondent`

**Response (200):**
```json
{
  "userId": 1,
  "username": "creator1",
  "email": "creator1@test.com",
  "role": "Creator",
  "token": "eyJhbGci..."
}
```

### Login
```
POST /api/auth/login
Content-Type: application/json

{
  "username": "creator1",
  "password": "password123"
}
```

> **Important:** Copy the `token` from the response. Use it in the `Authorization` header for all protected endpoints:
> ```
> Authorization: Bearer <your-token>
> ```

---

## 2. Survey Management — 🔒 Admin & Creator Only

> **Admin** can manage any survey. **Creator** can only manage surveys they created.

### Create Survey
```
POST /api/survey
Authorization: Bearer <token>
Content-Type: application/json

{
  "title": "Customer Satisfaction Survey",
  "description": "Help us improve our services",
  "startDate": "2026-03-01T00:00:00",
  "endDate": "2026-12-31T23:59:59",
  "allowAnonymous": true
}
```

### Get All Surveys (Paginated)
```
GET /api/survey?PageNumber=1&PageSize=10
Authorization: Bearer <token>
```

### Get Survey by ID
```
GET /api/survey/1
Authorization: Bearer <token>
```

### Update Survey (Draft Only)
```
PUT /api/survey/1
Authorization: Bearer <token>
Content-Type: application/json

{
  "title": "Updated Survey Title",
  "description": "Updated description",
  "startDate": "2026-03-01T00:00:00",
  "endDate": "2026-12-31T23:59:59",
  "allowAnonymous": false
}
```

### Publish Survey
```
PATCH /api/survey/1/publish
Authorization: Bearer <token>
```

### Unpublish Survey
```
PATCH /api/survey/1/unpublish
Authorization: Bearer <token>
```

### Close Survey
```
PATCH /api/survey/1/close
Authorization: Bearer <token>
```

### Delete Survey (Soft Delete)
```
DELETE /api/survey/1
Authorization: Bearer <token>
```

### Clone Questions Between Surveys
```
POST /api/survey/1/clone-questions/2
Authorization: Bearer <token>
```

---

## 3. Questions — 🔒 Admin & Creator Only (Own Survey)

> Questions can only be added/updated/deleted on **Draft** surveys. **Admin** can access any survey's questions. **Creator** can only access their own.

### Add Question
```
POST /api/surveys/1/questions
Authorization: Bearer <token>
Content-Type: application/json

{
  "text": "How satisfied are you with our service?",
  "type": "SingleChoice",
  "isRequired": true,
  "order": 1,
  "options": [
    { "text": "Very Satisfied", "order": 1 },
    { "text": "Satisfied", "order": 2 },
    { "text": "Neutral", "order": 3 },
    { "text": "Dissatisfied", "order": 4 }
  ]
}
```

**Valid question types:** `SingleChoice`, `MultipleChoice`, `RatingScale`, `ShortText`, `LongText`

### Get All Questions
```
GET /api/surveys/1/questions
Authorization: Bearer <token>
```

### Filter by Type
```
GET /api/surveys/1/questions?type=SingleChoice
Authorization: Bearer <token>
```

### Update Question (Draft Only)
```
PUT /api/surveys/1/questions/1
Authorization: Bearer <token>
Content-Type: application/json

{
  "text": "Updated question text",
  "type": "RatingScale",
  "isRequired": true,
  "order": 1,
  "options": []
}
```

### Delete Question (Draft Only)
```
DELETE /api/surveys/1/questions/1
Authorization: Bearer <token>
```

---

## 4. Responses — 🔓 Submit: All Roles | 🔒 View: Admin & Creator Only

> **Submit**: Any authenticated user can submit. Anonymous allowed if `AllowAnonymous = true`.
> **View**: Only Admin (any survey) or Creator (own survey) can view responses.

### Submit Response (Public — token from survey's publicToken)
```
POST /api/surveys/{publicToken}/responses
Content-Type: application/json
Authorization: Bearer <token>  (optional — required if AllowAnonymous is false)

{
  "surveyVersionId": 1,
  "answers": [
    {
      "questionId": 1,
      "selectedOptionId": 2
    },
    {
      "questionId": 2,
      "textValue": "Great service!"
    },
    {
      "questionId": 3,
      "ratingValue": 4
    },
    {
      "questionId": 4,
      "selectedOptionIds": [1, 3]
    }
  ]
}
```

### Get Survey Responses (Paginated) — 🔒 Admin & Creator (own) Only
```
GET /api/surveys/1/responses?PageNumber=1&PageSize=10
Authorization: Bearer <token>
```

---

## 5. Analytics — 🔒 Admin & Creator Only (Own Survey)

> **Admin** can view analytics for any survey. **Creator** can only view analytics for their own surveys.

### Get Survey Analytics
```
GET /api/surveys/1/analytics
Authorization: Bearer <token>
```

---

## 6. Export — 🔒 Admin & Creator Only (Own Survey)

> **Admin** can export any survey. **Creator** can only export their own surveys.

### Export Responses as CSV
```
GET /api/surveys/1/export/csv
Authorization: Bearer <token>
```
**Response:** CSV file download

---

## 7. Public Survey — 🔓 Open to Everyone

> No authentication required. Anyone with the public token can view the survey.

### Get Survey by Public Token (No Auth Required)
```
GET /survey/{publicToken}
```

---

## 8. Users — 🔒 Admin Only

> Only **Admin** can access user management endpoints. Creators and Respondents get `403 Forbidden`.

### Get All Users
```
GET /api/user
Authorization: Bearer <admin-token>
```

**Response (200):**
```json
[
  {
    "id": 1,
    "username": "admin1",
    "email": "admin@test.com",
    "role": "Admin",
    "createdAt": "2026-03-01T00:00:00Z",
    "surveyCount": 0,
    "responseCount": 0
  }
]
```

### Get User by ID
```
GET /api/user/1
Authorization: Bearer <admin-token>
```

### Update User Role
```
PATCH /api/user/2/role
Authorization: Bearer <admin-token>
Content-Type: application/json

{
  "role": "Creator"
}
```
**Valid roles:** `Admin`, `Creator`, `Respondent`

### Delete User
```
DELETE /api/user/3
Authorization: Bearer <admin-token>
```

---

## Testing Workflow

1. **Register** an Admin and a Creator user
2. **Login** as Creator → get token
3. **Create** a survey
4. **Add** questions to the survey
5. **Publish** the survey → note the `publicToken`
6. **Register** as Respondent → try accessing survey management APIs (should get `403`)
7. **Submit** a response using the public token
8. **Login** as Creator → **View** responses
9. **Login** as Admin → Verify you can access the Creator's survey data
10. **Get** analytics
11. **Export** CSV

---

## Error Responses

All errors follow this format:
```json
{
  "statusCode": 404,
  "message": "Survey with ID 999 not found.",
  "details": null,
  "timestamp": "2026-03-03T18:30:00Z"
}
```

| Status | Custom Exception | When |
|---|---|---|
| 400 | BadRequestException | Invalid input, business rule violation |
| 401 | (JWT) | Missing or expired token on protected endpoint |
| 403 | ForbiddenException | Role not allowed OR not the owner of the survey |
| 404 | NotFoundException | Resource not found |
| 409 | ConflictException | Duplicate submission, already exists |
| 500 | (General) | Unhandled server error |
