# Northwind Employee Management System

A C# / .NET 10 console application that models the core of an HR system:
employees, compensation and payroll rules, leave (time off), departments and
job codes. Company-specific rules, such as pay cycles, overtime, leave
policies, departments and job codes, are kept in `appsettings.json`, not in
the code.

The project is in active development. The domain model and its validation
are in place. There is no database or user interface yet, and `Program.cs`
runs a sample scenario end to end.

---

## Running it

Requires the [.NET 10 SDK](https://dotnet.microsoft.com/download).

```bash
dotnet build
dotnet run
```

`Program.cs` loads the settings, builds the catalogs, hires a sample employee
and prints their details, leave balances and a sample leave request:

```
=== Employee created ===
Employee no.:  E000001
Full name:     Janie Doe
Status:        Pending
Hire date:     1/8/2027
Department:    Engineering (ENG)
Job:           Software Engineer I (SWE1)
Compensation:  Salaried: 80,000.00 USD/yr, paid Weekly
...
=== Leave Balances===
  Vacation: 110.7696 hours available (Accrued: 110.7696, Used: 0, Pending: 0)
  Sick: 40 hours available (Accrued: 40, Used: 0, Pending: 0)
  Personal: 16 hours available (Accrued: 16, Used: 0, Pending: 0)
Leave request: Vacation 12/21/2026 - 12/24/2026, status: Pending
```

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
| **Domain** | `Northwind.Domain/` | Business objects and their rules: `Employee`, `Compensation`, `LeaveBalance`, `LeavePolicy`, value types such as `Money` and `Address`. It has no dependency on configuration. |
| **Application** | `Northwind.Application/` | Loads and validates `appsettings.json`, holds the catalogs, and contains the factories that create domain objects using company settings. |
| **Entry point** | `Program.cs` | Composes everything and runs the sample scenario. |

### Design principles

- **Rules live in config, not in the code.** No company-specific value, such as a
  40-hour overtime threshold or 120 hours of vacation, is written into a domain
  class. The Application layer reads these values and passes them in.
- **Invalid objects can't be created.** Constructors check their inputs and
  throw on bad data, for example a wrong ZIP code format, a negative salary, or
  a leave policy whose carryover exceeds its cap.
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

---

## Features

### Employees
- `Employee` inherits from `Person` (name, date of birth, work and personal
  email, phone, home address), which inherits from `Entity` (Id, created and
  updated timestamps, stored in UTC).
- **Employee numbers** (`EmployeeNumber`) look like `E000123`. The value is a
  number from 1 to 999,999, set once and never changed. `EmployeeNumber.Parse`
  accepts `"E000123"`, `"e123"` or `"123"`. Two numbers with the same value are
  equal, so they work as dictionary keys.
- Numbers are issued by `IEmployeeNumberGenerator`, which is the only thing that
  knows which numbers are taken. `SequentialEmployeeNumberGenerator` hands out
  1, 2, 3, ... in memory and is thread-safe, but restarts every run. Pass
  `lastIssued` to continue from an existing number.
- The `Employee` constructor rejects a missing employee number, compensation or
  leave balance list, a blank department or job code, an undefined employment
  type, and an unset hire date. `Person` rejects blank or over-long first, last
  and preferred names.
- Employment type (`FullTime`, `PartTime`, `Contractor`, `Intern`) and status
  (`Pending`, `Active`, `OnLeave`, `Suspended`, `Terminated`). Status starts as
  `Active` or `Pending` depending on the hire date.
- Emergency contacts, each with a relationship and phone number.
- Validated value types: `EmailAddress`, `PhoneNumber` (North American) and
  `Address` (US ZIP or Canadian postal code, 2-letter state/province code).
- **Hiring goes through `EmployeeFactory.Hire(...)`**, which checks that:
  - the department exists,
  - the job code exists,
  - the job code is allowed in that department.

  The employee number is issued only after all three checks pass, so a failed
  hire doesn't use one up.

### Departments and job codes
- `DepartmentCatalog` and `JobCodeCatalog` load from `appsettings.json` into
  case-insensitive dictionaries keyed by code.
- Job codes are company-wide (the same job can exist in several departments).
  Each one lists its `AllowedDepartments` and a budgeted `HeadCount`.
- Startup validation catches duplicate codes, bad formats and job codes that
  refer to unknown departments.
- Lookups: `Exists(code)`, `Get(code)` (throws with the list of valid codes),
  `All`, and `JobCodeCatalog.ForDepartment(code)`.

### Holidays
- `HolidayCatalog` loads the `Holidays` list from `appsettings.json` into a
  dictionary keyed by `(Date, Country)`. Each entry is a `Holiday` with a name,
  date and country: `US`, `CA` or `Both`.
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

### Compensation and payroll
- Three pay types share an abstract `Compensation` base class:

  | Type | Paid by | Annual equivalent |
  |---|---|---|
  | `SalariedCompensation` | Annual salary ÷ pay periods per year | The salary |
  | `HourlyCompensation` | Rate × regular hours + rate × multiplier × overtime hours | Rate × standard weekly hours × 52 |
  | `ContractCompensation` | Same as hourly, with a contract end date | Rate × expected weekly hours × 52 |

- `CalculateGrossPay(timeEntries)` pays **approved** time entries only.
  `ContractCompensation` throws if the contract end date has passed.
- Overtime rules are separate classes implementing `IOvertimePolicy`, so new
  rules don't require changes to the pay classes:
  - `WeeklyOvertimePolicy`: hours over a weekly threshold, for example 40.
  - `DailyAndWeeklyOvertimePolicy`: hours over a daily threshold, then
    regular hours over a weekly threshold, as in California. No hour is counted
    twice.
- Weeks run Monday to Sunday (`WorkWeek.StartOf`).
- `CompensationFactory` fills in the company default pay cycle, overtime
  multiplier and overtime rule, and rejects currencies the company doesn't
  support.
- `Money` stores an amount with an ISO 4217 currency code and is rounded to
  cents.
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
  `PayPeriod`, `Status`, `RunById` and `Payslips`. The status controls what can
  change:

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
  (`Created`, `Updated`, `StatusChanged`, `Deleted`), `ChangedById`,
  `ChangedAtUtc`, an optional `EffectiveDate`, and `OldValuesJson` /
  `NewValuesJson`.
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
- **Leave types:** `Vacation`, `Sick`, `Personal`, `Bereavement`, `Other`. A
  type is available to employees only if it has a policy in `appsettings.json`.
- **`LeavePolicy`** sets how each type is earned:

  | Method | Behaviour |
  |---|---|
  | `PerPayPeriod` | `HoursPerYear` is spread across the employee's pay periods (`HoursPerPayPeriod(payCycle)`). |
  | `AnnualGrant` | The full year's hours are granted at once, starting on the first day. |
  | `Unlimited` | No balance is tracked. |

  Optional `Cap` (the most hours the balance can hold) and `CarryoverMax` (the
  most unused hours kept at year end).
- **`LeaveBalance`** tracks hours per leave type as `Accrued`, `Used` and
  `Pending`, with `Available = Accrued − Used − Pending`. Operations:
  - `Accrue`: respects the cap.
  - `Reserve`: on request; fails if not enough hours are available.
  - `Commit`: on approval.
  - `Release`: on decline or cancellation.
  - `Adjust`: manual HR correction.
- **`LeaveEntryFactory`**:
  - Takes the `HolidayCatalog` in its constructor.
  - `Request(...)` creates a `LeaveEntry` for an enabled leave type. It rejects
    a start date after the end date, and a one-day request marked half-day at
    both the start and the end.
  - `IsSupported(type)` says whether a leave type is enabled.
  - `CreateLeaveBalances(frontload, hireDate, payCycle)` builds a new
    employee's starting balances from the policies. Pass the pay cycle from the
    employee's compensation (`compensation.PayFrequency`).
    - `frontload: true` gives each policy its full `HoursPerYear` straight
      away, whatever the method.
    - `frontload: false` uses each policy's own method:
      - `PerPayPeriod` calls `LeavePolicy.AccruedThisYear`: the pay periods
        completed so far this calendar year (or since the hire date, if later)
        × `HoursPerPayPeriod(payCycle)`. For example, 120 h/year paid weekly,
        as of late November, gives 47 periods × 2.3077 h ≈ 108.5 hours.
      - `AnnualGrant` calls `CalculateAccrued`: `HoursPerYear` × (full years
        worked + 1), so the first year's hours are there on day one.
    - All balances are limited by `Cap`. `Unlimited` types are skipped, since
      they have no balance to track.
    - If the hire date is in the future (a `Pending` hire), every method
      returns 0.
  - After the starting balance, per-pay-period leave is meant to grow by
    `HoursPerPayPeriod(payCycle)` on each payroll run, through
    `LeaveBalance.Accrue`.
- **`LeaveEntry`** records the dates, half-day start and end, reason, and a
  status that starts as `Pending`, with approve and decline methods.

### Time tracking
- `TimeEntry` records an employee's hours for a work date with a status
  (`Open`, `Pending`, `Approved`, `Declined`, `Canceled`, `Draft`), approver and
  notes. Only approved entries count toward pay.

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
    { "Code": "ENG", "Name": "Engineering" }
  ],
  "JobCodes": [
    { "Code": "SWE1", "Description": "Software Engineer I",
      "AllowedDepartments": [ "ENG" ], "HeadCount": 10 }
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
| `Departments` | At least one. Codes must be 2+ uppercase letters and unique. Name is required. |
| `JobCodes` | At least one. Codes must be 3+ uppercase letters or digits and unique. Description is required. Every allowed department must exist. |
| `Leave:Policies` | At least one. Type and method must be valid names, with one policy per type. `HoursPerYear > 0` unless `Unlimited`. `Unlimited` policies can't set hours, cap or carryover. `CarryoverMax` can't be more than `Cap`. |
| `Holidays` | At least one. Date is required. Country must be `US`, `CA` or `Both`. No duplicate date for the same country, and no `Both` holiday on the same date as a `US` or `CA` one. |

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
    Common/        Entity, Money, Audit/ (AuditEntry, AuditAction),
                   Time/ (TimeEntry, LeaveEntry, WorkWeek)
    Employees/     Employee, Compensation (+ Salaried/Hourly/Contract),
                   overtime policies, LeaveBalance
    Payroll/       PayrollRun
    People/        Person
    Department.cs, Building.cs
  Types/           Value types and enums: Address, Deduction, EmailAddress,
                   EmergencyContact, EmployeeNumber, Holiday, JobCode, LeavePolicy,
                   LeaveType, PayPeriod, PayrollRunStatus, PaySlip, PhoneNumber,
                   AccrualMethod, PayCycle, Status, EmploymentType, ...
Program.cs         Sample scenario
appsettings.json   Company settings
```

---

## Roadmap and known gaps

**In progress or stubbed**
- `SalaryBand` and `DateRange` are empty placeholders.
- Employee numbers are kept only in memory. A database-backed
  `IEmployeeNumberGenerator`, such as a SQL sequence, is needed to keep numbers
  unique across runs.
- `Building` exists but isn't connected to anything else yet.
- The gross pay demo in `Program.cs` is commented out.
- `LeaveEntry` has no `Id` or hours total yet, and approve/decline don't check
  the current status. Leave requests don't reserve hours from the balance yet.
- Nothing calls `LeaveBalance.Accrue` on each payroll run yet, and there is no
  year-end carryover process. Until there is, a starting balance for an
  employee hired in an earlier year leaves out hours carried over from
  previous years.
- `AccruedThisYear` counts pay periods as days elapsed × periods per year ÷
  365. That's accurate for Weekly and BiWeekly pay. Exact SemiMonthly and
  Monthly counts would need the actual pay dates.
- `Request(...)` is meant to reject leave on a holiday, but
  `checkRequestedLeaveDatesAreHolidays` is a stub that always returns `false`.
  It also has no employee country to check against yet.
- Only 2027 holidays are configured.
- Payroll runs aren't connected to the rest of the system yet:
  - nothing builds payslips from time entries and compensation
  - deductions are entered by hand, with no tax or benefit rules
  - when deductions exceed gross pay, the payslip is rejected, but nothing
    reduces the deductions or carries the shortfall forward to the next pay
    period yet
  - `Program.cs` doesn't run a payroll
- Audit entries and payroll runs are kept only in memory.
- There is no user account concept. `RunById` and `ChangedById` are `Guid`s,
  meant to be the `Id` of the employee doing the work.

**Known issues**
- `Holiday` accepts a blank name. It only rejects `null`, and
  `HolidaySetting.Name` defaults to `""`.
- `PrintHolidays()` doesn't print in date order, because a dictionary has no
  fixed order.
- `new Employee(...)` can still be called directly, which skips the
  department and job code checks in `EmployeeFactory` and lets the caller pass
  any employee number, including one already in use.
- `PayrollRun`'s methods can be called directly instead of through
  `PayrollRunService`, which skips the audit entry.

**Planned**
- `Position` (a job code in a department, a single seat), for headcount
  control and vacant positions.
- Persistence (database) and an API or UI.
- Unit tests.
