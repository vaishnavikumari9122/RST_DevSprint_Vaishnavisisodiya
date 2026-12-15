# API documentation

Swagger is available at `/swagger`. Except for login, endpoints require `Authorization: Bearer <JWT>`.

| Method | Route | Access | Purpose |
|---|---|---|---|
| POST | `/api/auth/login` | Public | Login and issue JWT |
| GET, POST | `/api/users` | Administrator | List/create users |
| PUT | `/api/users/{id}` | Administrator | Update email, role, active status |
| PUT | `/api/users/{id}/deactivate` | Administrator | Deactivate account |
| GET | `/api/subjects` | Signed in | List subjects |
| POST | `/api/subjects` | Administrator or Examiner | Create subject |
| PUT | `/api/subjects/{id}` | Administrator or Examiner | Update subject |
| DELETE | `/api/subjects/{id}` | Administrator | Delete subject |
| GET, POST, PUT, DELETE | `/api/questions` | Administrator or Examiner | Manage four-option MCQs |
| POST, GET | `/api/exams` | Administrator or Examiner | Create and list exams |
| PUT | `/api/exams/{id}/publish` | Exam owner or Administrator | Publish exam |
| PUT | `/api/exams/{id}/results/publish` | Exam owner or Administrator | Publish results to students |
| GET | `/api/student/exams` | Student | Assigned exams and attempts |
| POST | `/api/exams/{id}/start` | Assigned Student | Start/restore within schedule |
| GET | `/api/attempts/{id}` | Attempt owner | Restore saved answers and safe question data |
| PUT | `/api/attempts/{id}/answers/{questionId}` | Attempt owner | Save one MCQ choice |
| POST | `/api/attempts/{id}/submit` | Attempt owner | Finalize and evaluate |
| GET | `/api/results` | Signed in | Own, managed, or all results by role |
| POST | `/api/attempts/{id}/activity` | Active attempt owner | Record browser event |
| GET | `/api/activity` | Administrator or Examiner | Review logs |
| GET | `/api/dashboard` | Administrator or Examiner | Database-backed counts |

Example login request:

```json
{"email":"student@examsphere.local","password":"ExamSphere123!"}
```

Error responses use standard HTTP status codes. Invalid credentials return 401, role violations return 403, malformed/invalid input returns 400, missing resources return 404, and late/finalized answer updates return 409.
