# Architecture

ExamSphere is a browser client, an ASP.NET Core REST API, and PostgreSQL.

```mermaid
flowchart LR
  Browser[React and Vite] -->|JWT over HTTP| API[ASP.NET Core controllers]
  API --> Identity[ASP.NET Identity]
  API --> Services[Attempt finalizer and expiry worker]
  API --> EF[Entity Framework Core]
  Services --> EF
  EF --> DB[(PostgreSQL)]
```

Controllers validate the caller's role and resource ownership. Identity hashes passwords. EF Core maps C# entities to relational tables and generates migrations. The background service finds attempts past their UTC deadline and calls the same finalization service as manual submission. The result table has a unique attempt index.

The development UI is intentionally a single React app that changes navigation according to the role claim returned at login. The API remains the authority for access.

Browser monitoring uses visibility, focus, fullscreen, copy, paste and context-menu browser events. These records are review signals and do not prove cheating.
