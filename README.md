# ExamSphere

Online examination and browser activity review platform built for the RST DevSprint .NET competition.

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
- Database-backed dashboard counts and activity review

## Database

EF Core migrations build the schema. For local development the API connects over the PostgreSQL Unix socket using `EXAMSPHERE_DB`. Set the value through the shell environment. Never commit real passwords or signing keys.

## Development demo accounts

Development seed only. Login password for all accounts is `ExamSphere123!`.

- Administrator: `admin@examsphere.local`
- Examiner: `examiner@examsphere.local`
- Student: `student@examsphere.local`

Change or remove these accounts before any real deployment.

## Run

See [docs/HOW-TO-RUN.md](docs/HOW-TO-RUN.md), [docs/API-DOCUMENTATION.md](docs/API-DOCUMENTATION.md), and [docs/LEARNING-NOTES.md](docs/LEARNING-NOTES.md).

Start the frontend with `cd frontend && npm install && npm run dev`. The backend is C# ASP.NET Core and runs with `cd backend && dotnet run --urls http://localhost:5080`.

## Screenshots

| Administrator dashboard | Examiner exam workflow | Student live attempt |
|---|---|---|
| ![Administrator dashboard](docs/screenshots/dashboard-admin.png) | ![Examiner exam workflow](docs/screenshots/examiner-exams.png) | ![Student live attempt](docs/screenshots/student-attempt.png) |

## Future improvements

Add pagination, audit history retention, and production deployment secret management.

## Competition compliance

Browser events are best-effort review signals. They do not prove misconduct. Exam windows and attempt deadlines are validated on the API using UTC.
