# Employee Service

A REST service for the employee lifecycle (join, leave, re-join), time reporting and salary calculation of a single company. Built with ASP.NET Core on .NET 10 as a home assignment.

The requirements were intentionally ambiguous. This README states how each ambiguity was resolved and why the solution is built the way it is.

<!-- TODO before submitting: remove every TODO comment in this file. -->

## Running the solution

Prerequisite: the .NET 10 SDK. Nothing else needs to be installed; the database is a SQLite file created on first start.

```
dotnet run --project src/EmployeeService.Api --launch-profile https
```

| What | Address |
| --- | --- |
| Swagger UI, to explore and call the API | `https://localhost:7204/swagger` |
| OpenAPI definition, live | `https://localhost:7204/openapi/v1.json` |
| OpenAPI definition, committed copy | [openapi.json](openapi.json) |
| API base path | `https://localhost:7204/api/v1` |

To start with an empty database, stop the service and delete the SQLite file <!-- TODO: file name and location -->.

### Running the tests

```
dotnet test
```

- `EmployeeService.Domain.Tests` holds unit tests, at least one per business rule.
- `EmployeeService.Api.Tests` holds integration tests that call the HTTP API against an in-memory SQLite database.

### A first walk through the API

<!-- TODO: verify each step against the running service and adjust the example values. -->

1. `POST /api/v1/employees` to join an employee with a start date and hourly rate.
2. Follow the `reportTime` link in the response to report worked time.
3. `GET /api/v1/employees/{id}/salary-preview?year=2026&month=10` to see the salary for a month without closing it.
4. `POST /api/v1/salary-calculations` with a year and month to calculate and lock that month.
5. Try to report time in the locked month: the service answers 409 with code `month-finalised`.

## Assumptions

Each ambiguity in the brief is resolved by one explicit assumption.

| Topic | Assumption |
| --- | --- |
| Company | One implicit company. There is no Company entity or resource. |
| Person and employment | An employee record is permanent. Employment is a separate period with a start date, an optional end date and a rate history. |
| Join, leave, re-join | Join creates the employee with a first period. Leave sets the period's end date. Re-join adds a new period to the same employee. Periods never overlap and are never deleted. |
| Returning employee | Recognised by personal code, which is unique and cannot be changed. |
| Personal code | Latvian format: 11 digits, hyphen optional. Format check only, no checksum. |
| Email | Required and unique, compared without regard to letter case. |
| Active employee | Derived, not stored: the employee has a period covering the given date. |
| Future dates | A start or end date may be in the future. The employee counts as employed only inside the period. |
| Undoing a leave | Possible on the employee's latest period, by clearing the end date. |
| Hourly rate | Belongs to the employment period, which keeps a rate history with effective-from dates. A raise adds a rate; it does not create a new period. |
| Time entry | A date with a from-time and a to-time in company local time, in whole minutes. No time zones. |
| Entry across midnight | Not allowed. A night shift is reported as two entries. |
| Breaks | Not modelled. An unpaid break is the gap between two entries. |
| Inconsistent time reporting | Prevented by five rules, listed below. |
| Salary | Gross only: reported time multiplied by the rate in force on the day. No tax, overtime or holiday coefficients. |
| Salary period | A calendar month, calculated for the whole company at once, after the month has ended. |
| Corrections after calculation | Revoke the calculation, correct the entries, calculate again. |
| Currency | A single currency; amounts are decimals with 2 places. |
| Security | No authentication or authorisation, as the brief states. |

### What "inconsistent time reporting" means here

A time entry is refused when any of these holds:

1. Its date is outside the employee's employment periods.
2. Its date is in the future.
3. It overlaps another entry of the same employee on the same day.
4. It takes the day's total above the configured maximum (`TimeReporting:MaxHoursPerDay`, default 12).
5. Its month already has a finalised salary calculation.

The same checks apply when an entry is changed, and rule 5 also applies when one is deleted. The checks and the write run in one database transaction, so two simultaneous requests cannot both pass.

## Architecture

The solution has four projects whose references all point inward to the Domain, plus two test projects.

```mermaid
flowchart TD
    Api["Api<br/>Controllers, response models, links"]
    Infrastructure["Infrastructure<br/>EF Core, SQLite, repositories"]
    Application["Application<br/>Use cases, transactions, paging"]
    Domain["Domain<br/>Aggregates, rules, domain exceptions"]
    Api -->|calls| Application
    Api -->|registers at startup| Infrastructure
    Infrastructure -->|implements| Application
    Application --> Domain
```

| Project | Responsibility |
| --- | --- |
| `EmployeeService.Domain` | Aggregates, value objects, domain services, repository interfaces, domain exceptions. References nothing. |
| `EmployeeService.Application` | One application service per aggregate, with one method per operation; transaction boundaries, paging and sorting inputs. |
| `EmployeeService.Infrastructure` | EF Core context and mappings, repository implementations, migrations. |
| `EmployeeService.Api` | Controllers, request and response models, mappers, link service, error handling, OpenAPI. |

The Api project references Infrastructure only to register it at startup. Controllers never use it directly.

### Domain model

Three aggregates refer to each other by id only.

| Aggregate | Contains | Behaviour |
| --- | --- | --- |
| Employee | Personal data and its employment periods, each with a rate history | Join, leave, undo leave, re-join, change rate, update details, report time |
| TimeEntry | Employee id, date, from, to | Update; the duration in minutes is derived |
| SalaryCalculation | Month, status (Finalised or Revoked) and its lines | Calculate, revoke; the total is derived |

Time entries are a separate aggregate because they grow without bound. An entry is still created through the Employee, so the employment check stays inside the Employee aggregate. Rules that need more than one aggregate (overlap, daily limit, month lock) live in domain services that read through repository interfaces.

The salary preview and the monthly calculation use the same `SalaryCalculator`, so they can never disagree.

## Design decisions

| Decision | Reason |
| --- | --- |
| Tactical domain-driven design | The business rules live in the model, where they can be unit tested without a database or web server. |
| "Active" is derived from the periods | A stored flag would be a second source of truth and would need a background job to flip on a future end date. |
| Rate history inside the employment period | A period means joined-to-left. Creating a new period for a raise would make a raise look like leaving and re-joining. |
| Time entries as date plus from and to | It makes the overlap rule possible, which is the strongest guard against inconsistent reporting. |
| Durations stored as whole minutes | Integers avoid rounding drift, and SQLite cannot sum decimals. |
| Salary calculation as a stored, immutable document | Something must record that a month was paid, so that later time entries can be refused. Lines copy the rate and minutes, so the document stays correct whatever changes later. |
| Revoke marks the document, it does not delete it | History is preserved, in the spirit of the brief. |
| No period id in the leave, undo-leave and rate-change paths | An employee has at most one open period, so the id would carry no information. The period list still exposes every period with its id. |
| Web API controllers | Explicit grouping per resource. |
| EF Core with SQLite | A real relational database with unique indexes and transactions, and nothing to install. The EF Core InMemory provider enforces neither, so it was not used, also not in tests. |
| Code-first OpenAPI | Idiomatic in .NET. The definition is generated from the code and a copy is committed. |
| Swagger UI in every environment | A reviewer can use it however the service is started. A production system would restrict it. |
| 400 for invalid input, 409 for refusals by state | A 400 means the request can never be valid as sent; a 409 means it is valid but the current state refuses it. 400 is the ASP.NET Core default for invalid input, so it is used instead of 422. |
| A specific exception class per rule | Tests assert the exact rule that fired, and one handler maps them all to HTTP 409. |
| Not used: CQRS, MediatR, domain events | They would add machinery without improving anything at this size. |

## API overview

All routes start with `/api/v1`. URL paths use kebab-case; JSON properties and operation names use camelCase. The complete endpoint list is in Swagger UI.

| Resource group | Operations |
| --- | --- |
| Employees | `listEmployees`, `createEmployee`, `getEmployee`, `updateEmployee` |
| Employment periods | `listEmploymentPeriods`, `rejoinEmployee`, `leaveEmployee`, `undoLeave`, `changeRate` |
| Time entries | `listTimeEntries`, `reportTime`, `getTimeEntry`, `updateTimeEntry`, `deleteTimeEntry` |
| Salary | `previewSalary`, `listSalaryCalculations`, `calculateSalary`, `getSalaryCalculation`, `revokeSalaryCalculation` |

### Links

Responses carry HAL-style links in a `_links` object. Each link has an `href` and, as an extension to HAL, a `method`.

```json
{
  "id": 42,
  "firstName": "Anna",
  "_links": {
    "self": { "href": "https://localhost:7204/api/v1/employees/42", "method": "GET" },
    "leaveEmployee": { "href": "https://localhost:7204/api/v1/employees/42/termination", "method": "POST" }
  }
}
```

- An action link is present only while the action is allowed. For example, `leaveEmployee` appears only when the employee has an open period, and `updateTimeEntry` only while the entry's month is not finalised.
- The link name is also the OpenAPI `operationId`, so a client finds the request body of a link by looking up that operation.
- Links are generated from the controller routes, not hard-coded.

### Paging, filtering and sorting

- Paging: `?page=1&pageSize=20`, maximum page size 100. The response has `items`, `page`, `pageSize`, `totalCount` and `self`, `next` and `previous` links that keep the current filters and sort.
- Filtering: explicit named parameters per list, for example `employedFrom`, `employedTo` and `name` on employees.
- Sorting: `?sort=lastName:asc,firstName:desc`. An unknown field or direction returns 400 with the allowed values.

### Versioning

The version is in the URL. A breaking change would get `/api/v2`; additive changes would not. Header versioning was rejected because links would no longer be followable on their own.

### Errors

Every error is an [RFC 9457 Problem Details](https://www.rfc-editor.org/rfc/rfc9457) response with an added `code` field for programs to act on.

```json
{
  "type": "urn:employee-service:problem:time-entry-overlap",
  "title": "Time entry overlaps another entry",
  "status": 409,
  "detail": "The entry 09:00 to 12:00 on 2026-11-24 overlaps an existing entry 11:00 to 13:00.",
  "instance": "/api/v1/employees/42/time-entries",
  "code": "time-entry-overlap"
}
```

| Status | Used for |
| --- | --- |
| 400 | The request can never be valid as sent: missing fields, bad formats, a to-time not later than the from-time, an unknown sort field. Validation responses add an `errors` map per field. |
| 404 | Resource not found. |
| 409 | The request is valid in itself, but the current state refuses it, for example re-joining an employee who is still employed. The same request could succeed at another moment. |
| 500 | Unexpected failure, with no internal detail exposed. |

<!-- TODO: check each code below against the implemented exceptions. -->

| Code (409) | Meaning |
| --- | --- |
| `personal-code-already-registered` | An employee with this personal code exists; the response links to it |
| `email-already-registered` | Another employee already has this email |
| `employee-already-employed` | Re-join while a period is open |
| `employee-not-employed` | Leave with no open period, or time reported outside any period |
| `employment-period-overlap` | A new period would overlap an existing one |
| `invalid-employment-end-date` | End date before the start date or before the last time entry |
| `leave-cannot-be-undone` | The employee's latest period has no end date, so there is no leave to undo |
| `invalid-rate-effective-date` | Rate date not after the latest rate, or in a finalised month, or the period has an end date |
| `time-entry-in-future` | Entry date is later than today |
| `time-entry-overlap` | Entry overlaps another entry that day |
| `daily-limit-exceeded` | Day total above the configured maximum |
| `month-finalised` | Time entries of a finalised month cannot change |
| `month-not-ended` | The month to calculate has not ended |
| `salary-calculation-already-exists` | The month already has a finalised calculation |
| `salary-calculation-already-revoked` | The calculation is already revoked |

## Out of scope

| Left out | A real system would |
| --- | --- |
| Tax, overtime, holiday and out-of-hours coefficients | Apply pay rules per country and contract |
| Multiple companies, company-level settings | Add a Company aggregate |
| Multiple currencies | Carry a currency on rates and amounts |
| Audit trail of time entry changes | Keep a change history |
| Adjustment postings | Correct a paid month in the next period instead of revoking |
| Authentication and authorisation | Protect every operation |
| Cursor paging, a generic filter language | Add them when list sizes require it |
| Contract details such as agreement number and position | Store them on the employment period |
| Removing an employment period entered by mistake | Allow deleting a period that has no time entries |

## What I would do next

<!-- TODO: rewrite in your own words after implementation; keep it to what you would really do. -->

- Add authentication and restrict Swagger UI outside development.
- Record who changed time entries and when.
- Replace revoke-and-recalculate with adjustment postings in the following month.
- Move from SQLite to a server database and review the transaction isolation for the overlap checks.
