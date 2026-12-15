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
