# Employee Service

A REST service for the employee lifecycle (join, leave, re-join), time reporting and salary calculation of a single company. Built with ASP.NET Core on .NET 10 as a home assignment.

The requirements were intentionally ambiguous. This README states how each ambiguity was resolved and why the solution is built the way it is.

## Running the solution

Prerequisite: the .NET 10 SDK. Nothing else needs to be installed; 

Clone repository to any folder and run this command to launch application.

```
dotnet run --project src/EmployeeService.Api --launch-profile https
```

| What | Address |
| --- | --- |
| Swagger UI, to explore and call the API | `https://localhost:7204/swagger` |
| OpenAPI definition, live | `https://localhost:7204/openapi/v1.json` |
| OpenAPI definition, committed copy | [openapi.json](openapi.json) (generated at the build time) |
| API base path | `https://localhost:7204/api/v1` |

The service uses the ASP.NET Core development certificate for HTTPS. If the browser warns about the certificate, either trust it once with `dotnet dev-certs https --trust`, or start the service on plain HTTP with `--launch-profile http` in place of `--launch-profile https` and open `http://localhost:5074/swagger`. With the `https` profile, requests to port 5074 are redirected to HTTPS.

## Database

SQLite the database is used as a persistence layer.

The database file is `src/EmployeeService.Api/employee-service.db`. It is created automatically on the first start. To start with an empty database, stop the service and delete it together with the two files next to it that end in `-shm` and `-wal`.

## Postman

Although Swagger UI contains full documentation with examples, it is more practical to test application using Postman or similar tools that allow to import OpenAPI specification. You can import OpenAPI specification into Postman Collections by pointing to URL <https://localhost:7204/openapi/v1.json>

Start with creating a new employee, for example:

POST <https://localhost:7204>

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

In the response "Location" header you will get a link to a newly created employee resource along with fully formatted body of EmployeeResource. Each resource contains HAL-friendly navigation links that can be used to examine all possible actions on that resource according to it's current state. GET actions are "clickable" straight away, but POST and PUT actions will require Body to be included (use examples from Swagger page).

### Running the tests

```
dotnet test
```

- `EmployeeService.Domain.Tests` holds unit tests of the business rules. They need no database.
- `EmployeeService.Api.Tests` holds integration tests. They start the real application in memory and call it over HTTP, against an in-memory SQLite database and a clock the tests control.

### A first walk through the API

1. `POST /api/v1/employees` to join an employee with a start date in the past and an hourly rate. The response contains the employee's `id`. `GET /api/v1/employees` lists everyone.
2. `POST /api/v1/employees/{employeeId}/time-entries` with `workDate`, `fromTime` and `toTime` to report worked time on a day of last month. Times are written as hours and minutes, for example `09:00`.
3. `GET /api/v1/employees/{employeeId}/salary-preview?year=2026&month=10` to see the salary for that month without closing it.
4. `POST /api/v1/salary-calculations` with `year` and `month` to calculate that month for all employees and lock it.
5. Try to report time in the locked month: the service answers 409 with code `month-finalized`.
6. `POST /api/v1/salary-calculations/{salaryCalculationId}/revocation` to revoke the calculation. The month is open again.

## Assumptions

Each ambiguity in the brief is resolved by one explicit assumption.

| Topic | Assumption |
| --- | --- |
| Company | One implicit company. There is no Company entity or resource. |
| Person and employment | An employee record is permanent. Employment is a separate period with a start date, an optional end date and a rate history. |
| Join, leave, re-join | Join creates the employee with a first period. Leave sets the period's end date. Re-join adds a new period to the same employee. Periods never overlap and are never deleted. |
| Returning employee | Recognised by personal code, which is unique and cannot be changed. Joining with a registered personal code is refused, and the refusal links to the existing employee. |
| Personal code | Latvian format: 11 digits, hyphen optional. Format check only, no checksum. |
| Email | Required and unique, compared without regard to letter case. |
| Active employee | Derived, not stored: the employee has a period covering the given date. |
| Future dates | A start or end date may be in the future. The employee counts as employed only inside the period. |
| Leaving | The end date is the last day of employment. It cannot be before the start date or before the last day the employee reported time for. |
| Undoing a leave | Possible on the employee's latest period, by clearing the end date. |
| Hourly rate | Belongs to the employment period, which keeps a rate history with effective-from dates. A raise adds a rate; it does not create a new period. |
| Time entry | A work date with a from-time and a to-time in company local time, in whole minutes. No time zones. |
| Entry across midnight | Not allowed. A night shift is reported as two entries. |
| Breaks | Not modelled. An unpaid break is the gap between two entries. |
| Inconsistent time reporting | Prevented by five rules, listed below. |
| Salary | Gross only: reported time multiplied by the rate in force on the day. No tax, overtime or holiday coefficients. |
| Salary period | A calendar month, calculated for the whole company at once, after the month has ended. |
| Rounding | One salary line per employee, employment period and rate. Each line is rounded once to 2 places, half away from zero; totals are sums of lines. |
| Finalized month | Its time entries cannot be added, changed or deleted, and a new hourly rate cannot take effect on or before its last day. |
| Corrections after calculation | Revoke the calculation, correct the entries, calculate again. The revoked calculation stays readable. |
| Currency | A single currency; amounts are decimals with 2 places. |
| Security | No authentication or authorisation, as the brief states. |

### What "inconsistent time reporting" means here

A time entry is refused when any of these holds:

1. Its work date is outside the employee's employment periods.
2. Its work date is in the future.
3. It overlaps another entry of the same employee on the same day. Entries may share a start or end minute.
4. It takes the day's total above the configured maximum (`TimeReporting:MaxHoursPerDay` in `appsettings.json`, default 12).
5. Its month already has a finalized salary calculation.

The same checks apply when an entry is changed, compared against the employee's other entries of that day. Rule 5 also applies when an entry is deleted.

## Architecture

The solution has four projects whose references all point inward to the Domain, plus two test projects.

```mermaid
flowchart TD
    Api["Api<br/>Controllers, requests and resources, error handling"]
    Infrastructure["Infrastructure<br/>EF Core, SQLite, repositories"]
    Application["Application<br/>Commands, queries and their handlers"]
    Domain["Domain<br/>Aggregates, rules, repository interfaces"]
    Api -->|calls| Application
    Api -->|registers at startup| Infrastructure
    Infrastructure -->|implements repositories of| Domain
    Application --> Domain
```

| Project | Responsibility |
| --- | --- |
| `EmployeeService.Domain` | Aggregates, value objects, domain services, repository interfaces, domain exceptions. References no other project and no framework package. |
| `EmployeeService.Application` | One handler per use case, with a command or a query as its input: load, let the domain decide, save. |
| `EmployeeService.Infrastructure` | EF Core context and mappings, repository implementations, migrations. |
| `EmployeeService.Api` | Controllers, request and resource records, mappers, links, error handling, OpenAPI. |

The Api project references Infrastructure only to register it at startup. Controllers never use it directly.

### Domain model

Three aggregates refer to each other by id only.

| Aggregate | Contains | Behaviour |
| --- | --- | --- |
| Employee | Personal data and its employment periods, each with a rate history | Join, leave, undo leave, re-join, change rate, update details, report time |
| TimeEntry | Employee id, work date, time range | Update; the duration in minutes is derived |
| SalaryCalculation | Month, status (Finalized or Revoked), timestamps and its lines | Finalize, revoke; the total is derived |

- **Time entries are a separate aggregate** because they grow without bound. An entry is still created through the Employee, so the employment check stays inside the Employee aggregate.
- **Rules that need more than one aggregate** live in two domain services, which read through repository interfaces: `TimeReportService` (overlap, daily limit, month lock) and `EmploymentService` (leave not before the last reported day, rate change not into a finalized month).
- **Value objects guard their own shape:** `PersonalCode`, `Email`, `HourlyRate`, `TimeRange`, `Money`, `YearMonth`. An invalid one cannot be constructed.
- **The salary preview and the monthly calculation use the same `SalaryCalculator`,** so they can never disagree.

## Design decisions

| Decision | Reason |
| --- | --- |
| Tactical domain-driven design | The business rules live in the model, where they can be unit tested without a database or web server. |
| "Active" is derived from the periods | A stored flag would be a second source of truth and would need a background job to flip on a future end date. |
| Rate history inside the employment period | A period means joined-to-left. Creating a new period for a raise would make a raise look like leaving and re-joining. |
| Time entries as work date plus from and to | It makes the overlap rule possible, which is the strongest guard against inconsistent reporting. |
| Durations as whole minutes | Integers avoid rounding drift. |
| Salary calculation as a stored, immutable document | Something must record that a month was paid, so that later changes can be refused. Lines copy the rate and minutes, so the document stays correct whatever changes later. |
| Revoke marks the document, it does not delete it | History is preserved, in the spirit of the brief. |
| A rate cannot take effect on or before the last finalized day | A rate applies from its effective date onwards, so a date in an earlier, open month would still change the pay of a finalized one. |
| An employee's view of salary calculations shows only that employee's lines | `GET /employees/{employeeId}/salary-calculations` must not reveal what colleagues were paid. |
| Ids are GUIDs created in the domain (version 7) | An entity has its identity before it is saved, and tests need no database. Version 7 ids are time-ordered. |
| Ids come from the URL, state from the body | Each value has one source per request, so a path and a body can never disagree. |
| No period id in the leave, undo-leave and rate-change paths | An employee has at most one open period, so the id would carry no information. The period list still exposes every period with its id. |
| One clock reading per request | "Today" is fixed when the request arrives, so every rule in one request sees the same date. Tests replace the clock. |
| Web API controllers | Explicit grouping per resource. |
| EF Core with SQLite | A real relational database with unique indexes, foreign keys and transactions, and nothing to install. The EF Core InMemory provider enforces none of these, so it was not used, also not in tests. |
| Unique indexes behind the application checks | Personal code, email and "one finalized calculation per month" are checked in code for a clear answer, and by the database for the case of two simultaneous requests. |
| Code-first OpenAPI | Idiomatic in .NET. The definition is generated from the code at build time and a copy is committed. |
| Swagger UI in every environment | A reviewer can use it however the service is started. A production system would restrict it. |
| 400 for invalid input, 409 for refusals by state | A 400 means the request can never be valid as sent; a 409 means it is valid but the current state refuses it. 400 is the ASP.NET Core default for invalid input, so it is used instead of 422. |
| A specific exception class per rule | Tests assert the exact rule that fired, and one exception handler maps them all to HTTP 409. |
| Commands, queries and handlers, without a mediator library | Each use case is one small class with a command or a query as its input, and a controller action asks for the handler it needs. A mediator such as MediatR would add a dispatcher and a pipeline for cross-cutting concerns, which this service does not need yet. |

## API overview

All routes start with `/api/v1`. URL paths use kebab-case; JSON properties and operation names use camelCase. Every operation is described in Swagger UI and in [openapi.json](openapi.json), where the operation name is the `operationId`.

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

Lists are returned inside an object, `{ "items": [ ... ] }`, so that paging data and links can be added without breaking clients.

### Paging

`listEmployees` is paged: `?page=1&pageSize=20`, with page numbers from 1 and a page size of at most 100. The response holds `items`, `page`, `pageSize`, `totalCount` and `totalPages`, and a `_links` object with `self` and, when they exist, `next` and `previous`. Each link has an `href` and a `method`, so a client can walk the list without building URLs. The other lists are short by nature (one employee's periods, entries or calculations) and return everything.

### Links

Employees, time entries and salary calculations carry a `_links` object. Each link is named after an operation and has an `href` and the HTTP `method` to use, so a client can move through the API without building URLs.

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

A link is present only while its operation can succeed, so the response tells the client what it can do next:

| Resource | Link | Present when |
| --- | --- | --- |
| Employee | `self`, `updateEmployee`, `listEmploymentPeriods`, `listTimeEntries`, `previewSalary`, `listEmployeeSalaryCalculations` | Always |
| Employee | `leaveEmployee`, `changeRate` | The employee has an open employment period |
| Employee | `undoLeave`, `rejoinEmployee` | The employee has no open employment period |
| Employee | `reportTime` | The employee is employed today |
| Time entry | `self`, `updateTimeEntry`, `deleteTimeEntry` | Always |
| Salary calculation | `self` | Always |
| Salary calculation | `revokeSalaryCalculation` | The calculation is finalized |
| Page of employees | `self`, `next`, `previous` | The page exists |

- **The link name is the OpenAPI `operationId`,** so a client finds the request body of a link by looking up that operation.
- **Links are generated from the controller routes.** The address comes from the route template and the method from the action, so neither is written twice.
- **Each condition asks the domain the same question the operation asks,** so a link and a refusal cannot disagree.

### Versioning

The version is in the URL. A breaking change would get `/api/v2`; additive changes would not.

### Errors

Every error is an [RFC 9457 Problem Details](https://www.rfc-editor.org/rfc/rfc9457) response with media type `application/problem+json` and an added `code` field for programs to act on.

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

| Status | Used for |
| --- | --- |
| 400 | The request can never be valid as sent: missing fields, bad formats, a to-time not later than the from-time, a month outside 1 to 12. Code `validation`; field-level problems add an `errors` object. |
| 404 | The resource does not exist, or belongs to another employee than the one in the URL. Code `not-found`. |
| 409 | The request is valid in itself, but the current state refuses it, for example re-joining an employee who is still employed. The same request could succeed at another moment. |
| 500 | Unexpected failure, with no internal detail exposed. |

Every error also carries a `traceId`, the id of the request, for finding it in logs and traces.

| Code (409) | Meaning |
| --- | --- |
| `personal-code-already-registered` | An employee with this personal code exists; the response links to it |
| `email-already-registered` | Another employee already has this email |
| `employee-already-employed` | Re-join while a period is open |
| `employee-not-employed` | Leave or rate change with no open period, or time reported on a day outside any period |
| `employment-period-overlap` | A new period would start on or before the end of the previous one |
| `invalid-employment-end-date` | End date before the start date, or before the last day time was reported for |
| `leave-cannot-be-undone` | The employee's latest period has no end date, so there is no leave to undo |
| `invalid-rate-effective-date` | Rate date not after the latest rate, or not after the last finalized month, or the period has an end date |
| `time-entry-in-future` | The work date is later than today |
| `time-entry-overlap` | The entry overlaps another entry that day |
| `time-entry-daily-limit-exceeded` | The day's total would be above the configured maximum |
| `month-finalized` | Time entries of a finalized month cannot be added, changed or deleted |
| `salary-calculation-can-be-done-only-on-ended-month` | The month to calculate has not ended |
| `salary-calculation-already-exists` | The month already has a finalized calculation |
| `salary-calculation-has-already-been-revoked` | The calculation is already revoked |

## Out of scope

| Left out | A real system would |
| --- | --- |
| Tax, overtime, holiday and out-of-hours coefficients | Apply pay rules per country and contract |
| Multiple companies, company-level settings | Add a Company aggregate |
| Multiple currencies | Carry a currency on rates and amounts |
| Audit trail of time entry changes | Keep a change history |
| Adjustment postings | Correct a paid month in the next period instead of revoking |
| Authentication and authorisation | Protect every operation |
| Contract details such as agreement number and position | Store them on the employment period |
| Correcting or removing an employment period or an hourly rate entered by mistake | Allow it while no time entry or finalized salary depends on the period or the rate |

## What I would do next

- **Filtering and sorting on the employee list,** and paging on the time entry list, which grows over the years.
- **Finer link conditions.** The update and delete links of a time entry are always present; they could disappear while the entry's month is finalized, at the cost of one more query.
- **A date range for the salary preview,** next to the calendar month.
- **Authentication,** and Swagger UI restricted outside development.
- **A record of who changed time entries and when.**
- **Adjustment postings** in the following month, in place of revoke-and-recalculate.
- **A server database.** On SQL Server I would cluster on a sequential key and keep the GUID as the public identifier, and review the transaction isolation of the overlap and daily-limit checks.
- **A read model for the queries.** Commands and queries are separate types, but both still load the same aggregates. The list queries could read flat projections straight from the database.
