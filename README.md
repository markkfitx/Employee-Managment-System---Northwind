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
Full name:     Jane Doe
Department:    Engineering (ENG)
Job:           Software Engineer I (SWE1)
Compensation:  Salaried: 80,000.00 USD/yr, paid Weekly
=== Leave Balances===
  Vacation: 120 hours available (Accrued: 120, Used: 0, Pending: 0)
  Sick: 40 hours available (Accrued: 40, Used: 0, Pending: 0)
  ...
Leave request: Vacation 12/21/2026 - 12/24/2026, status: Pending
```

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
  updated timestamps).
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

### Departments and job codes
- `DepartmentCatalog` and `JobCodeCatalog` load from `appsettings.json` into
  case-insensitive dictionaries keyed by code.
- Job codes are company-wide (the same job can exist in several departments).
  Each one lists its `AllowedDepartments` and a budgeted `HeadCount`.
- Startup validation catches duplicate codes, bad formats and job codes that
  refer to unknown departments.
- Lookups: `Exists(code)`, `Get(code)` (throws with the list of valid codes),
  `All`, and `JobCodeCatalog.ForDepartment(code)`.

### Compensation and payroll
- Three pay types share an abstract `Compensation` base class:

  | Type | Paid by | Annual equivalent |
  |---|---|---|
  | `SalariedCompensation` | Annual salary ÷ pay periods per year | The salary |
  | `HourlyCompensation` | Rate × regular hours + rate × multiplier × overtime hours | Rate × standard weekly hours × 52 |
  | `ContractCompensation` | Same as hourly, with a contract end date | Rate × expected weekly hours × 52 |

- `CalculateGrossPay(timeEntries)` pays **approved** time entries only.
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

### Leave (time off)
- **Leave types:** `Vacation`, `Sick`, `Personal`, `Bereavement`, `Other`. A
  type is available to employees only if it has a policy in `appsettings.json`.
- **`LeavePolicy`** sets how each type is earned:

  | Method | Behaviour |
  |---|---|
  | `PerPayPeriod` | `HoursPerYear` is spread across the employee's pay periods (`HoursPerPayPeriod(payCycle)`). |
  | `AnnualGrant` | The full year's hours are granted at once. |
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
  - `Request(...)` creates a `LeaveEntry` for an enabled leave type.
  - `CreateLeaveBalances(frontload, hireDate)` builds a new employee's
    starting balances from the policies.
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
  }
}
```

| Setting | Rules checked at startup |
|---|---|
| `Payroll` | All four settings are required. |
| `Departments` | At least one. Codes must be 2+ uppercase letters and unique. Name is required. |
| `JobCodes` | At least one. Codes must be 3+ uppercase letters or digits and unique. Description is required. Every allowed department must exist. |
| `Leave:Policies` | At least one. Type and method must be valid names, with one policy per type. `HoursPerYear > 0` unless `Unlimited`. `Unlimited` policies can't set hours, cap or carryover. `CarryoverMax` can't be more than `Cap`. |

---

## Project structure

```
Northwind.Application/
  Catalogs/        DepartmentCatalog, JobCodeCatalog (+ their settings classes)
  Employees/       EmployeeFactory
  Leave/           LeaveSettings, LeaveEntryFactory
  Payroll/         PayrollSettings, CompensationFactory
Northwind.Domain/
  Entities/
    Common/        Entity, Money, Time/ (TimeEntry, LeaveEntry, WorkWeek)
    Employees/     Employee, Compensation (+ Salaried/Hourly/Contract),
                   overtime policies, LeaveBalance
    People/        Person
    Department.cs, Building.cs
  Types/           Value types and enums: Address, EmailAddress, PhoneNumber,
                   EmergencyContact, JobCode, LeavePolicy, LeaveType,
                   AccrualMethod, PayCycle, Status, EmploymentType, ...
Program.cs         Sample scenario
appsettings.json   Company settings
```

---

## Roadmap and known gaps

**In progress or stubbed**
- `EmployeeNumber`, `SalaryBand` and `DateRange` are empty placeholders.
  Employee numbers are not generated yet.
- `Building` exists but isn't connected to anything else yet.
- The gross pay demo in `Program.cs` is commented out.
- `LeaveEntry` has no `Id` or hours total yet, and approve/decline don't check
  the current status. Leave requests don't reserve hours from the balance yet.
- Accruals don't run per pay period yet, and there is no year-end carryover
  process.

**Known issues**
- `Address` stores the country code instead of the postal code (for example
  `NJ US, US`), and Canadian postal code validation checks the wrong value.
- `CreateLeaveBalances` creates 0-hour balances for `Unlimited` leave types.
  It should skip them using `LeavePolicy.TracksBalance`.
- `new Employee(...)` can still be called directly, which skips the
  department and job code checks in `EmployeeFactory`.

**Planned**
- `Position` (a job code in a department, a single seat), for headcount
  control and vacant positions.
- Persistence (database) and an API or UI.
- Unit tests.
