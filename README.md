# Room Booking

A small web app for booking office meeting rooms without double bookings.
ASP.NET Core Web API (.NET 10, EF Core, SQLite) + Angular 22.

Employees can see the rooms, check a room's bookings for a day, book a slot, cancel a booking,
and search for rooms that are free for a given time slot and capacity.

## Run it

### Option 1 — Docker (no SDKs needed)

```bash
docker compose up --build
```

- App: http://localhost:4200
- Swagger: http://localhost:5000/swagger

### Option 2 — run both projects locally

Prerequisites: [.NET 10 SDK](https://dotnet.microsoft.com/download) and Node.js 22.22+ or 24.15+.

```bash
# Terminal 1 — API on http://localhost:5000 (Swagger at /swagger)
cd backend/RoomBooking.Api
dotnet run

# Terminal 2 — Angular app on http://localhost:4200
cd frontend
npm install
npm start
```

There is nothing to set up: on first start the API creates a SQLite file (`roombooking.db`) and
seeds five rooms. Delete that file to start again from an empty schedule.

### Tests

```bash
cd backend
dotnet test
```

42 tests cover the booking rules (every boundary), every overlap shape, back-to-back bookings,
cancellation and the free-rooms search. The service tests run against in-memory SQLite, so the
overlap query is tested as real SQL.

## API

| Endpoint | Purpose | Success | Errors |
|---|---|---|---|
| `GET /api/rooms` | List all rooms | 200 | — |
| `GET /api/rooms/{id}/bookings?date=yyyy-MM-dd` | A room's bookings for one day, ordered by start time | 200 | 400 missing/invalid date, 404 unknown room |
| `POST /api/bookings` | Create a booking | 201 | 400 rule broken, 404 unknown room, 409 overlap |
| `DELETE /api/bookings/{id}` | Cancel a booking | 204 | 400 already started, 404 unknown booking |
| `GET /api/rooms/available?start=&end=&minCapacity=` | Rooms free for a slot (extra) | 200 | 400 invalid slot |

Every error is an RFC 7807 `ProblemDetails` body. `detail` is a message written for the user, and
the frontend shows it as-is:

```json
{ "title": "Booking conflict", "status": 409, "detail": "The room is already booked from 10:00 to 11:00." }
```

### Booking rules

| Rule | Detail | Status |
|---|---|---|
| No overlap in the same room | Two slots overlap when each starts before the other ends. Back-to-back is allowed. | 409 |
| End after start | Equal start and end is rejected. | 400 |
| Not in the past | The start must not be before the current minute. | 400 |
| Working hours, same day | Start at or after 08:00, end at or before 20:00, both on the same date. | 400 |
| Maximum 4 hours | Exactly 4 hours is allowed. | 400 |

The rules live in one place, [`BookingRules`](backend/RoomBooking.Api/Services/BookingRules.cs), and
the same code validates both new bookings and free-room searches.

## Project structure

```
backend/
  RoomBooking.Api/
    Controllers/   Thin: one service call per action
    Services/      BookingService, RoomService, BookingRules (pure rule checks)
    Data/          AppDbContext, seed data
    Entities/      Room, Booking
    Dtos/          Request/response records and mapping (entities never leave the API)
    Errors/        Exceptions, messages, and the one handler that turns them into HTTP responses
  RoomBooking.Tests/
frontend/src/app/
  core/            Models, HTTP services, shared validators and helpers
  features/        rooms, room-schedule (+ booking form), free-rooms
```

## Assumptions

- **Times are office-local wall-clock times with no time zone.** The API sends and receives values
  like `2030-01-07T09:00:00`, and "now" is the server's local time. This keeps "08:00 to 20:00 on
  the same day" unambiguous for a single office. The Docker setup runs the API in `Africa/Cairo`;
  change `TZ` in `docker-compose.yml` for another office.
- **A "slot" is any start–end range**, in whole minutes. There is no fixed 30-minute grid. Seconds
  sent by a client are dropped.
- **Boundaries are inclusive**: a booking may start at 08:00, end at 20:00 and last exactly 4 hours.
- **A booking can only be cancelled before it starts.** Started and finished bookings are kept as a
  record. A cancelled future booking is deleted, which frees the slot.
- **No authentication.** "Booked by" is free text, and anyone can cancel any upcoming booking.
- **Rooms are fixed**: five are seeded and there is no room management.
- **Every day is a working day**; weekends and holidays are not treated differently.
- **A room's daily list contains bookings that start that day**, which is all of them, because a
  booking can't span days.
- Title and "booked by" are required and limited to 100 characters.

## Design notes

- **One API project with folders rather than several layered projects.** For two entities, separate
  Domain/Application/Infrastructure projects would add files without adding clarity. The
  dependency direction is the same (controllers → service interfaces → EF Core), and
  `BookingRules` has no database or HTTP dependency, so splitting it out later would be mechanical.
- **Simultaneous requests for the same slot**: the overlap check and the insert run inside a lock,
  so only one of them succeeds and the rest get 409. This is correct for a single API instance.
- **The clock is injected** (`TimeProvider`), so "in the past" and "already started" are tested with
  a fake clock instead of real time.
- **The frontend repeats the slot rules** for fast feedback, but the API is the source of truth: the
  form always shows whatever error the API returns, and reloads the schedule after a conflict so
  the user sees the booking that took the slot.

## With more time

- Authentication, so "booked by" comes from the signed-in user and only the owner can cancel.
- A database-level guarantee against overlaps (for example PostgreSQL with an exclusion constraint,
  or a serializable transaction) so the API can run as more than one instance.
- EF Core migrations instead of `EnsureCreated`.
- Real time-zone support (store UTC, configure the office zone) for more than one office.
- Editing a booking and a visual day timeline instead of a list.
- Keep cancelled bookings as history (soft delete) instead of removing them.
