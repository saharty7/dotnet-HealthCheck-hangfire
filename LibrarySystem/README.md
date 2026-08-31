# LibrarySystem

A single ASP.NET Core Web API project combining **Background Jobs (Hangfire)** and **Health Checks**, both on **.NET 10**. Swagger is at `/swagger`.

There are no comments in the source code, per your request — everything is explained here instead.

## What was fixed from the previous version
The build was failing with:
```
error CS0246: The type or namespace name 'HealthCheckOptions' could not be found
```
`HealthCheckOptions` lives in the `Microsoft.AspNetCore.Diagnostics.HealthChecks` namespace (it's the middleware options type, different from `Microsoft.Extensions.Diagnostics.HealthChecks`, which only has `IHealthCheck`/`HealthCheckResult`). The missing `using Microsoft.AspNetCore.Diagnostics.HealthChecks;` has been added to `Program.cs`. The two previous projects were also merged into this single app, as requested.

> **Note on this delivery:** this sandbox has no .NET SDK installed and can't reach `nuget.org`, so I still can't run `dotnet build` myself to compile-verify it. I fixed the specific error you reported and re-checked every API used against current docs, but please run `dotnet restore && dotnet build` as your first step — if a package version fails to resolve, run `dotnet add package <Name>` with no version to grab the latest compatible one.

## Folder structure
```
LibrarySystem/
  Models/         Book, Loan, JobLog, BorrowBookRequest, PricingApiState
  Data/           LibraryDbContext (EF Core, SQLite -> library.db)
  Services/       job logic, loan logic, the custom health check
  Controllers/    Books, Loans, JobLogs, Jobs, HealthTest
  Program.cs
  appsettings.json
```

One `LibraryDbContext` now holds `Books`, `Loans`, and `JobLogs` all together. One `appsettings.json` holds both the DB/Hangfire connection strings and the job schedule settings.

## Part 1 — Background Jobs (Hangfire)
Borrowing a book (`POST /api/loans/borrow`) does three things without making the caller wait:

| # | What | Hangfire mechanism |
|---|------|---------------------|
| 1 | "Thank you for borrowing" confirmation, written to console + the `JobLogs` table | **Fire-and-forget** — `BackgroundJob.Enqueue` |
| 2 | Overdue reminder for that specific loan | **Delayed** — `BackgroundJob.Schedule`, fires 20 seconds after borrowing (stands in for "1 week") |
| 3 | Daily sweep logging every book overdue as of today | **Recurring** — `RecurringJob.AddOrUpdate` with a cron expression |

**How the gotchas were handled**
1. **Never pass a full entity into a job.** `LoanService` only ever passes `loan.Id` (an `int`) into `Enqueue`/`Schedule`. `NotificationJobs` re-loads the loan from the database when the job actually runs.
2. **Referenced record deleted before the job runs.** Both job methods check `if (loan == null)` and log e.g. *"Loan 3 no longer exists by the time the reminder fired, skipping"* instead of throwing. Test it: borrow a book, `DELETE /api/loans/{id}` before the 20 seconds are up, then check `GET /api/joblogs`.
3. **A job that throws.** `POST /api/jobs/fail` enqueues `FailDeliberatelyAsync()`, which divides by zero on purpose. Watch `/hangfire` → Jobs → Failed — Hangfire's default retry policy retries **10 times** with back-off before marking it `Failed`.
4. **Time zones.** Hangfire's cron scheduler runs in **UTC by default**. The recurring job is registered with an explicit `RecurringJobOptions.TimeZone` read from `appsettings.json` (`JobSettings:DailyCheckTimeZoneId`, defaults to `"Egypt Standard Time"`, falling back to the machine's local zone if that ID isn't recognized). Check `/hangfire` → Recurring Jobs → next execution time.

**Endpoints:** `GET/POST /api/books`, `POST /api/loans/borrow`, `GET /api/loans`, `DELETE /api/loans/{id}`, `GET /api/joblogs?jobType=...`, `POST /api/jobs/trigger-daily-check`, `POST /api/jobs/fail`. Dashboard: **`/hangfire`**.

## Part 2 — Health Checks
- `GET /health` — built-in endpoint, plain text `Healthy`/`Unhealthy`
- `GET /health/detailed` — JSON with every check's name, status, description, and duration listed **individually**
- Checks registered:
  1. **`database`** — `AddDbContextCheck<LibraryDbContext>()`, genuinely tries to connect to the SQLite file
  2. **`book_pricing_api`** — custom `IHealthCheck` (`BookPricingHealthCheck`) simulating a fake external book-pricing API, with three real states (`Healthy` / `Degraded` / `Unhealthy`) driven by the `FakePricingApiState` singleton

**Testing walkthrough**
1. `GET /health` → `Healthy`
2. Break the DB: stop the app, set `ConnectionStrings:LibraryDb` in `appsettings.json` to something invalid (e.g. `"Data Source=/no/such/folder/x.db"`), run again, hit `/health` → `Unhealthy`. Revert afterwards.
3. Force each state via Swagger and re-check `/health/detailed` after each:
   - `POST /api/healthtest/pricing-api-state/Healthy`
   - `POST /api/healthtest/pricing-api-state/Degraded`
   - `POST /api/healthtest/pricing-api-state/Unhealthy`
4. With one check unhealthy and the other healthy, `GET /health/detailed` shows both individually rather than one combined pass/fail.

## Running it
```bash
cd LibrarySystem
dotnet restore
dotnet run
```
Open the URL shown in the console + `/swagger` (opens automatically in Development). SQLite files (`library.db`, `hangfire.db`) are created next to the executable on first run — no setup needed.
