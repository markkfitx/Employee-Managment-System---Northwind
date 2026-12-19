# Northwind Employee Management System

A C# / .NET 10 console application that models the core of an HR system:
employees, departments and job codes, compensation and payroll, leave (time
off), timesheets, holidays and an audit trail. Company-specific rules, such as
pay cycles, overtime, leave policies, departments, job codes, salary bands and
holidays, are kept in `appsettings.json`, not in the code.

The project follows a technical specification. Its overview and domain model
(sections 1–2: value objects, entities and their relationships) are in place.
The business rules in section 3 (status transitions, approval workflows,
headcount and salary band checks, and so on) come next. There is no database or
user interface yet, and `Program.cs` runs a sample scenario end to end.

---

## Running it

Requires the [.NET 10 SDK](https://dotnet.microsoft.com/download).

```bash
dotnet build
dotnet run
```

`Program.cs` loads the settings, builds the catalogs, hires a sample employee,
adds their leave balances and prints their details and a sample leave request:

```
=== Employee created ===
Employee no.:  NW-000001
Full name:     Janie Doe
Phone:         +15195550142
Status:        Pending
Hire date:     1/8/2027
Department:    Engineering (ENG)
Job:           Software Engineer I (SWE1)
Compensation:  Salaried: 80,000.00 USD/yr, paid Weekly
Emergency:     Sarah Doe (Spouse), phone: +16025550199
=== Leave Balances===
  Vacation 2026: 113.0773 hours available (Accrued: 113.0773, Carried over: 0, Used: 0, Pending: 0)
  Sick 2026: 40 hours available (Accrued: 40, Carried over: 0, Used: 0, Pending: 0)
  Personal 2026: 16 hours available (Accrued: 16, Carried over: 0, Used: 0, Pending: 0)

Leave request: Vacation 12/21/2026 - 12/24/2026, status: Draft
Status: Submitted
```

The sample adds two emergency contacts and removes one by name, so only Sarah
is listed. It then creates a leave request, which starts as `Draft`, and
submits it.

The leave balances depend on the hire date, today's date and whether
`CreateLeaveBalances` is called with front-loading on or off (see
[Leave](#leave-time-off)).

If `appsettings.json` contains an invalid value, the program stops at startup
with a message naming the setting, for example
`Leave:Policies[0]:Type is 'Vacaton', which is not valid.`

> `appsettings.json` is copied to the build output when you build.
> After editing it, rebuild before running.

---

## Architecture

The code is split into two layers. Each is a folder inside a single project.

| Layer | Folder | Responsibility |
|---|---|---|
| **Domain** | `Northwind.Domain/` | Business objects and their rules: `Employee`, `Department`, `Compensation`, `LeaveRequest`, `PayrollRun`, value types such as `Money` and `DateRange`. It has no dependency on configuration. |
| **Application** | `Northwind.Application/` | Loads and validates `appsettings.json`, holds the catalogs, and contains the factories and services that create and change domain objects using company settings. |
| **Entry point** | `Program.cs` | Composes everything and runs the sample scenario. |

### Design principles

- **Rules live in config, not in the code.** No company-specific value, such as a
  40-hour overtime threshold or 120 hours of vacation, is written into a domain
  class. The Application layer reads these values and passes them in.
- **Invalid objects can't be created.** Constructors check their inputs and
  throw on bad data, for example a wrong postal code, a negative salary, or a
  salary band whose maximum is below its minimum.
- **Changes go through methods.** Lists that change over time (emergency
  contacts, leave balances, payslips) are private, and callers get a read-only
  view. Adding and removing go through methods, so any rules for them live in
  one place.
- **Bad config fails at startup.** Settings are bound as plain strings and
  converted explicitly. The .NET configuration binder silently drops list items
  it can't convert, so binding them directly would let a typo like `"Vacaton"`
  disappear without an error.
- **Factories are where settings meet the domain.** `CompensationFactory`,
  `LeaveEntryFactory` and `EmployeeFactory` apply company defaults and
  configured rules before creating domain objects.
- **Reference data is stored by key.** Departments and job codes are defined once
  in catalogs. An `Employee` stores only the codes (`"ENG"`, `"SWE1"`) and looks
  up the full object in the catalog when needed.
- **Employees are referred to by employee number.** Everything that points at
  an employee (manager, department head, approver, leave balances, time
  entries, payslips, who ran a payroll, who made a change) stores an
  `EmployeeNumber`, not a `Guid`.

---

## Features

### Value objects

Immutable, checked in their constructor, and compared by value: two objects
with the same values are equal.

| Type | Holds | Rules |
|---|---|---|
| `Money` | `Amount`, `Currency` | Currency is `USD` or `CAD`. Rounded to 2 decimals (`MidpointRounding.ToEven`). Adding two amounts in different currencies throws. |
| `EmployeeNumber` | `Value`, e.g. `NW-004217` | `NW-` + 6 digits. `Parse` accepts `"NW-004217"`, `"nw-004217"` or the legacy `"4217"`. |
| `EmailAddress` | `Value` | Valid format, at most 254 characters, stored in lowercase. |
| `PhoneNumber` | `Phone`, e.g. `+15195550142` | North American numbers, stored in E.164 form. Accepts `(519) 555-0142`, `519.555.0142`, `+1 519 555 0142` and so on; all become `+15195550142`. |
| `Address` | `Line1`, `Line2`, `City`, `Region`, `PostalCode`, `Country` | Country is `US` or `CA`. US ZIP (`12345` or `12345-6789`) or Canadian postal code (stored as `A1A 1A1`). |
| `DateRange` | `Start`, `End` | Both days included; `End` can't be before `Start`. `Contains(date)`, `Overlaps(other)` and `Days` (calendar days). |
| `SalaryBand` | `Min`, `Max` (`Money`) | `Min > 0`, `Max >= Min`, same currency. `Contains(amount)` includes both ends and throws for a different currency. |

### Employees
- `Employee` inherits from `Person` (name, date of birth, work and personal
  email, phone, home address), which inherits from `Entity` (`Id`, created and
  updated timestamps in UTC, and a `RowVersion`).
- **Employee numbers** are issued by `IEmployeeNumberGenerator`, the only thing
  that knows which numbers are taken. `SequentialEmployeeNumberGenerator` hands
  out 1, 2, 3, ... in memory and is thread-safe, but restarts every run. Pass
  `lastIssued` to continue from an existing number.
- Fields: `EmploymentType` (`FullTime`, `PartTime`, `Contractor`, `Intern`),
  `EmploymentStatus` (`Pending`, `Active`, `OnLeave`, `Suspended`,
  `Terminated`), hire date, department and job code, `ManagerNumber` (null
  only for the CEO), `TerminationDate` and `TerminationReason`
  (`Resignation`, `Dismissal`, `Layoff`, `Retirement`, `ContractEnd`), and
  `IsDeleted`.
- **Compensation:** `EmployeeCompensation` is the current pay.
  `CompensationHistory` holds earlier records, which are never edited.
- **Emergency contacts:** a read-only list, changed with
  `AddEmergencyContact` and `RemoveEmergencyContact`. A contact can be removed
  by passing the contact itself, or by first and last name
  (`RemoveEmergencyContact("John", "Doe")`, ignoring upper/lower case). Removing
  by name throws if no contact matches, or if more than one does.
- **Leave balances:** a read-only list, filled with `AddLeaveBalance` after
  hiring, because each balance records the employee's number. It rejects
  another employee's balance and a second balance for the same leave type and
  year.
- The constructor rejects a missing employee number or compensation, a blank
  department or job code, an undefined employment type and an unset hire date.
  `Person` rejects blank or over-long first, last and preferred names.
- **Hiring goes through `EmployeeFactory.Hire(...)`**, which checks that:
  - the department exists,
  - the job code exists,
  - the job code is allowed in that department.

  The employee number is issued only after all three checks pass, so a failed
  hire doesn't use one up.

### Departments
- `Department` is an `Entity` with:
  - `Code`: 2–6 uppercase letters, unique
  - `Name`: 1–100 characters
  - `ParentDepartmentCode`: the department above it, or null at the top
  - `HeadEmployeeId`: the department head's employee number, or null
  - `CostCenter`: `CC-` + 4 digits, e.g. `CC-2000`. Assigned by Finance, not
    generated, and two departments may share one.
  - `IsActive`
- `DepartmentCatalog` loads them from `appsettings.json` and checks, after all
  are loaded, that every parent code exists. A parent listed later in the file
  is still found.

### Job codes (positions)
- A job code (e.g. `SWE1`, "Software Engineer I") is defined once for the whole
  company and lists the departments it can be used in (`AllowedDepartments`).
  It plays the role of the specification's *Position*.
- Each one has a `HeadCount` (at least 1), a `JobLevel` (1 = entry to
  8 = executive) and `IsManagerial`.
- **Salary bands per currency:** each job has one band per currency it hires
  in, e.g. USD 50,000–100,000 and CAD 65,000–130,000. Each country sets its own
  range from its own job market, so the CAD band isn't a converted USD band.
  `BandFor("CAD")` returns the band for employees paid in that currency, and
  throws if the job has none (so it can't be filled in that country).
- `JobCodeCatalog` checks at startup: duplicate codes, bad formats, unknown
  departments, invalid bands, and more than one band in the same currency.
- Lookups (both catalogs): `Exists(code)`, `Get(code)` (throws with the list of
  valid codes), `All`, and `JobCodeCatalog.ForDepartment(code)`.

### Holidays
- `HolidayCatalog` loads the `Holidays` list from `appsettings.json` into a
  dictionary keyed by `(Date, Country)`. Each entry is a `Holiday` with a name,
  date and country: `US`, `CA` or `Both`. A blank name is rejected.
- `appsettings.json` lists the 2027 US federal holidays and the Canadian
  federal statutory holidays (Canada Labour Code). Dates are the days off: when
  a holiday falls on a weekend, the observed weekday is listed instead, for
  example `Christmas Day (observed)`. Provincial holidays aren't included.
- Startup validation rejects:
  - the same date twice for the same country
  - a `Both` holiday on the same date as a `US` or `CA` holiday, since `Both`
    already covers both countries
- Lookups: `Exists(date, country)` and `Exists(startDate, endDate, country)`.
  Both also match `Both` holidays. `PrintHolidays()` writes the list to the
  console.

### Compensation
- Three pay types share an abstract `Compensation` base class with `Currency`,
  `EffectiveFrom`, `PayFrequency` and `Kind`:

  | Type | Gross pay for one pay period | Annual equivalent |
  |---|---|---|
  | `SalariedCompensation` | Annual salary ÷ pay periods per year | The salary |
  | `HourlyCompensation` | Rate × regular hours + rate × multiplier × overtime hours | Rate × standard weekly hours × 52 |
  | `ContractCompensation` | Approved days worked × daily rate. A day counts once, must be inside the pay period and on or before `ContractEnd`; days after it pay nothing. | Daily rate × 260 |

- `CalculateGrossPay(timeEntries, payPeriod)` pays **approved** time entries
  only.
- Overtime rules (hourly pay only) are separate classes implementing
  `IOvertimePolicy`, so new rules don't require changes to the pay classes:
  - `WeeklyOvertimePolicy`: hours over a weekly threshold, for example 40.
  - `DailyAndWeeklyOvertimePolicy`: hours over a daily threshold, then
    regular hours over a weekly threshold, as in California. No hour is counted
    twice.
- Weeks run Monday to Sunday (`WorkWeek.StartOf`).
- `CompensationFactory` fills in the company default pay cycle, overtime
  multiplier and overtime rule, and rejects currencies the company doesn't
  support.
- `PayCycle` enum values are pay periods per year (`Weekly = 52`,
  `BiWeekly = 26`, ...), so they can be used directly in calculations.

### Payroll runs and payslips
- **`PayPeriod`**: a start date, an end date and a short description, such as
  `2027-W01`. Both dates are required, the start can't be after the end, and
  the description can't be blank.
- **`Deduction`**: a name and an amount as `Money`. The amount can't be
  negative.
- **`PaySlip`**: one employee's pay for one pay period, with `GrossPay`,
  `Deductions`, `TotalDeductions` and `NetPay` (gross − deductions). It rejects:
  - a negative gross pay
  - a `null` deduction
  - a deduction in a different currency from the gross pay
  - deductions larger than gross pay, so net pay can never be negative

  The deductions are copied into a read-only list, so they can't change after
  the payslip is created.
- **`PayrollRun`**: an `Entity` holding the payslips for one pay period, with
  `PayPeriod`, `Status`, `RunById` (an employee number) and `Payslips`. The
  status controls what can change:

  | Status | Allowed | Moves to |
  |---|---|---|
  | `Draft` | Add or remove payslips | `Calculated` (needs at least 1 payslip) |
  | `Calculated` | Nothing | Back to `Draft` to fix mistakes, or on to `Locked` |
  | `Locked` | Nothing | Final |

  A run rejects a second payslip for the same employee, and a payslip for a
  different pay period.
- **`PayrollRunService`** makes these changes and records an audit entry for
  each one. Use it instead of calling `PayrollRun`'s methods directly, or the
  change won't be audited.

### Audit trail
- **`AuditEntry`** records one change: `EntityType`, `EntityId`, `Action`
  (`Created`, `Updated`, `StatusChanged`, `Deleted`), `ChangedById` (the
  employee number of who made it), `ChangedAtUtc`, an optional
  `EffectiveDate`, and `OldValuesJson` / `NewValuesJson`.
- It's append-only:
  - every property is get-only, so an entry can't be changed, not even with a
    `with` expression
  - `ChangedAtUtc` is set when the entry is created, so it can't be backdated
  - a `Created` entry has no old values and a `Deleted` entry has no new
    values, and all JSON must be valid
- **`IAuditLog`** only has `Append`, plus `All` and `ForEntity(type, id)` for
  reading. `InMemoryAuditLog` keeps entries in memory.
- For payroll runs, the JSON is a snapshot of the run before and after the
  change: status, pay period, who started it, and each payslip's gross,
  deductions and net as numbers. The effective date is the end of the pay
  period.

### Leave (time off)
- **Leave types:** `Vacation`, `Sick`, `Personal`, `Parental`, `Bereavement`,
  `Unpaid`. A type is available to employees only if it has a policy in
  `appsettings.json`.
- **`LeavePolicy`** sets how each type is earned:

  | Method | Behaviour |
  |---|---|
  | `PerPayPeriod` | `HoursPerYear` is spread across the employee's pay periods (`HoursPerPayPeriod(payCycle)`). |
  | `AnnualGrant` | The full year's hours are granted at once, starting on the first day. |
  | `Unlimited` | No balance is tracked. |

  Optional `Cap` (the most hours the balance can hold) and `CarryoverMax` (the
  most unused hours kept at year end).
- **`LeaveRequest`** (an `Entity`): the employee, the leave type, `Dates` as a
  `DateRange`, `HalfDayStart` / `HalfDayEnd`, an optional `Reason` (blank
  becomes null), a `LeaveStatus` (`Draft`, `Submitted`, `Approved`,
  `Rejected`, `Cancelled`), the `ApproverId` and a `DecisionNote`. A new request
  starts as `Draft`; `Submit()`, `ApproveLeave(...)` and `DeclineLeave(...)`
  change the status.
- **`LeaveBalance`** (an `Entity`): one per employee, leave type and year, with
  `Accrued`, `CarriedOver`, `Used` and `Pending`, and
  `Available = Accrued + CarriedOver − Used − Pending`. Operations:
  - `Accrue`: respects the cap.
  - `Reserve`: on request; fails if not enough hours are available.
  - `Commit`: on approval.
  - `Release`: on decline or cancellation.
  - `Adjust`: manual HR correction.
- **`LeaveEntryFactory`**:
  - Takes the `HolidayCatalog` in its constructor.
  - `Request(...)` creates a `LeaveRequest` for an enabled leave type. A
    one-day request can't be a half day at both the start and the end; longer
    requests can (e.g. Monday afternoon to Friday morning).
  - `IsSupported(type)` says whether a leave type is enabled.
  - `CreateLeaveBalances(employeeNumber, frontload, hireDate, payCycle)` builds
    a new employee's balances for the current year. Pass the pay cycle from the
    employee's compensation (`compensation.PayFrequency`), then add each balance
    with `employee.AddLeaveBalance`.
    - `frontload: true` gives each policy its full `HoursPerYear` straight
      away, whatever the method.
    - `frontload: false` uses each policy's own method:
      - `PerPayPeriod` calls `LeavePolicy.AccruedThisYear`: the pay periods
        completed so far this calendar year (or since the hire date, if later)
        × `HoursPerPayPeriod(payCycle)`.
      - `AnnualGrant` calls `CalculateAccrued`: `HoursPerYear` × (full years
        worked + 1), so the first year's hours are there on day one.
    - All balances are limited by `Cap`. `Unlimited` types are skipped, since
      they have no balance to track.
    - If the hire date is in the future (a `Pending` hire), every method
      returns 0.
  - After the starting balance, per-pay-period leave is meant to grow by
    `HoursPerPayPeriod(payCycle)` on each payroll run, through
    `LeaveBalance.Accrue`.

### Time tracking
- **`TimeEntry`** (an `Entity`): the hours one employee worked on one day.
  - `Hours`: 0.25 to 16, in 0.25 steps.
  - `TimeEntryStatus`: `Draft`, `Submitted`, `Approved` or `Rejected`. Only
    approved entries are paid.
  - Optional `ProjectCode` and `Notes` (blank becomes null), and the approver's
    employee number.

---

## Configuration (`appsettings.json`)

```jsonc
{
  "Payroll": {
    "DefaultPayCycle": "BiWeekly",          // used when a pay cycle isn't specified
    "DefaultOvertimeMultiplier": 1.5,
    "SupportedCurrencies": [ "USD", "CAD" ],
    "OvertimeRule": {
      "Type": "Weekly",                     // or "DailyAndWeekly" (also needs DailyThreshold)
      "WeeklyThreshold": 40
    }
  },
  "Departments": [
    { "Code": "HR",  "Name": "Human Resources", "ParentDepartment": null, "IsActive": true, "CostCenter": "CC-1000" },
    { "Code": "ENG", "Name": "Engineering",     "ParentDepartment": "HR", "IsActive": true, "CostCenter": "CC-2000" }
  ],
  "JobCodes": [
    { "Code": "SWE1", "Description": "Software Engineer I", "AllowedDepartments": ["ENG"],
      "HeadCount": 10, "JobLevel": 1, "IsManagerial": false,
      "SalaryBands": [ { "Currency": "USD", "Min": 50000, "Max": 100000 },
                       { "Currency": "CAD", "Min": 65000, "Max": 130000 } ] }
  ],
  "Leave": {
    "Policies": [
      { "Type": "Vacation", "Method": "PerPayPeriod", "HoursPerYear": 120, "Cap": 160, "CarryoverMax": 40 },
      { "Type": "Sick",     "Method": "AnnualGrant",  "HoursPerYear": 40,  "Cap": 40 },
      { "Type": "Bereavement", "Method": "Unlimited" }
    ]
  },
  "Holidays": [
    { "Name": "New Year's Day", "Date": "2027-01-01", "Country": "Both" },
    { "Name": "Memorial Day",   "Date": "2027-05-31", "Country": "US" },
    { "Name": "Canada Day",     "Date": "2027-07-01", "Country": "CA" }
  ]
}
```

| Setting | Rules checked at startup |
|---|---|
| `Payroll` | All four settings are required. |
| `Departments` | At least one. Codes 2–6 uppercase letters and unique. Name 1–100 characters. Cost center `CC-` + 4 digits. Every parent must exist. `IsActive` defaults to true. |
| `JobCodes` | At least one. Codes 3+ uppercase letters or digits and unique. Description required. Every allowed department must exist. `HeadCount` at least 1, `JobLevel` 1–8. At least one salary band, at most one per currency, each with `Min > 0` and `Max >= Min`. |
| `Leave:Policies` | At least one. Type and method must be valid names, with one policy per type. `HoursPerYear > 0` unless `Unlimited`. `Unlimited` policies can't set hours, cap or carryover. `CarryoverMax` can't be more than `Cap`. |
| `Holidays` | At least one. Date and name required. Country must be `US`, `CA` or `Both`. No duplicate date for the same country, and no `Both` holiday on the same date as a `US` or `CA` one. |

---

## Project structure

```
Northwind.Application/
  Audit/           IAuditLog, InMemoryAuditLog
  Catalogs/        DepartmentCatalog, JobCodeCatalog, HolidayCatalog
                   (+ their settings classes)
  Employees/       EmployeeFactory, EmployeeNumberGenerator
  Leave/           LeaveSettings, LeaveEntryFactory
  Payroll/         PayrollSettings, CompensationFactory, PayrollRunService
Northwind.Domain/
  Entities/
    Common/        Entity, Money, DateRange, Audit/ (AuditEntry, AuditAction),
                   Time/ (TimeEntry, LeaveRequest, WorkWeek)
    Employees/     Employee, Compensation (+ Salaried/Hourly/Contract),
                   overtime policies, LeaveBalance
    Payroll/       PayrollRun
    People/        Person
    Department.cs, Building.cs
  Types/           Value types and enums: Address, Deduction, EmailAddress,
                   EmergencyContact, EmployeeNumber, Holiday, JobCode, LeavePolicy,
                   PayPeriod, PaySlip, PhoneNumber, SalaryBand, AccrualMethod,
                   EmploymentStatus, EmploymentType, LeaveStatus, LeaveType,
                   PayCycle, PayrollRunStatus, TerminationReason, TimeEntryStatus, ...
Program.cs         Sample scenario
appsettings.json   Company settings
```

---

## Roadmap and known gaps

**Next: business rules (specification section 3)**
- Employee status transitions (activate, place on leave, suspend, terminate)
  and the `ChangePosition`, `ChangeCompensation` and `AssignManager` methods.
- Org rules: manager chains, department tree depth, headcount limits
  (`FilledCount` is always 0 for now).
- Compensation rules: salary band checks with `BandFor`, the work-location
  currency, two-approver raises.
- Leave rules: business-day counting (`LeaveRequest` has no `BusinessDays`
  yet), the request workflow (`Submit`, `ApproveLeave` and `DeclineLeave`
  don't check the current status yet, so a request can be approved straight
  from `Draft`), balance checks and approvals.
- Timesheet and payroll rules.

**In progress or stubbed**
- Employee numbers, payroll runs and audit entries are kept only in memory.
- `Building` isn't part of the specification and isn't connected to anything.
- The gross pay demo in `Program.cs` is commented out, and still uses the old
  contract compensation parameters.
- Nothing calls `LeaveBalance.Accrue` on each payroll run yet, and there is no
  year-end carryover process.
- `AccruedThisYear` counts pay periods as days elapsed × periods per year ÷
  365. That's accurate for Weekly and BiWeekly pay. Exact SemiMonthly and
  Monthly counts would need the actual pay dates.
- `Request(...)` is meant to reject leave on a holiday, but
  `checkRequestedLeaveDatesAreHolidays` is a stub that always returns `false`.
- Only 2027 holidays are configured.
- Payroll runs aren't connected to the rest of the system: nothing builds
  payslips from time entries and compensation, deductions are entered by hand,
  and `Program.cs` doesn't run a payroll.
- The CAD salary bands in `appsettings.json` are placeholders (the USD bands
  × 1.3), and the cost centers are placeholders too.

**Known issues**
- `PrintHolidays()` doesn't print in date order, because a dictionary has no
  fixed order.
- `Compensation.RoundToCents` rounds with `MidpointRounding.AwayFromZero`, but
  the specification (and `Money`) use `ToEven`.
- The shared `Status` enum is no longer used by any class.
- `new Employee(...)` can still be called directly, which skips the
  department and job code checks in `EmployeeFactory` and lets the caller pass
  any employee number, including one already in use.
- `PayrollRun`'s methods can be called directly instead of through
  `PayrollRunService`, which skips the audit entry.

**Planned**
- Persistence (database) and an API.
- Unit tests.
