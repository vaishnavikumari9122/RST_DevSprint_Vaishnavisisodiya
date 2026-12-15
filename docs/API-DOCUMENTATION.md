# API documentation

Swagger is available at `/swagger`. Except for login, endpoints require `Authorization: Bearer <JWT>`.

| Method | Route | Access | Purpose |
|---|---|---|---|
| POST | `/api/auth/login` | Public | Login and issue JWT |
| GET | `/api/users` | Administrator or Examiner (examiner sees student accounts) | List users |
| POST | `/api/users` | Administrator | Create a user |
| PUT | `/api/users/{id}` | Administrator | Update email, role, active status |
| PUT | `/api/users/{id}/deactivate` | Administrator | Deactivate account |
| GET | `/api/subjects` | Signed in | List subjects |
| POST | `/api/subjects` | Administrator or Examiner | Create subject |
| PUT | `/api/subjects/{id}` | Administrator or Examiner | Update subject |
| DELETE | `/api/subjects/{id}` | Administrator | Delete subject |
| GET, POST, PUT, DELETE | `/api/questions` | Administrator or Examiner | Manage four-option MCQs; answer key is manager-only |
| POST, GET | `/api/exams` | Administrator or Examiner (examiner sees own exams) | Create and list exams |
| PUT | `/api/exams/{id}/publish` | Exam owner or Administrator | Publish exam |
| PUT | `/api/exams/{id}/results/publish` | Exam owner or Administrator | Publish results to students |
| GET | `/api/student/exams` | Student | Assigned exams and attempts |
| POST | `/api/exams/{id}/start` | Assigned Student | Start/restore within schedule; returns persisted `deadlineUtc` and authoritative `serverUtc` |
| GET | `/api/attempts/{id}` | Attempt owner | Restore saved answers, safe question data and a fresh `serverUtc` clock anchor |
| PUT | `/api/attempts/{id}/answers/{questionId}` | Attempt owner | Save one MCQ choice |
| POST | `/api/attempts/{id}/submit` | Student who owns attempt | Finalize internally; returns only confirmation, status and submission timestamp |
| GET | `/api/results` | Signed in | Published results for the student; owned results for Examiner; all results for Administrator |

Student submission responses intentionally omit marks, percentage, pass/fail status and answer keys. Exam evaluation is stored server-side. Student score details are returned by `/api/results` only when the exam's `ResultsPublished` flag is true.
| POST | `/api/attempts/{id}/activity` | Active attempt owner | Record browser event |
| GET | `/api/activity` | Administrator or Examiner | Review logs |
| GET | `/api/activity/summary` | Administrator or Examiner | Count recorded events by student, exam and attempt; examiner scope is limited to owned exams |
| GET | `/api/dashboard` | Administrator or Examiner | Database-backed counts |
| GET | `/api/monitoring/exams` | Administrator or Examiner | List exams available for live monitoring |
| GET | `/api/monitoring/exams/{examId}` | Administrator or owning Examiner | Assignment, active/submitted state, connection status, answer progress and server deadline |
| GET | `/api/analytics` | Administrator or Examiner | Role-scoped PostgreSQL activity, risk, completion and result aggregates |
| SignalR | `/hubs/monitoring` | Authenticated; hub methods enforce role and ownership | Live activity, progress, presence and finalization events |

The SignalR hub accepts a JWT in the `access_token` query parameter only on `/hubs/monitoring` for WebSocket authentication. Examiners/admins call `JoinExam`; students call `JoinAttempt` and `Heartbeat` for their own active attempt. Live messages include `ActivityRecorded`, `ProgressChanged`, `PresenceChanged` and `AttemptFinalized`. Browser clients reconnect automatically and rejoin only after the hub revalidates authorization.

Example login request:

```json
{"email":"student@examsphere.local","password":"ExamSphere123!"}
```

Error responses use standard HTTP status codes. Invalid credentials return 401, role violations return 403, malformed/invalid input returns 400, missing resources return 404, and late/finalized answer updates return 409.

JWTs expire after eight hours. Each authenticated API request also checks that the account remains active and that its current database roles match the roles in the token. Deactivation or a role change therefore takes effect for the user's next request.
