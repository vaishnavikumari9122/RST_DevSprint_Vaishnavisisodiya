# Architecture

ExamSphere is a browser client, an ASP.NET Core REST API, and PostgreSQL.

```mermaid
flowchart LR
  Browser[React and Vite] -->|JWT over HTTP| API[ASP.NET Core controllers]
  Browser -->|JWT over SignalR| Hub[Monitoring hub]
  API --> Identity[ASP.NET Identity]
  API --> Services[Attempt finalizer and expiry worker]
  API --> Risk[Risk and analytics projections]
  API --> EF[Entity Framework Core]
  Hub --> Presence[In-memory connection presence]
  Hub --> API
  Services --> EF
  EF --> DB[(PostgreSQL)]
  Risk --> EF
```

Controllers validate the caller's role and resource ownership. Identity hashes passwords. EF Core maps C# entities to relational tables and generates migrations. The background service finds attempts past their UTC deadline and calls the same finalization service as manual submission. The result table has a unique attempt index.

The development UI is intentionally a single React app that changes navigation according to the role claim returned at login. The API remains the authority for access.

Browser monitoring uses visibility, focus, fullscreen, copy, paste and context-menu browser events. These records are review signals and do not prove cheating.

The examiner activity summary and analytics aggregate persisted PostgreSQL rows. The rule-based risk score combines Copy/Paste into one clipboard signal and uses the maximum of Tab Switching, Focus Loss and Fullscreen Exit as one correlated attention signal. This avoids awarding separate points for events likely caused by the same action. Scores only prioritize human review and never affect marks.

SignalR broadcasts new activity, answer progress, attempt finalization and student presence only to the authorized exam-monitor group. The hub validates JWT roles, student attempt ownership and examiner exam ownership. Connection presence is transient in memory; monitoring snapshots, answers, deadlines, results and activity history are read from PostgreSQL. A reconnect reauthenticates and must rejoin a permitted exam or attempt.
