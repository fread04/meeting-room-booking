# Manual test checklist

Additional manual test scenarios. Start the API locally as described in the README, use explicit UTC dates, and record actual results separately. Completed smoke checks are listed in [verification.md](verification.md).

| Done | Action | Expected result |
| --- | --- | --- |
| [x] | Start a fresh API process and GET `/bookings` | `200`, `[]` |
| [ ] | POST a booking for 10:00–11:00 | `201`; non-empty GUID, exact requested times |
| [ ] | GET `/bookings` | Created ID and times are present once |
| [ ] | POST 09:00–10:00 and 11:00–12:00 | Both `201`; adjacent intervals are allowed |
| [ ] | POST 10:30–11:30 | `409`, `booking_conflict`; existing list unchanged |
| [ ] | POST 09:30–11:30 | `409`; a containing interval also conflicts |
| [ ] | POST identical start and end | `400`, `invalid_interval`; no new booking |
| [ ] | POST end before start | `400`, `invalid_interval`; no new booking |
| [ ] | Omit start, then omit end; try explicit nulls | `400`, `missing_time`; no changes |
| [ ] | POST malformed JSON with application/json | `400`; no changes; do not assume a custom error body |
| [ ] | POST a non-date string as start | `400`; no changes |
| [ ] | POST a free interval using an explicit non-zero UTC offset | `201`; response represents the same instants in UTC |
| [ ] | DELETE an existing booking GUID | `204`, empty body; ID absent from GET |
| [ ] | DELETE an unknown or already deleted GUID | `404`; other bookings unchanged |
| [ ] | POST the cancelled interval again | `201`, new ID |
| [ ] | Restart the API, then GET `/bookings` | `200`, `[]`; storage is deliberately volatile |

