# ExamSphere

Online examination and browser activity review platform built for the RST DevSprint .NET competition.

## Stack

- ASP.NET Core 8 Web API, C#, EF Core 8
- PostgreSQL 16
- React, Vite, TypeScript, Tailwind CSS
- JWT authentication, Swagger, Postman

## Development demo accounts

Development seed only. Login password for all accounts is `ExamSphere123!`.

- Administrator: `admin@examsphere.local`
- Examiner: `examiner@examsphere.local`
- Student: `student@examsphere.local`

Change or remove these accounts before any real deployment.

## Run

See [docs/HOW-TO-RUN.md](docs/HOW-TO-RUN.md) and [docs/LEARNING-NOTES.md](docs/LEARNING-NOTES.md).

## Competition compliance

Browser events are best-effort review signals. They do not prove misconduct. Exam windows and attempt deadlines are validated on the API using UTC.
