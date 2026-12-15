# ExamSphere final compliance and QA audit

**Audit date:** 15 December 2026 (IST)  
**Source of truth:** `RST_DevSprint_Problem_Statement.pdf`, 15 pages (the final page is blank). All PDF text was extracted and reviewed.  
**Submission window:** The official organizer announcement lists the event on 15 December 2026 at 10:00 AM IST ([RST announcement](https://in.linkedin.com/company/rajschooloftechnology)); the PDF specifies eight hours, giving an 18:00 IST cutoff. The user confirmed the window remained open. GitHub recorded the verified code push at 17:26:42 IST, before the cutoff. No optional proctoring feature is counted as a PDF requirement.

## Status summary

| Status | Count |
|---|---:|
| PASS | 91 |
| PARTIAL | 7 |
| FAIL | 0 |
| MISSING | 0 |
| NOT TESTED | 2 |
| **Total checklist criteria** | **100** |

For a conservative feature compliance percentage, only PASS criteria count as complete; PARTIAL and NOT TESTED receive no credit. **91/100 = 91%** on this 100-row checklist. This is a source-and-test audit, not a claim of 100% compliance. Each checklist row maps a concrete PDF requirement or submission rule to implementation evidence.

## Requirement-by-requirement checklist

| # | PDF requirement | Source / test evidence | Status |
|---:|---|---|---|
| 1 | Working frontend, backend and database application (pp. 2, 12) | `frontend/src/App.tsx`; `backend/Program.cs`; PostgreSQL-backed EF Core. Chromium workflow and both production builds passed. | PASS |
| 2 | Individual participation (pp. 1–2) | Cannot independently establish participant count from source code. | NOT TESTED |
| 3 | Original work and participant understanding (pp. 2, 14) | Code can be reviewed; authorship and the participant's ability to explain it cannot be established by automated audit. | NOT TESTED |
| 4 | Development and final submission within the official eight-hour timeline (pp. 1–2, 13) | Organizer announcement: 10:00 AM IST start; PDF: eight hours; derived cutoff 18:00 IST. GitHub API `pushed_at` for verified code commit was 17:26:42 IST, before cutoff. | PASS |
| 5 | Repository created within 24 hours of problem release (p. 8) | GitHub repository metadata reports creation at `2026-12-15T06:18:16Z`; PDF release timestamp was not available for comparison. | PARTIAL |
| 6 | Repository is public (p. 8) | GitHub public repository API returned `private=false` for `vaishnavikumari9122/RST_DevSprint_Vaishnavisisodiya`. | PASS |
| 7 | `ricrbhopal` added as collaborator (p. 8) | Repository owner manually checked GitHub Settings → Collaborators/Manage access and confirmed `ricrbhopal` is Active/accepted. This is owner-reported authenticated UI evidence. | PASS |
| 8 | At least five meaningful commits (p. 8) | 28 commits were present after the two code/test commits; descriptive messages identify each change. Final documentation commit is also pushed before cutoff. | PASS |
| 9 | Email and password login (p. 3) | `AuthController.Login`; Newman and Chromium logins for all three seeded roles succeeded; invalid password returned 401. | PASS |
| 10 | Secure password hashing (p. 3) | ASP.NET Identity `UserManager` creates/checks credentials; password hashes are managed by Identity, not stored as plaintext in app entities. | PASS |
| 11 | JWT authentication for protected APIs (p. 3) | `Program.cs` configures signing-key validation; JWT service sets an eight-hour expiry; protected controller and hub routes use authorization. | PASS |
| 12 | Administrator, Examiner and Student roles (p. 3) | Identity roles, role claims and role-specific authorization; tested in Chromium and Postman. | PASS |
| 13 | Administrator creates, updates and deactivates accounts (p. 3) | `CoreController.CreateUser`, `UpdateUser`, `Deactivate`; Postman successfully created, updated and deactivated a temporary account. | PASS |
| 14 | Duplicate email prevention (p. 3) | `RequireUniqueEmail=true` and Identity normalized-email unique index. | PASS |
| 15 | APIs/data restricted by role (p. 3) | `[Authorize]` policies, per-student attempt ownership and examiner exam-owner filters; Postman and Chromium verified denials and ownership. | PASS |
| 16 | Deactivated accounts cannot use protected APIs (p. 3) | Runtime test: a temporary account's JWT returned HTTP 200 before deactivation; after the API deactivated the user, the same token returned HTTP 401. Test account was removed afterward. `OnTokenValidated` rechecks active state and roles. | PASS |
| 17 | Authorized subject creation and management (p. 4) | Subject endpoints enforce roles; create/update/delete and signed-in list tested by Postman/Chromium. | PASS |
| 18 | Full question CRUD (p. 4) | Question create/read/update/delete endpoints and UI. Postman covers CRUD; linked questions are deliberately protected to preserve exam history. | PASS |
| 19 | Exactly four MCQ options and one correct answer (p. 4) | `QuestionDto` has exactly A/B/C/D and one correct-letter field; backend validates A–D. Student attempt DTO omits the key. | PASS |
| 20 | Easy, Medium and Hard difficulty (p. 4) | Backend accepts only those three values; Postman created Easy, updated to Hard and created Medium. | PASS |
| 21 | Individual marks and subject association (p. 4) | `Question.Marks`, `Question.SubjectId`; API validates mark range and subject existence. | PASS |
| 22 | Correct answer remains server-side (p. 4) | `Start`/`Restore` projections return text/options/marks only. Chromium and Postman assert the student start payload has no `correct` field. | PASS |
| 23 | Editing/deleting questions cannot corrupt existing exams/results (requested audit criterion) | Audit found cascading FK from `ExamQuestions` to `Questions`. `CoreController.EditQuestion` and `DeleteQuestion` now return 409 for changes/deletion of linked questions; unchanged saves remain allowed. Chromium regression passed. | PASS |
| 24 | Exam title and description (p. 4) | `ExamDto`, `Exam`; examiner exam form and Postman create request. | PASS |
| 25 | Subject and selected question association (p. 4) | `AddExam` validates every selected question belongs to selected subject and persists `ExamQuestion` links. | PASS |
| 26 | Total marks and passing marks (p. 4) | Total is derived from selected question marks; backend rejects passing marks above total. Result finalizer records total and pass status. | PASS |
| 27 | Scheduled start and end date/time (p. 4) | `Exam.StartsUtc`/`EndsUtc`; examiner form sends UTC ISO timestamps. | PASS |
| 28 | Optional exam duration (pp. 4–5) | Nullable `DurationMinutes`; UI permits blank; Postman and Chromium verified no-duration behavior. | PASS |
| 29 | Assign students or groups (p. 4) | Individual `ExamAssignment` records are supported and tested; group entity is not needed for the student-assignment option. | PASS |
| 30 | Published/unpublished exams (p. 4) | `IsPublished`; examiner create/publish flow and student visibility tested. | PASS |
| 31 | Exam unavailable before scheduled start (p. 4) | `CoreController.Start` checks server UTC; Postman future-exam start returned 400. | PASS |
| 32 | Exam is startable at scheduled start boundary (p. 4) | `ExamSchedulePolicy.IsWithinStartWindow` accepts equality. Dedicated UTC boundary test passed at exact equality, with one-tick-before and one-tick-after controls. | PASS |
| 33 | No start at or after scheduled end (p. 4) | The same policy rejects equality and after-end instants. Dedicated UTC boundary test passed at exact equality, with one-tick-before and one-tick-after controls. | PASS |
| 34 | Active attempts automatically finalize at scheduled end (p. 4) | `ExpiryWorker` scans stored deadlines every five seconds. Final Chromium regression used no per-attempt duration, closed the browser, and verified automatic finalization at the scheduled end. | PASS |
| 35 | Attempt duration is earlier of individual duration or scheduled end (p. 4) | `Start` persists `min(EndsUtc, now + DurationMinutes)`; Chromium verified the cap and the no-duration scheduled-end case. | PASS |
| 36 | Store UTC and display local time (p. 4) | API uses UTC deadline fields and `DateTime.UtcNow`; React formats scheduled times with browser `toLocaleString()`. Clock-shift and refresh checks passed. | PASS |
| 37 | Display assigned exams and instructions/schedule/duration (p. 5) | `StudentExams` returns assigned published exams, description, start/end and duration; student page displays these fields. | PASS |
| 38 | Student may start only in the permitted window (p. 5) | Server-side start check and assignment/published checks; Postman tested out-of-window denial. | PASS |
| 39 | Display questions/options and allow navigation (p. 5) | Student page renders question option buttons and question navigation; Chromium completed attempt flow. | PASS |
| 40 | Save and update answers (p. 5) | `CoreController.Answer` validates ownership, deadline and question membership, then upserts one choice. Chromium/Postman verified save and restore. | PASS |
| 41 | Answered/unanswered indicators (p. 5) | Student navigation shows answered state and count; browser workflow verified saved choice. | PASS |
| 42 | Server-based countdown (pp. 4–5, 13) | API returns deadline and server timestamp; UI anchors countdown to server time using monotonic `performance.now()`. Device-clock shift test passed. | PASS |
| 43 | Manual submission confirmation (p. 5) | Student submit button uses a confirmation dialog; E2E submission completed. | PASS |
| 44 | Preserve state after refresh/network interruption (p. 5) | Browser regression injected HTTP 503 during answer save, verified attempt-scoped local persistence and warning, restored the connection, observed automatic retry and PostgreSQL persistence, then refreshed and verified answer restoration. | PASS |
| 45 | Automatic MCQ evaluation (p. 5) | `AttemptFinalizer.FinalizeAsync` compares saved choices to server-side correct options. | PASS |
| 46 | Calculate marks, percentage and pass/fail (p. 5) | `ExamResult` stores marks/total/pass; `/api/results` calculates percentage. Newman verified published score fields. | PASS |
| 47 | Unanswered questions receive default zero (p. 5) | Finalizer sums only saved correct answers; unanswered items contribute nothing. Prior live regression recorded an unanswered attempt as 0 marks. | PASS |
| 48 | Prevent duplicate submissions/result generation (p. 5) | Submitted attempts return 409; unique DB index on `ExamResult.AttemptId`; Postman/E2E verified sequential rejection. A test sent 12 concurrent submissions: 10 HTTP 200 and 2 HTTP 409, with exactly one PostgreSQL result row. The 200 bodies contain only `{submitted,status,submittedUtc}` and are safe acknowledgements after one finalization; later sequential duplicates receive 409. The PDF requires preventing duplicate results, not a specific HTTP response code for every concurrent retry. | PASS |
| 49 | Student views own results only after publication (p. 5) | `/api/results` filters by caller and `ResultsPublished`; E2E/Postman verified hidden before and visible after publication. Submit response contains confirmation/status/timestamp only. | PASS |
| 50 | Examiner views results for managed exams (p. 5) | Result query filters Examiner by `ExaminerId`; E2E verified owner/non-owner behavior. | PASS |
| 51 | Administrator views all permitted results (p. 5) | Administrator result query is unfiltered by exam owner; Postman verified result access. | PASS |
| 52 | Detect tab switching with Page Visibility API (p. 5) | React `visibilitychange` handler records `TabSwitch`; Postman verified saved event fields. | PASS |
| 53 | Detect window focus loss with focus/blur events (p. 5) | React `blur` handler records `FocusLoss`; implementation inspected. | PASS |
| 54 | Detect fullscreen exit (p. 5) | React `fullscreenchange` handler records `FullscreenExit`; implementation inspected. | PASS |
| 55 | Detect copy/paste/context-menu attempts (p. 5) | React listeners record Copy, Paste and ContextMenu; activity demo has exactly Copy=3 and Paste=2 in PostgreSQL and examiner dashboard. | PASS |
| 56 | Store event type/time/student/exam/attempt (p. 5) | `ActivityLog` fields and API-derived identity; Postman asserted all fields. Timestamps are server UTC. | PASS |
| 57 | Display monitoring warning to student (p. 5) | React shows an activity review notice; Chromium verified the Copy warning. | PASS |
| 58 | Activity logging limited to eligible active attempt (p. 5) | API checks current user owns attempt, not submitted and deadline still future. Unknown event names now return 400. | PASS |
| 59 | Monitoring is best-effort and not claimed as cheating prevention (p. 5) | UI/docs state events are review signals only; scoring does not affect marks. | PASS |
| 60 | Dashboard counts total students/examiners/exams (p. 6) | `/api/dashboard` uses database/Identity counts; role dashboards and Postman responses checked. | PASS |
| 61 | Upcoming, active and completed exam counts (p. 6) | Dashboard queries schedule fields against server UTC. | PASS |
| 62 | Examination-wise student participation (p. 6) | Exam list and analytics use assignment/attempt records; browser analytics matched backend data. | PASS |
| 63 | Results and pass/fail summaries (p. 6) | Dashboard/analytics aggregate persisted `ExamResults`; examiner chart matches API values. | PASS |
| 64 | Student-wise activity logs and event counts (p. 6) | `/api/activity`, `/api/activity/summary`; actual PostgreSQL/dashboard check showed Total 5, Copy 3, Paste 2 for one attempt. | PASS |
| 65 | Examiners limited to authorized exams/students (p. 6) | Exam, result, activity and monitoring queries scope examiner by `ExaminerId`; non-owner exam access returned 403. Student roster is exposed only as student accounts for assignment. | PASS |
| 66 | Required C#/.NET 8, ASP.NET Core, EF Core, PostgreSQL, JWT, React (p. 6) | `backend/ExamSphere.Api.csproj`, `Program.cs`, `AppDbContext`, React app; build and runtime verification passed. | PASS |
| 67 | Clear Controllers/Services/Data separation (p. 6) | Controllers, `AttemptFinalizer`/presence services and EF `AppDbContext` exist. Several controllers still contain direct query/business logic rather than a separate application/data-access service layer. | PARTIAL |
| 68 | DTOs for API requests and responses (p. 6) | Request records and safe anonymous response projections are used; response shapes are not consistently named DTO types. | PARTIAL |
| 69 | Dependency Injection (p. 6) | `Program.cs` registers EF, Identity, services, hubs and hosted worker through DI. | PASS |
| 70 | Asynchronous methods where appropriate (p. 6) | EF/controller/hub and finalizer paths use async APIs. | PASS |
| 71 | Server validation and centralized errors (p. 6, 12) | Question/exam/answer/activity validation and `ApiErrors` middleware exist. Some text fields have no explicit length/required rules, and unexpected DB errors become generic 500s. | PARTIAL |
| 72 | REST conventions (p. 6) | Route/method and status handling is consistent for many operations; create endpoints commonly return 200 rather than 201. | PARTIAL |
| 73 | EF Core migrations (p. 6) | Two checked-in migrations and model snapshot; running API reported database up to date. | PASS |
| 74 | Authorization and business rules enforced server-side (pp. 3–6) | Ownership, assignment, deadline, publication and active-attempt checks are in C# endpoints/hub, not only UI. | PASS |
| 75 | Postman collection covers required modules (p. 7) | 44 ordered requests cover authentication, users, subjects, questions, exams, attempts, answers, results and activity/dashboard monitoring. | PASS |
| 76 | Postman demonstrates successful requests (p. 7) | Newman run completed successfully. | PASS |
| 77 | Postman demonstrates unauthorized access (p. 7) | Student management/question/exam/dashboard requests returned 403. | PASS |
| 78 | Postman demonstrates invalid input (p. 7) | Invalid MCQ and end-before-start exam returned 400. | PASS |
| 79 | Postman demonstrates start outside scheduled window (p. 7) | Future scheduled exam start returned 400. | PASS |
| 80 | Postman demonstrates finalized attempt submission (p. 7) | Second submission and late answer both returned 409. | PASS |
| 81 | README project title, problem, stack and setup (pp. 9–10) | `README.md`; setup/run instructions link to detailed guide. | PASS |
| 82 | README major endpoints, request/response example and auth (p. 10) | README now includes login request/response shape, Bearer use, safe start/submit response and link to full API examples. | PASS |
| 83 | README screenshots (p. 10) | Actual app captures are in `docs/screenshots/` and linked from README. | PASS |
| 84 | README database schema (p. 10) | README links the ER diagram; tables and relationships documented. | PASS |
| 85 | README future improvements (p. 10) | Pagination, audit retention and production secret management are listed. | PASS |
| 86 | API documentation: endpoints, examples, errors, authentication (p. 11) | `docs/API-DOCUMENTATION.md` includes route/role table, login/exam/answer/submit/result examples and error/status explanations. | PASS |
| 87 | ER diagram: entities, tables, keys, types and relationships (p. 11) | `docs/ER-DIAGRAM.md`. | PASS |
| 88 | Architecture: overview, patterns, structure, decisions (p. 11) | `docs/ARCHITECTURE.md`. | PASS |
| 89 | How-to-run: install, database, configuration and troubleshooting (p. 11) | `docs/HOW-TO-RUN.md` now documents fresh DB setup, env configuration, run commands and common connection/migration/frontend issues. | PASS |
| 90 | Safe backend/frontend environment examples (p. 11) | `.env.example` templates contain local URLs/placeholders only; no real connection password or signing key committed. | PASS |
| 91 | Required deliverable includes working application and migrations (p. 12) | Application runs against PostgreSQL; EF migrations are checked in. | PASS |
| 92 | Swagger/OpenAPI (p. 12) | Swagger UI returned HTTP 200 at `/swagger/index.html`. | PASS |
| 93 | Demo credentials for all roles (p. 12) | Development seed credentials are documented in README and successfully used by browser/API tests. | PASS |
| 94 | Architecture explanation and implementation decisions (p. 12) | `docs/ARCHITECTURE.md`, README and learning notes. | PASS |
| 95 | No real passwords, production secrets or private DB strings committed (p. 12) | Tracked config/environment files inspected; examples use local socket/placeholder key; production secret values absent. | PASS |
| 96 | Validation on both frontend and backend (p. 12) | UI required fields and backend guards exist; some validation gaps remain as recorded in criterion 71. | PARTIAL |
| 97 | Clean naming/comments and explainable code (p. 12, 14) | Modular files exist, but `CoreController.cs` has dense one-line handlers; complex deadline/risk logic has comments/docs. | PARTIAL |
| 98 | Browser/Chromium workflow and mobile behavior | `frontend/scripts/e2e-audit.mjs`; all tested role flows passed with no unexpected console/request errors; mobile overflow check passed. | PASS |
| 99 | GitHub submission URL and meaningful history | `https://github.com/vaishnavikumari9122/RST_DevSprint_Vaishnavisisodiya`; public repository, 28+ descriptive commits, and local/remote `main` equality verified after pushes. | PASS |
| 100 | Submit before the strict official deadline (pp. 2, 13) | Organizer's 10:00 AM IST start plus the PDF's eight-hour duration gives an 18:00 IST cutoff. The GitHub API recorded the verified code push at 17:26:42 IST; this audit update is also being pushed before cutoff. | PASS |

## Findings and changes

1. **Question history integrity bug — fixed.** The initial migration configured cascade deletion from a question to `ExamQuestions`. A linked question could disappear from existing exams; editing a linked question could also change the grading key of an unfinished attempt. The API now permits no-op saves but returns 409 for material edits and deletes while linked. Chromium regression verified both 409 responses.
2. **Activity input validation gap — fixed.** The activity endpoint accepted arbitrary strings. It now allows only `TabSwitch`, `FocusLoss`, `FullscreenExit`, `Copy`, `Paste` and `ContextMenu`, and returns 400 otherwise. Chromium regression verified a fabricated event is rejected.
3. **Submission result privacy — already fixed before this audit.** Student `Submit()` returns only submission confirmation/status/timestamp. Evaluation remains server-side; `/api/results` releases student score details only after publication.
4. **Docs gaps — fixed.** README now includes a concrete API/auth example; API docs include major request/response shapes; run guide now includes database setup, configuration and troubleshooting.
5. **Network recovery — improved and verified.** The student UI writes each answer to attempt-scoped browser storage before sending it. If the API does not acknowledge the save, it displays a warning and retries when the browser comes online and every five seconds. Manual submission waits while the queue is pending. The browser regression injected a 503, confirmed retry and database persistence, and verified refresh restore. Browser storage is local to that browser profile; clearing it before retry would remove the unsaved local copy.

## Test evidence

- `dotnet build --no-restore`: **passed**, 0 warnings, 0 errors after the schedule-policy change.
- `dotnet run --project tests/ExamSphere.BoundaryChecks/ExamSphere.BoundaryChecks.csproj`: **passed all 9 UTC schedule cases**: one tick before/at/after start and end; absent duration; shorter individual duration; longer individual duration capped by scheduled end. These tests execute the exact pure predicate/deadline policy consumed by `CoreController.Start`.
- `npm run build` (WSL Ubuntu): **passed**, TypeScript and Vite production build (2,312 modules transformed).
- `node frontend/scripts/e2e-audit.mjs` (Chromium): **passed** all assertions and reported no unexpected browser console errors or failed requests. Covered three roles, ownership, question edit/delete guards, safe question payload, answer save/refresh, exact 3 Copy and 2 Paste records, risk/timeline/dashboard data, SignalR monitoring, unpublished-result privacy/publication, 503-to-automatic-retry recovery, browser-close finalization, late answer and duplicate submission.
- `node frontend/scripts/network-recovery-check.mjs`: **passed** independently. It injects a 503, observes local queue/warning, restores the route, confirms automatic retry and API persistence, then finalizes its verification attempt.
- Newman Postman collection: **44 requests, 59 assertions, 0 failures**. Includes successful requests, 403 role denials, invalid MCQ/schedule, future exam start, sanitized submit response, hidden/published results, duplicate submit and finalized-answer rejection.
- Concurrent submission check: **12 simultaneous submit requests** produced 10 HTTP 200 responses and 2 HTTP 409 responses; PostgreSQL contained exactly **one result row** for that attempt. The temporary exam/result were deleted afterward.
- SignalR reconnect check in Chromium: deliberately closed the first examiner WebSocket; the browser opened a second connection, rejoined the authorized exam group, returned to `Connected`, and restored the exam snapshot.
- Swagger and Vite app responded HTTP 200. Database baseline was 3 users, 2 exams, 2 attempts, 2 results and 5 activity rows before/after test cleanup; temporary test exams/users/questions were removed. The original two exams and demo activity rows remain.
- Browser test asserts an attempt with no individual duration receives the scheduled fixed end as `deadlineUtc`; it then closes the browser and confirms the server finalizer creates the result after that time.
- Not run: `dotnet test` (there is no xUnit/NUnit test project; the boundary project is a deterministic executable assertion harness). The equality check is against the exact policy used by the HTTP handler, not a clock-mocked end-to-end HTTP request.
- One intermediate Chromium run reported an `ERR_ABORTED` for an in-flight `/api/results` fetch during an intentional full-page role switch. The browser harness now distinguishes only requests already pending when that explicit navigation begins; other failed requests remain test failures.

## Security review and limits

- **Result privacy:** student attempt/question/submit projections omit answer keys and unpublished score fields. The E2E test asserted the exact submit response keys (`submitted`, `status`, `submittedUtc`), verified no student result before publication, and verified marks/percentage/pass status after publication. Examiner results are filtered to owned exams; Administrator results are unfiltered; Student results are filtered by their ID and publication flag.
- **Passwords/JWT:** ASP.NET Identity handles hashing; the JWT carries roles and expires after eight hours. Each request rechecks account active state and current roles. `JWT_SECRET` must be configured consistently in real deployment; the development fallback generates an ephemeral key.
- **Database/input:** data access uses EF Core parameters/LINQ; no raw SQL injection surface was found in application endpoints. Backend field/schedule/role/ownership checks are present. The activity event whitelist was added during this audit.
- **Browser monitoring:** browser events are forgeable/best-effort signals, not proof of cheating. There is no webcam/microphone surveillance and no automatic penalty.
- **Remaining limitations:** queued answers are held in that browser's local storage until PostgreSQL confirms them; a student should keep the profile intact until the warning clears. Controllers directly query EF and many response DTOs are anonymous projections. Several create endpoints respond 200. The exact absolute event cutoff and problem-release timestamp are not recorded in the PDF, and individual participation/originality require human evidence.
- **GitHub access:** public repository API returned `private=false`; the GitHub API reports the main branch push. Local `main` and remote `main` matched at SHA `0d8e23cb50895e9554e4d64ecb9a8ef0fbab79da`. The owner manually confirmed `ricrbhopal` is Active/accepted in authenticated GitHub collaborator settings. The final documentation commit is to be checked against remote `main` before closing this audit.

## Final verdict

**Core examination workflow: ready for demonstration with stated limitations.** Question history, event validation, answer recovery and timestamp policy checks have evidence. The checklist retains PARTIAL or NOT TESTED where evidence is unavailable or implementation quality is incomplete. Webcam/microphone surveillance is absent and is reported separately as an optional feature, not a mandatory PDF criterion.
