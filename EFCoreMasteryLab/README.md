# EF Core Mastery Lab

An ASP.NET Core MVC teaching app targeting .NET 10, with EF Core 10 and SQLite. From the repository root, run:

```bash
dotnet run --project EFCoreMasteryLab --urls http://localhost:5271
```

Open http://localhost:5271. Startup calls `EnsureCreatedAsync` and seeds the SQLite file when empty. This lab uses schema creation without a migration history. Use **Reset Database** to replace the lab data with a fresh sample dataset in one transaction. You can select another database file with the `LabDatabase` configuration key. Use a dedicated SQLite file for this lab.

| Page | Try it |
| --- | --- |
| Dashboard | Compare employee, department, project, and audit counts and inspect the SQLite provider. |
| CRUD Operations | Add or edit an employee, soft-delete it, reveal archived rows via `IgnoreQueryFilters`, and restore it. |
| Relationships & Loading | Run eager, explicit, and split loading against the same department roster. Compare the SQL and inspect profiles, projects, assignment roles, and assignment dates. |
| Tracking & Projections | Compare result counts, detached entities, shared navigation instances, and DTO projection. Inspect five staged tracker states. The sandbox stages changes without saving them. |
| Concurrency Lab | Simulate two DbContexts editing the same title. Inspect the original, database, and client values, then keep the database value or apply the client title. SQLite uses a GUID concurrency token managed by the interceptor. |
| Bulk & Transactions | Commit two inserts together, simulate an exception and roll back, then process or delete a batch in one SQL statement. Bulk operations bypass the change tracker and the SaveChanges interceptor. |
| Audit / SQL Inspector | Enter an employee name to query via parameterized `FromSqlInterpolated`. Review recent SaveChanges audit rows. |

The SQL panel captures command and transaction events for the current request. EF Core redacts parameter values by default. View the POST response to inspect the exact write command or transaction.

```text
EFCoreMasteryLab/
├── EFCoreMasteryLab.csproj
├── Program.cs
├── Controllers/LabController.cs
├── Data/
│   ├── AppDbContext.cs
│   ├── AuditingInterceptor.cs
│   ├── Entities.cs
│   └── SeedData.cs
├── Views/
│   ├── _ViewImports.cshtml
│   ├── Lab/Workbench.cshtml
│   └── Shared/_Layout.cshtml
└── wwwroot/
    ├── bootstrap.LICENSE.txt
    ├── bootstrap.min.css
    └── lab.css
```
