# Verification record — 2026-11-27

Environment: Windows, .NET SDK 9.0.305, projects targeting .NET 8, ASP.NET Core Runtime 8.0.20.

## Build and automated tests

- Official NuGet dependencies restored successfully.
- `dotnet build MeetingRoomBooking.sln --no-restore`: succeeded, 0 warnings, 0 errors.
- Initial test run: 13 passed, 0 failed, 0 skipped.

## Deliberate mutation

Temporarily replaced the overlap check:

```csharp
start < existing.End && end > existing.Start
```

with:

```csharp
start <= existing.End && end >= existing.Start
```

This deliberately rejects adjacent intervals. The mutated suite failed exactly these two cases:

- `Interval_TouchesStart_IsAllowed`
- `Interval_TouchesEnd_IsAllowed`

The other 11 cases passed. The original source was restored in a `finally` block, then the full suite was rebuilt and rerun: **13 passed, 0 failed, 0 skipped**. The deliberately incorrect condition is not present in the final source.

This experiment demonstrates detection of this particular boundary defect. It does not establish complete coverage of all possible defects.

## Localhost HTTP smoke

Started the application with the README command on `http://127.0.0.1:5080`. PowerShell requests verified:

1. Fresh GET returned `200` and `[]`.
2. POST for 10:00–11:00 returned `201` and an ID.
3. GET returned exactly one booking with that ID.
4. DELETE returned `204`.
5. GET returned `[]` again.

The API process was stopped afterwards. This smoke did not separately assert every response field or every manual-checklist condition; the automated suite checks exact stored times and the empty deletion body.

## Local evidence

Generated evidence is kept outside source control under the ignored `artifacts/` directory:

- `test-results/baseline.trx`
- `test-results/mutation.trx`
- `test-results/final.trx`
- `mutation.log`
- `final-test.log`

These files are local run evidence, not prerequisites for running the project elsewhere.
