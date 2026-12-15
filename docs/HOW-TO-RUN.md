# How to run ExamSphere

Development is configured for WSL Ubuntu 24.04 and PostgreSQL 16.

```bash
cd /mnt/c/Users/DELL/OneDrive/Desktop/hakathon/backend
dotnet run
```

Open Swagger at `http://localhost:5080/swagger` after setting the launch URL to port 5080, or use `dotnet run --urls http://localhost:5080`.

The default local connection uses the PostgreSQL Unix socket and the Linux account `examdev`. Override it with `EXAMSPHERE_DB` if needed. Development seed users are listed in the README. Do not use the development seed password outside a local demo.
