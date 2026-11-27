# Meeting Room Booking API

A small personal project for practicing API test automation in C#/.NET. The application books a single meeting room; the interesting part is checking interval boundaries and what happens to stored data after each request.

The focus is observable behavior: stored data, interval boundaries, rejected requests without side effects, and cancellation. No UI or external services are required.

## Requirements

- .NET SDK 8 or newer with support for targeting .NET 8.
- ASP.NET Core Runtime 8 (included with the .NET 8 SDK).
- Internet access for the first NuGet restore.

The projects target `net8.0`. Test dependencies are ASP.NET Core MVC Testing, NUnit, NUnit3TestAdapter, and Microsoft.NET.Test.Sdk. Package versions are pinned in the test project file.

## Build and test

From the repository root:

```sh
dotnet restore
dotnet build --no-restore
dotnet test --no-build --logger "console;verbosity=normal"
```

There are **13 test cases across three test methods**. The interval method expands into 11 named cases. Each case gets its own application and empty in-memory store. Tests do not need a separately running server.

## Run the API manually

```sh
dotnet run --project src/MeetingRoomBooking.Api --no-launch-profile --urls http://127.0.0.1:5080
```

The process stays running until stopped with Ctrl+C. Use another terminal for requests.

PowerShell example:

```powershell
$body = @{ start = '2030-01-15T10:00:00Z'; end = '2030-01-15T11:00:00Z' } | ConvertTo-Json
$booking = Invoke-RestMethod -Method Post -Uri http://127.0.0.1:5080/bookings -ContentType application/json -Body $body
$booking
Invoke-RestMethod -Uri http://127.0.0.1:5080/bookings
Invoke-WebRequest -Method Delete -Uri "http://127.0.0.1:5080/bookings/$($booking.id)" -UseBasicParsing
```

## API contract

| Request | Success | Other expected outcomes |
| --- | --- | --- |
| `POST /bookings` | `201`, created booking JSON | `400` missing/invalid times; `409` overlap |
| `GET /bookings` | `200`, array sorted by start | Empty store returns `[]` |
| `DELETE /bookings/{id}` | `204`, empty body | `404` for an unknown GUID |

Create request:

```json
{
  "start": "2030-01-15T10:00:00Z",
  "end": "2030-01-15T11:00:00Z"
}
```

The response adds a server-generated `id` GUID. Dates use ISO 8601 with an explicit offset; use UTC (`Z`) in requests. Explicit non-zero offsets are accepted and stored in UTC. The JSON serializer may write UTC as `+00:00`; it denotes the same instant. Offsetless date strings are outside this example's documented contract.

Application validation errors have `code` and `message` fields:

```json
{
  "code": "booking_conflict",
  "message": "The requested time overlaps an existing booking."
}
```

Codes are `missing_time`, `invalid_interval`, `booking_conflict`, and `booking_not_found`. Malformed JSON and unparseable dates are rejected by ASP.NET Core with `400`; their response bodies are not part of this application's stable error contract. A non-GUID delete path does not match the route and returns `404`.

### Interval rules

Start must be strictly earlier than end. Bookings use half-open intervals `[start, end)`: an existing `10:00–11:00` booking allows `09:00–10:00` and `11:00–12:00`.

Overlap means `newStart < existingEnd && newEnd > existingStart`. Checking and inserting occur inside the same lock, so two requests cannot both reserve an overlapping interval after checking an empty store. Reads return snapshots; deletions use the same lock.

Past dates are allowed deliberately; this example has no current-time rule.

## Automated scenarios

Start reading in [BookingApiTests.cs](tests/MeetingRoomBooking.Api.Tests/BookingApiTests.cs).

1. **Create and read:** check `201`, a non-empty GUID, exact times, then `GET` and compare all persisted fields.
2. **Interval cases:** seed `10:00–11:00`, then exercise the table below. Rejections must preserve the original booking and add nothing. Successes must persist both bookings with different IDs.
3. **Cancel and reuse:** delete, verify an empty list and `404` on repeated deletion, then reserve the same interval with a new ID.

| Candidate interval | Status | Case |
| --- | --- | --- |
| 08:00–09:00 | 201 | Entirely before |
| 09:00–10:00 | 201 | Touches start |
| 11:00–12:00 | 201 | Touches end |
| 12:00–13:00 | 201 | Entirely after |
| 10:15–10:45 | 409 | Contained |
| 09:30–10:30 | 409 | Overlaps start |
| 10:30–11:30 | 409 | Overlaps end |
| 09:00–12:00 | 409 | Contains existing |
| 10:00–11:00 | 409 | Exact duplicate |
| 12:00–12:00 | 400 | Zero length |
| 13:00–12:00 | 400 | Reversed |

`WebApplicationFactory<Program>` hosts the actual application with ASP.NET Core TestServer. `HttpClient` exercises routing, JSON binding, validation, storage, and serialization, without a real TCP listener. No application internals are called or mocked. Response records in the test project are independent of server models.

`SetUp` creates a fresh factory and client for every case; `TearDown` disposes them. A singleton store is shared within one application, not globally across applications. There is no test-only reset endpoint, clock dependency, or sleep.

## Manual checks and scope

[Manual checklist](docs/manual-checklist.md) covers additional request-format and input-validation cases. Automated coverage currently focuses on the three main scenarios above.

Scope: one room and in-memory storage. Authentication, persistent storage, and recurring bookings are outside this project. Restarting the process clears all bookings.

Actual build, test, mutation, and localhost smoke results are recorded in [verification.md](docs/verification.md).

## Project map

- [Program.cs](src/MeetingRoomBooking.Api/Program.cs): endpoints and request validation.
- [BookingStore.cs](src/MeetingRoomBooking.Api/BookingStore.cs): in-memory bookings and overlap checks.
- [BookingApiTests.cs](tests/MeetingRoomBooking.Api.Tests/BookingApiTests.cs): the three automated scenarios and their assertions.
- [BookingApiFactory.cs](tests/MeetingRoomBooking.Api.Tests/BookingApiFactory.cs): test application setup.
- [Manual checklist](docs/manual-checklist.md): additional cases to check manually.

## Design notes

I kept the application small so the tests stay easy to follow. In-memory storage avoids a database setup, and a single room makes the booking rules explicit. The tests use fixed dates and a new application for each case so they do not depend on the clock or execution order.

Next things to cover: missing fields and malformed JSON, equivalent times with different UTC offsets, sorting, and simultaneous requests for the same interval.

