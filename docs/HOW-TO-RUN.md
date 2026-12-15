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
