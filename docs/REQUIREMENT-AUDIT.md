# ExamSphere requirement audit

## Source and audit scope

The original `RST_DevSprint_Problem_Statement.pdf` was located in the user's Downloads folder and all 15 pages were extracted and read for this final audit (page 15 is blank). The detailed requirement-by-requirement evidence and status are in `docs/FINAL-COMPLIANCE-AUDIT.md`.

## Functional requirements

| Requirement | Implementation evidence | Status / limitation |
|---|---|---|
| Administrator, examiner and student roles | ASP.NET Identity roles, role claims in JWT, role-specific navigation and `[Authorize]` attributes | Implemented; token validation now checks that the account is active and token roles still match database roles. |
| Secure login and password storage | ASP.NET Identity `UserManager` creates users and verifies passwords; no plaintext password column | Implemented. Demo credentials are development-only. |
| Administrator user management | `GET/POST/PUT /api/users`, deactivate endpoint; React create, edit role/email/active state, deactivate confirmation | Implemented in UI. |
| Subject management | API supports create/read/update/delete; React supports create/read/update; delete is shown only to Administrator | Implemented. Deletion can fail when foreign-key references exist, and the UI reports that. |
| Four-option MCQ bank, difficulty and marks | Question entity/API; React add/edit/delete; server validates prompt, four options, correct letter, difficulty, marks and subject | Implemented. Correct option is returned to privileged question managers only; student attempt DTO omits it. |
| Exam creation, schedule, assignment and publication | API validates UTC window, optional duration, subject/question consistency, student assignments and passing-score maximum; React creates drafts, assigns, publishes/hides | Implemented. Duration can be left blank; attempt deadline then uses scheduled end. Browser displays local time; API enforces UTC. |
| Student instructions, timer and question navigation | Exam description, live countdown based on server deadline, question list and answered state | Implemented. The countdown is informational; the server deadline is authoritative. |
| Auto-save and refresh recovery | Answer API persists each choice; initial student-exam load restores the open attempt and saved answers | Implemented; this review added automatic reload recovery. |
| Manual confirmation and submission | Confirmation dialog before submit; API finalizes and returns only submitted/status/timestamp | Implemented. Submission payload contains no marks, percentage, pass/fail or correct answer. Duplicate submit returns conflict. |
| Deadline enforcement and offline finalization | Answer endpoint rejects submitted/expired attempts; hosted expiry worker finalizes due attempts every five seconds | Implemented in application while the API service is running. A powered-off server cannot execute background work until restarted. |
| Automatic evaluation and one result per attempt | Server-side correct-answer comparison; unanswered answers score zero; DB unique index on result attempt ID | Implemented. |
| Result publication and visibility | Examiner/admin publish toggle; student result query filters to published exams | Implemented. |
| Browser activity events, warnings and per-attempt counts | Client records tab visibility, focus, fullscreen, copy, paste and context-menu events; student sees a review notice; `/api/activity/summary` groups and counts PostgreSQL records by student, exam and attempt | Implemented. Examiner rows show total plus Copy, Paste, Tab Switching, Fullscreen Exit, Focus Loss and Right Click. Signals are not proof of misconduct. |
| Explainable proctoring risk | Backend calculates 0–100 scores with Low/Medium/High categories and a per-attempt points breakdown | Implemented as human-review guidance only. Copy/Paste share one bucket; related tab/focus/fullscreen events use the maximum count. Scores never affect marks or declare misconduct. |
| Student activity timeline | `/api/activity` supplies event timestamps, descriptions, student, exam and attempt; React offers student, exam, event and attempt filters | Implemented; examiner results remain ownership-scoped. |
| Role dashboards and participation | Database dashboard API provides counts; exam list shows assigned and attempted counts; examiner metrics and logs are scoped to owned exams | Implemented. |
| Real-time examination monitoring | Authenticated SignalR hub, owner-checked exam groups, student attempt validation, 15-second heartbeat and live activity/progress/presence/finalization events | Implemented and browser/API checked; reconnects rejoin after authorization. Presence is in-memory and expires after 45 seconds without heartbeat. |
| Database-backed analytics | `/api/analytics` returns activity distribution, risk categories, per-exam completion, and pass/fail counts | Implemented from PostgreSQL aggregates and shown as responsive charts. |
| Unpublished result privacy | Student `Submit()` response and `/api/results` visibility filter | Student receives confirmation/status/time only; score data stays in the database until Examiner/Administrator publishes. Examiner results are limited to owned exams; Administrator can see all. |
| Network recovery and centralized errors | Answer API persistence and restore; `ApiErrors` middleware in `backend/Program.cs` | Chromium regression simulates a temporary 503, checks the visible save failure, retries successfully, and verifies refresh restore. Middleware is registered before controllers, maps `InvalidOperationException` to 400, logs unexpected exceptions and returns a generic 500 body. Unsaved choices are not auto-replayed. |
| Preserve question and grading history after an exam uses a question | `CoreController.EditQuestion` and `DeleteQuestion` | Final audit found PostgreSQL's question-to-exam join uses cascade deletion. The API now returns 409 for changed/deleted questions already linked to any exam; unchanged edit submissions still succeed. Chromium regression verifies both protected operations. |

## Technical and submission requirements

| Requirement | Evidence | Status / limitation |
|---|---|---|
| .NET 8 C# backend, EF Core and PostgreSQL | `backend/ExamSphere.Api.csproj`, `AppDbContext`, Npgsql configuration and migrations | Implemented; React/Vite is frontend tooling only. |
| React student and management interfaces | `frontend/src/App.tsx`, shared responsive stylesheet | Implemented. Browser audit is included in `frontend/scripts/e2e-audit.mjs`. |
| Authenticated live-monitor transport | ASP.NET Core SignalR hub and compatible `@microsoft/signalr` 8.x client | Implemented; JWT authentication, role checks and ownership checks are enforced server-side. |
| API documentation and Swagger | `docs/API-DOCUMENTATION.md`, `/swagger` | Implemented. |
| Postman collection | `postman/ExamSphere.postman_collection.json` | Implemented; ordered collection captures created IDs/times and tests successful requests, role denials, invalid input, out-of-window starts and finalized attempts. |
| ER diagram and architecture | `docs/ER-DIAGRAM.md`, `docs/ARCHITECTURE.md` | Implemented. |
| README, run guide, demo account and learning notes | `README.md`, `docs/HOW-TO-RUN.md`, `docs/LEARNING-NOTES.md` | Implemented. Seed password is a local development convenience and must be changed for deployment. |
| Screenshots | `docs/screenshots/` | Includes refreshed Chromium captures of the clean demo's activity counts, risk timeline, live monitoring and database-backed analytics. |
| Public GitHub repository, collaborator, incremental commits | Existing configured remote and commit history | Previously verified in the project session. Recheck repository settings if collaborator status changed since then. |
| Secrets excluded | Environment-variable configuration; `backend/appsettings.json` contains no database/JWT secret | No committed production secret found in reviewed configuration. Demo credentials are intentionally seeded for local demonstration only. |

## Verification record

Final verification completed on 15 Dec 2026:

- `dotnet build --no-restore`: passed, zero warnings and zero errors.
- `npm run build`: passed (TypeScript check and Vite production build).
- `npm run test:e2e`: passed in Chromium. It exercised Administrator/Examiner/Student access, edit controls, examiner exam ownership, exam assignment and publication, optional-duration deadline behavior, safe student question payloads, answer save and reload recovery, browser activity review, result hiding/publication, and mobile-width overflow.
- The browser regression now also creates three Copy and two Paste records for one attempt, reads the examiner's per-attempt summary and checks that the visible row displays Total 5, Copy 3, Paste 2, and zero for the other event types.
- Browser regression also verifies the risk score/breakdown, combined timeline filters, non-owner/Student authorization denials, examiner SignalR connection, progress and analytics charts against returned database values.
- The browser test closed a one-minute attempt's browser, waited past the deadline, then confirmed automatic result creation, late-answer rejection (409) and duplicate-submit rejection (409).
- Student submission privacy was checked at HTTP level: `Submit()` returns only `submitted`, `status`, and `submittedUtc`; the student sees no result before publication, the owning examiner can read the stored evaluation before publication, and the student receives marks/percentage/pass status only after publication.
- A browser 503 on answer save displayed the existing failure message; retrying after connectivity returned saved the new choice and a page refresh restored it from PostgreSQL.
- Browser console errors and failed requests: none during the successful run.
- The Postman collection completed 44 requests and 59 assertions with zero failures, including an exam start rejected before its scheduled window and checks that submission responses contain no result details.
- A separate live API check submitted an attempt with no saved answers and received a score of 0/2; the temporary exam and result were removed afterward.
- The new activity summary was checked in Chromium against PostgreSQL records: one student's attempt displayed **Total 5, Copy 3, Paste 2** and zero for the other four event types. A direct PostgreSQL query for that attempt returned exactly three `Copy` and two `Paste` rows. The screenshot is `docs/screenshots/examiner-activity-counts.png`.
- A separate live SignalR smoke test connected an examiner and student, received Online/Offline broadcasts, verified the Student could not join an examiner group, and checked server presence. A browser interaction verified answer progress updates from 0% to 100% over SignalR.
- Analytics API/browser checks matched actual aggregates: Copy 3, Paste 2, one Low-risk attempt, and database-backed exam completion values.
- Swagger returned HTTP 200; `npm run build` passed; Postman collection parsed as valid JSON.
- Temporary browser/Postman regression rows are removed. The local PostgreSQL database retains the three seeded users, the original seed exam, and the clearly titled `Examiner Activity Count Demo` with its one submitted attempt/result and five activity records (exactly three Copy and two Paste) for repeatable demonstration.
- Final database check after cleanup: 3 users, 2 exams and 2 stored attempts; the retained activity-count demo attempt has exactly five activity records (Copy=3, Paste=2). Browser/Postman temporary exams were removed.
- Final screenshots were captured from the running Chromium app after cleanup; the analytics capture shows 5 events, 2 exams, and 1 published result, matching the persisted demo database.
- Fixed-deadline regression additionally checked start and restore server-time anchors, the duration cap against scheduled end, the visible local fixed-submission timestamp, timer warnings at 10/5/1 minutes using a controlled monotonic browser clock, refresh recovery with the device clock shifted one hour, and browser-closed automatic finalization.

Run `npm run test:e2e` from `frontend/` with the API and Vite server running to replay the browser workflow. The test uses the three seeded local roles and creates temporary exams in the configured development database.
