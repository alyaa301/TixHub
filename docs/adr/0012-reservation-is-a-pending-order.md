# 12. A reservation is an order waiting for payment

## Status
Accepted

## Context
F5 holds seats for a customer for 10 minutes (BR-2); F6 turns the held seats into a paid order; F7 lists orders with the states Pending Payment → Confirmed → Cancelled / Refunded, or Pending Payment → Expired. BR-2 says that when a reservation ends unpaid "its order becomes Expired", so the order already exists while the seats are held. Seats must also go back on sale "without any user action" when the time is up, even across restarts (NFR-4).

## Options
1. A separate `Reservation` aggregate, and an `Order` created at checkout. Two aggregates and a hand-over between them, while the SRS describes one life cycle.
2. One `Order` aggregate whose `PendingPayment` state is the reservation.
3. Ending reservations with one timer per reservation (`Task.Delay`) instead of a stored end time. Timers are lost on restart, so seats would stay held forever.

## Decision
Option 2, with a stored `ExpiresAtUtc`.
- `Order.Reserve` creates a `PendingPayment` order with one `OrderLine` per seat; each line copies the seat's price at that moment (BR-9), and `ExpiresAtUtc` is 10 minutes later.
- `Release` (US-5.3) and `Expire` (BR-2) both move the order to `Expired`; the SRS has no separate "released" state.
- `ReservationExpiryJob` (the polling pattern of ADR-0007) expires ended reservations every 5 seconds and frees their seats.
- Reserving a seat whose reservation ended a moment ago expires that reservation on the spot, so a customer never waits for the job (NFR-3: reserving uses the actual seat status). Both paths share `ReservationExpiry`.
- `ISeatAvailability` in `Booking.Contracts` lets the Catalog seat map treat an ended reservation as free at once.
- `Order.Version` is a concurrency token (ADR-0010), so a payment and an expiry of the same order cannot both win.

## Consequences
- One aggregate and one table for the whole life cycle; F6 and F7 add states and methods to it.
- The end time is data, so a restart loses nothing: the first run of the job catches up.
- Expired orders stay in the database as history; only their rows in `TakenSeats` are deleted.
- The seat map is exact rather than up to 5 seconds old, at the cost of one join per request. Caching for NFR-1 is a later concern.