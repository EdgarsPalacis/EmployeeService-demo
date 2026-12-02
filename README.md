# Employee Service

This is my solution to the Employee Service home assignment. It is a REST API for one company that keeps track of its employees (joining, leaving and coming back), the hours they report and the salary that follows from those hours.

The brief leaves a lot open on purpose, so most of this README is about the choices I made where it was unclear, and why. If something looks odd in the code, the reason is hopefully written down here.

## How to run it

You only need the .NET 10 SDK. The database is SQLite and is created on first start, so there is nothing else to install or set up.

After cloning, from the repository root:

```
dotnet run --project src/EmployeeService.Api --launch-profile https
```

Then open Swagger UI at <https://localhost:7204/swagger>. From there you can read about every operation and call it.

Other useful addresses:

- API base path: `https://localhost:7204/api/v1`
- Live OpenAPI definition: `https://localhost:7204/openapi/v1.json`
- A copy of the definition is committed as [openapi.json](openapi.json). It is regenerated on every build, so it matches the code.

HTTPS uses the ASP.NET Core development certificate. If your browser complains, run `dotnet dev-certs https --trust` once. Or skip HTTPS altogether with `--launch-profile http` and use <http://localhost:5074/swagger> instead.

### Database

The data goes to `src/EmployeeService.Api/employee-service.db`. Migrations run at startup, so the file appears on its own. If you want a clean start, stop the service and delete the `.db` file together with the `-shm` and `-wal` files next to it.

### Tests

```
dotnet test
```

There are two test projects. `EmployeeService.Domain.Tests` tests the business rules directly, without a database or web server. `EmployeeService.Api.Tests` starts the whole application in memory and talks to it over HTTP. Those tests use an in-memory SQLite database (not the EF Core InMemory provider, which ignores unique indexes and foreign keys) and a fake clock, so "today" is whatever the test says it is.

## Trying it out

Swagger UI is fine for a quick look, but for clicking through the API I prefer Postman. You can import the whole API into Postman as a collection straight from <https://localhost:7204/openapi/v1.json>.

A short tour:

1. Create an employee with `POST /api/v1/employees`:

   ```json
   {
     "personalCode": "141078-12345",
     "firstName": "Jānis",
     "lastName": "Bērziņš",
     "email": "jb@example.lv",
     "startDate": "2026-10-01",
     "hourlyRate": "25.45"
   }
   ```

   The response has a `Location` header and the employee in the body, including a `_links` section that lists what you can do with this employee right now. GET links work as they are; for POST and PUT you need a body, and Swagger has examples for all of them.

2. Report some time on a day last month with `POST /api/v1/employees/{employeeId}/time-entries`. You send `workDate`, `fromTime` and `toTime`; times are `HH:mm`, for example `09:00`.
3. Have a look at what that month would pay: `GET /api/v1/employees/{employeeId}/salary-preview?year=2026&month=11`.
4. Calculate the month for the whole company with `POST /api/v1/salary-calculations` and a body with `year` and `month`. This locks the month.
5. Try to add another time entry in that month. You get a 409 with code `month-finalized`.
6. Revoke the calculation with `POST /api/v1/salary-calculations/{salaryCalculationId}/revocation`, and the month is open again.

## Assumptions

These are the places where I had to decide what the brief means.

**One company.** "Company can have any number of employees" — I read this as a single, implicit company. There is no Company entity.

**An employee is a person, employment is a period.** The employee record stays forever. Each time someone works for the company they have an employment period: a start date, an optional end date and a history of hourly rates. Joining creates the employee and the first period, leaving sets the end date, and re-joining adds a new period to the same person. Periods never overlap and are never deleted, which is how "historical employment periods must be preserved" is covered.

**Returning employees are recognised by personal code.** It is unique and can't be changed. If you try to create an employee whose personal code is already registered, you get a 409 with a link to the existing employee, which is the hint to use re-join instead. The code is checked for the Latvian format only (11 digits, hyphen optional), without the checksum.

**Email** is required and unique, case-insensitively.

**"Active" is not stored.** Someone is employed on a date if one of their periods covers that date. Start and end dates may be in the future; the person simply isn't employed outside the period.

**Leaving.** The end date is the last working day. It can't be before the start date, and it can't be before the last day the employee already reported time for. A leave can be undone (the end date cleared) on the latest period, for the case where it was entered by mistake or the person stays after all.

**Hourly rate belongs to the employment period**, with a date it takes effect from. A raise adds a new rate to the period. I didn't want a raise to look like leaving and re-joining.

**Time entries** are a work date plus a from-time and a to-time, in whole minutes, in company local time. I didn't deal with time zones. An entry can't cross midnight, so a night shift is two entries. Breaks aren't modelled; an unpaid break is just the gap between two entries.

**Salary** is gross only: minutes worked times the rate valid on that day. No taxes, overtime or holiday pay. It is calculated per calendar month, for everybody at once, and only after the month has ended. A single currency, amounts with two decimals.

**Rounding.** The calculation has one line per employee, employment period and rate. Each line is rounded once to two decimals (half away from zero), and totals are sums of lines. Rounding per entry would have added up to different cents.

**A calculated month is closed.** Its time entries can't be added, changed or deleted, and a new hourly rate can't take effect on or before the last day of that month. If something has to be corrected, you revoke the calculation, fix the entries and calculate again. The revoked calculation is kept and can still be read.

**No authentication or authorisation**, as the brief says.

### What counts as inconsistent time reporting

This was the vaguest requirement. A time entry is refused if:

1. the work date is outside the employee's employment periods,
2. the work date is in the future,
3. it overlaps another entry of the same employee on the same day (touching is fine: 09:00–12:00 and 12:00–13:00 are both accepted),
4. it would take the day's total above the maximum, which is `TimeReporting:MaxHoursPerDay` in `appsettings.json` and 12 hours by default,
5. its month has already been calculated.

The same checks run when an entry is changed (compared against the other entries of that day), and the last one also stops deletes.

## Architecture

There are four projects, and the references only point inwards:

```
Api ──────────► Application ──► Domain
 │                                ▲
 └─(startup)──► Infrastructure ───┘
```

- **Domain** – aggregates, value objects, domain services, repository interfaces and exceptions. No references to EF Core or ASP.NET Core.
- **Application** – one handler per use case. Each takes a command or a query, loads what it needs, lets the domain decide and saves.
- **Infrastructure** – EF Core, the SQLite mappings, repositories and migrations.
- **Api** – controllers, request and response records, mappers, links, error handling and OpenAPI.

The Api project references Infrastructure only so that `Program.cs` can register it.

### Domain model

There are three aggregates, and they refer to each other only by id:

- **Employee** holds the personal data and the employment periods, each period with its rate history. Join, leave, undo leave, re-join, change rate, update details and report time all go through it.
- **TimeEntry** is the employee id, the work date and the time range. The minutes are calculated from the range.
- **SalaryCalculation** is a month, a status (Finalized or Revoked), timestamps and the lines.

Time entries are their own aggregate because they keep growing for as long as the person works here, and I didn't want to load all of them every time an employee is touched. A new entry is still created by the Employee, though, so the "is this person employed on that day" check stays inside the Employee.

Some rules need data from more than one aggregate, so they sit in two domain services that read through the repository interfaces. `TimeReportService` handles overlap, the daily limit and the month lock. `EmploymentService` makes sure a leave isn't before the last reported day and a rate change doesn't reach into a calculated month.

Value objects check their own format, so an invalid `PersonalCode`, `Email`, `HourlyRate`, `TimeRange`, `Money` or `YearMonth` simply can't exist.

The salary preview and the real calculation both use the same `SalaryCalculator`, so they can't give different numbers.

## Design decisions

Some of these are covered above already; here is the rest, with the reasoning.

**DDD-style domain model.** The business rules live in the domain classes, which means I can unit test them without a database. Controllers and handlers don't contain rules; they call the domain and translate the result.

**Commands, queries and handlers, but no MediatR.** Every use case is one small class, and a controller action takes the handler it needs with `[FromServices]`. A mediator would add a dispatcher and a pipeline, and this service has nothing that needs a pipeline yet.

**The salary calculation is stored as a document.** Something has to remember that a month was paid, otherwise there is nothing to refuse later changes against. The lines copy the rate and minutes, so the document stays correct even if data changes afterwards. Revoking only changes the status, nothing is deleted.

**The rate rule is a bit stricter than it might first seem.** A rate applies from its effective date onwards, so a new rate starting in an earlier open month would also change the pay of a later month that is already calculated. That's why the effective date has to be after the last calculated month, not just outside of it.

**An employee only sees their own salary lines.** `GET /employees/{employeeId}/salary-calculations` returns only that employee's part of each calculation, so it doesn't show what colleagues earned.

**GUID ids (version 7), created in the domain.** An entity has its id before it's saved, which keeps the tests simple. Version 7 ids are ordered by time, which is nicer for indexes.

**Ids come from the URL, everything else from the body.** So the path and the body can never disagree about which employee is meant.

**No period id in the leave, undo-leave and rate-change routes.** An employee has at most one open period, so the id wouldn't tell the server anything new. The list of periods still shows every period with its id.

**One clock reading per request.** "Today" is fixed when the request arrives, so every rule in that request sees the same date. In tests, the clock is replaced.

**SQLite with EF Core.** Persistence was optional, but I wanted a real database with unique indexes, foreign keys and transactions, and SQLite needs no installation. The uniqueness of personal code and email, and "only one finalized calculation per month", are checked in code (for a clear error message) and also by unique indexes (for two requests arriving at the same time). The checks that read other rows, like overlap and the daily limit, run in the same transaction as the write.

**Code-first OpenAPI.** The document is generated from the controllers, and the build writes it to `openapi.json`. Swagger UI is on in every environment so it's easy to review; in production I'd switch it off.

**400 vs 409.** A 400 means the request can never be valid as sent (a missing field, a bad format, a to-time before the from-time). A 409 means the request is fine, but the current state doesn't allow it, and the same request could work at another time. I used 400 instead of 422 because it's what ASP.NET Core does by default.

**One exception class per rule.** Tests can check exactly which rule fired, and one exception handler turns any domain exception into a 409.

## API

Everything is under `/api/v1`. Paths are kebab-case, JSON is camelCase. The operation names below are also the `operationId`s in [openapi.json](openapi.json).

| Operation | Method and path |
| --- | --- |
| `listEmployees` | GET `/employees?page=&pageSize=` |
| `createEmployee` | POST `/employees` |
| `getEmployee` | GET `/employees/{employeeId}` |
| `updateEmployee` | PUT `/employees/{employeeId}` |
| `listEmploymentPeriods` | GET `/employees/{employeeId}/employment-periods` |
| `rejoinEmployee` | POST `/employees/{employeeId}/employment-periods` |
| `leaveEmployee` | POST `/employees/{employeeId}/termination` |
| `undoLeave` | DELETE `/employees/{employeeId}/termination` |
| `changeRate` | POST `/employees/{employeeId}/hourly-rate` |
| `listTimeEntries` | GET `/employees/{employeeId}/time-entries` |
| `reportTime` | POST `/employees/{employeeId}/time-entries` |
| `getTimeEntry` | GET `/employees/{employeeId}/time-entries/{timeEntryId}` |
| `updateTimeEntry` | PUT `/employees/{employeeId}/time-entries/{timeEntryId}` |
| `deleteTimeEntry` | DELETE `/employees/{employeeId}/time-entries/{timeEntryId}` |
| `previewSalary` | GET `/employees/{employeeId}/salary-preview?year=&month=` |
| `listEmployeeSalaryCalculations` | GET `/employees/{employeeId}/salary-calculations` |
| `listSalaryCalculations` | GET `/salary-calculations` |
| `calculateSalary` | POST `/salary-calculations` |
| `getSalaryCalculation` | GET `/salary-calculations/{salaryCalculationId}` |
| `revokeSalaryCalculation` | POST `/salary-calculations/{salaryCalculationId}/revocation` |

Lists come back wrapped in an object, `{ "items": [ ... ] }`, so I can add paging or links later without breaking anyone.

The version is in the URL. A breaking change would go to `/api/v2`; adding things wouldn't.

### Paging

Only `listEmployees` is paged, with `?page=1&pageSize=20` (pages start at 1, page size is at most 100). The response has `items`, `page`, `pageSize`, `totalCount`, `totalPages`, and links to `self` and, where they exist, `next` and `previous`. The other lists belong to a single employee and are short, so they return everything.

### Links

Employees, time entries and salary calculations come with a `_links` object. Each link is named after an operation and has the address and the HTTP method:

```json
{
  "id": "0193...",
  "firstName": "Anna",
  "isCurrentlyEmployed": true,
  "_links": {
    "self": { "href": "https://localhost:7204/api/v1/employees/0193...", "method": "GET" },
    "leaveEmployee": { "href": "https://localhost:7204/api/v1/employees/0193.../termination", "method": "POST" },
    "reportTime": { "href": "https://localhost:7204/api/v1/employees/0193.../time-entries", "method": "POST" }
  }
}
```

The idea is that a link is only there while the operation would succeed, so the client can see what's possible next without knowing the rules:

- An employee always has `self`, `updateEmployee`, `listEmploymentPeriods`, `listTimeEntries`, `previewSalary` and `listEmployeeSalaryCalculations`.
- While the employee has an open period, there are also `leaveEmployee` and `changeRate`. Without one, there are `undoLeave` and `rejoinEmployee` instead.
- `reportTime` is there when the employee is employed today.
- A time entry has `self`, `updateTimeEntry` and `deleteTimeEntry`.
- A salary calculation has `self`, plus `revokeSalaryCalculation` while it is finalized.

Because the link name is the `operationId`, you can find the request body for a link in the OpenAPI document. The addresses are built from the controller routes, and each link condition uses the same domain check as the operation itself, so a link and a refusal can't contradict each other.

### Errors

All errors are [RFC 9457 Problem Details](https://www.rfc-editor.org/rfc/rfc9457) (`application/problem+json`). I added a `code` field that a client can switch on, and every error carries the `traceId` of the request so it can be found in the logs.

```json
{
  "type": "urn:employee-service:problem:time-entry-overlap",
  "title": "Time entry overlap",
  "status": 409,
  "detail": "The time entry overlaps another entry on that day (11:00 to 13:00).",
  "instance": "/api/v1/employees/0193.../time-entries",
  "traceId": "00-45878574c4ed2be75f73c9c1172200d7-dcedb7b2ece40658-00",
  "code": "time-entry-overlap"
}
```

- **400** – the request is invalid as sent: missing fields, wrong format, a to-time not after the from-time, a month outside 1–12. Code `validation`, with an `errors` object for field problems.
- **404** – the resource doesn't exist, or it belongs to a different employee than the one in the URL. Code `not-found`.
- **409** – the request is valid, but the current state refuses it. Codes below.
- **500** – something unexpected; no internal details are returned.

| Code (409) | When |
| --- | --- |
| `personal-code-already-registered` | An employee with this personal code already exists. The response has an `existingEmployee` link. |
| `email-already-registered` | Another employee already uses this email. |
| `employee-already-employed` | Re-join while the employee still has an open period. |
| `employee-not-employed` | Leave or rate change without an open period, or time reported on a day outside every period. |
| `employment-period-overlap` | The new period would start on or before the end of the previous one. |
| `invalid-employment-end-date` | The end date is before the start date, or before the last day with reported time. |
| `leave-cannot-be-undone` | The latest period has no end date, so there's nothing to undo. |
| `invalid-rate-effective-date` | The date isn't after the latest rate or after the last calculated month, or the period has already ended. |
| `time-entry-in-future` | The work date is after today. |
| `time-entry-overlap` | The entry overlaps another entry on the same day. |
| `time-entry-daily-limit-exceeded` | The day's total would go over the maximum. |
| `month-finalized` | The month is calculated, so its entries can't be added, changed or deleted. |
| `salary-calculation-can-be-done-only-on-ended-month` | The month hasn't ended yet. |
| `salary-calculation-already-exists` | The month already has a finalized calculation. |
| `salary-calculation-has-already-been-revoked` | The calculation is already revoked. |

## What I left out

I kept the scope to what the brief asks for. Things I deliberately didn't build:

- tax, overtime, holiday and night-time coefficients,
- several companies or company-level settings,
- several currencies,
- contract details such as agreement number or position,
- a history of who changed which time entry,
- adjustments in the next month instead of revoking a paid one,
- fixing or removing an employment period or a rate that was entered by mistake (it would be safe as long as no time entries or finalized salary depend on it),
- authentication and authorisation.

## What I would do next

- Filtering and sorting on the employee list, and paging on time entries, since that list grows for years.
- Hide the update and delete links of a time entry while its month is calculated. Right now they're always there; it costs one more query per entry.
- A date range for the salary preview, not only a calendar month.
- Authentication, and Swagger UI only in development.
- An audit trail for time entry changes.
- Corrections posted to the following month instead of revoke-and-recalculate.
- A proper database server. On SQL Server I'd use a sequential `bigint` as the clustered key and keep the GUID as the public id, because SQL Server doesn't sort GUIDs the way version 7 expects. I'd also look again at the isolation level of the overlap and daily-limit checks.
- Separate read models for the queries. Commands and queries are already separate classes, but both still load full aggregates; the lists could read flat projections straight from the database.
