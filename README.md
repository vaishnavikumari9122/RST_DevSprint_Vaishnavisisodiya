# ExamSphere

Online examination and browser activity review platform built for the RST DevSprint .NET competition.

ExamSphere helps institutions schedule assigned exams, save student answers, automatically evaluate submissions and let examiners review exam results and browser activity signals.

## Stack

- ASP.NET Core 8 Web API, C#, EF Core 8
- PostgreSQL 16
- React, Vite, TypeScript, Tailwind CSS
- JWT authentication, Swagger, Postman

## Features

- Identity password hashing, JWT login, Administrator/Examiner/Student roles
- Subject and four-option MCQ bank, with answer keys kept on the API
- Scheduled and assigned exams, server UTC availability checks
- Student attempts, saved answers, refresh restore, browser review signals
- Deadline background worker, MCQ evaluation, result publication
- Database-backed activity counts per student/exam/attempt, plus explainable 0–100 review risk scores
- Filterable activity timeline, role-scoped SignalR live monitoring and reconnect-aware presence
- PostgreSQL-backed activity, risk, exam-completion and pass/fail charts

## Database

EF Core migrations build the schema. For local development the API connects over the PostgreSQL Unix socket using `EXAMSPHERE_DB`. Set the value through the shell environment. Never commit real passwords or signing keys.

The schema and foreign-key relationships are shown in [docs/ER-DIAGRAM.md](docs/ER-DIAGRAM.md). Safe backend and frontend configuration templates are [backend/.env.example](backend/.env.example) and [docs/frontend-env-example.env](docs/frontend-env-example.env). Copy values into your local environment and replace placeholder secrets; keep real `.env` files untracked.

## Development demo accounts

Development seed only. Login password for all accounts is `ExamSphere123!`.

- Administrator: `admin@examsphere.local`
- Examiner: `examiner@examsphere.local`
- Student: `student@examsphere.local`

Change or remove these accounts before any real deployment.

## Setup and run

See [docs/HOW-TO-RUN.md](docs/HOW-TO-RUN.md), [docs/API-DOCUMENTATION.md](docs/API-DOCUMENTATION.md), and [docs/LEARNING-NOTES.md](docs/LEARNING-NOTES.md).

Requirements: .NET 8 SDK, PostgreSQL 16, and Node.js/npm for React tooling. Start the backend in one terminal with `cd backend && dotnet run --urls http://localhost:5080`. Start the frontend in another with `cd frontend && npm install && npm run dev`. The API applies EF Core migrations at startup in this development setup.

## API

Swagger UI is available at `http://localhost:5080/swagger`. Endpoint details, roles, and request examples are in [docs/API-DOCUMENTATION.md](docs/API-DOCUMENTATION.md). The ordered [Postman collection](postman/ExamSphere.postman_collection.json) contains 44 success and rejection scenarios for authentication, role authorization, user and subject management, MCQs, scheduling, attempts, results, activity, and dashboards. Run the collection from the first request; it uses the local development seed accounts and creates test records.

Quick login example (replace the demo password outside a local demonstration):

```http
POST http://localhost:5080/api/auth/login
Content-Type: application/json

{"email":"student@examsphere.local","password":"ExamSphere123!"}
```

The response contains a JWT token and the user's role. Send it on protected calls as `Authorization: Bearer <token>`. For example, `POST /api/exams/{id}/start` returns safe question options, saved answers and a server UTC deadline; `POST /api/attempts/{id}/submit` returns only `{ "submitted": true, "status": "Submitted", "submittedUtc": "..." }`. The full request and response examples, role matrix and error codes are in the API documentation.

The React SignalR client uses `@microsoft/signalr` 8.x; the ASP.NET Core 8 server provides the hub runtime.

## Screenshots

| Administrator dashboard | Examiner exam workflow | Student live attempt |
|---|---|---|
| ![Administrator dashboard](docs/screenshots/dashboard-admin.png) | ![Examiner exam workflow](docs/screenshots/examiner-exams.png) | ![Student live attempt](docs/screenshots/student-attempt.png) |

The examiner monitoring view groups persisted browser events by student, examination and attempt: ![Examiner activity counts](docs/screenshots/examiner-activity-counts.png)

The activity page also shows the transparent risk breakdown and filtered event timeline: ![Risk review and activity timeline](docs/screenshots/examiner-monitoring-risk-timeline.png)

Risk review, live connection state, answer progress and database-backed analytics: ![Examiner live monitoring](docs/screenshots/examiner-live-monitoring.png) ![Examiner analytics](docs/screenshots/examiner-analytics.png)

## Future improvements

Add pagination, audit history retention, and production deployment secret management.

## Competition compliance

Browser events are best-effort review signals. They do not prove misconduct. Exam windows and attempt deadlines are validated on the API using UTC.
