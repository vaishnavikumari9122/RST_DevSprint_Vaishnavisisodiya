# How to run ExamSphere

Development is configured for WSL Ubuntu 24.04 and PostgreSQL 16.

```bash
cd /mnt/c/Users/DELL/OneDrive/Desktop/hakathon/backend
dotnet run
```

Open Swagger at `http://localhost:5080/swagger` using `dotnet run --urls http://localhost:5080`.

In another Ubuntu terminal:

```bash
cd /mnt/c/Users/DELL/OneDrive/Desktop/hakathon/frontend
npm install
npm run dev
```

Open the Vite address shown in the terminal, normally `http://localhost:5173`.

The default local connection uses the PostgreSQL Unix socket and the Linux account `examdev`. Override it with `EXAMSPHERE_DB` if needed. Development seed users are listed in the README. Do not use the development seed password outside a local demo.

## Fresh PostgreSQL setup

On Ubuntu/WSL, if the `examdev` role and `examsphere` database do not exist, create them using the PostgreSQL administrator account:

```bash
sudo -u postgres createuser --login examdev
sudo -u postgres createdb --owner=examdev examsphere
```

The application uses the local PostgreSQL socket by default. To use a password-authenticated or remote server, set `EXAMSPHERE_DB` to its Npgsql connection string before starting the API. Set a private signing key in `JWT_SECRET` (for example, generate one with `openssl rand -base64 48`) and optionally set `ASPNETCORE_URLS=http://localhost:5080`. Keep actual secrets in your shell or ignored `.env` file; commit only the `.env.example` templates. At startup, EF Core applies checked-in migrations. Demo accounts are seeded only when `ASPNETCORE_ENVIRONMENT=Development`.

## Troubleshooting

- **PostgreSQL connection refused:** check `sudo service postgresql status`, start PostgreSQL if needed, and verify `EXAMSPHERE_DB` points to the correct socket, database and role.
- **Peer authentication failed:** the socket connection expects the Linux account and PostgreSQL role names to match. Run the API as `examdev`, or configure a password-authenticated connection string and matching PostgreSQL authentication rule.
- **Database or migration permission error:** confirm the database exists and is owned by the configured app role; the role needs permission to create/update schema objects during this development setup.
- **Frontend cannot call the API:** check that the API is listening on port 5080, Vite is on port 5173, and `VITE_API_URL` is `http://localhost:5080/api`. The development CORS policy allows the localhost Vite origin.
- **A protected request returns 401 after an API restart:** set a stable local `JWT_SECRET`; without one, a development startup generates an ephemeral signing key and older tokens stop validating.
- **A question cannot be changed/deleted:** if an exam already references it, the API returns 409 to preserve that examination's questions and grading history. Create a new question instead.

## Browser workflow verification

The API and Vite server must both be running, and the development seed data must exist. Playwright uses a local Chromium download; it does not call a paid service or API.

```bash
cd /mnt/c/Users/DELL/OneDrive/Desktop/hakathon/frontend
npm install
npx playwright-core install chromium
npx playwright-core install-deps chromium
npm run test:e2e
```

The dependency command installs the browser's Linux runtime packages and may ask for `sudo`. The browser audit uses the three local demo accounts and creates temporary exams in the configured development database. It exercises role access, ownership, management edits, browser activity review, exam assignment/publication, saved-answer recovery after reload, result publication, safe student question payloads and the server-side expiry worker after closing the browser. Remove the generated exams before using a shared demonstration database.
