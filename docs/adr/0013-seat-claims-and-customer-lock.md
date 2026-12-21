# 13. A primary key keeps seats unique; a database lock enforces the per-customer limit

## Status
Accepted

## Context
BR-1: a seat belongs to at most one active reservation or confirmed order, "at any moment and under any load". NFR-2: of 100 customers reserving the same seat at once, exactly one succeeds and the others get a conflict. BR-3: a customer holds at most 6 seats per event, "including when the same customer sends several requests at once". Checking in code and then saving is a race: two requests can both see a seat (or a count) as free and both save.

## Options
1. Check in code only. Broken under concurrency.
2. A lock in the API process (`lock`, `SemaphoreSlim`). Works for one instance only; scaling out (M4) breaks it.
3. Serializable transactions. Correct, but range locks and deadlocks slow down every customer, not only the competing ones (NFR-7).
4. Let the database decide:
   - BR-1: a `TakenSeats` table whose primary key is `(EventId, SeatId)`. Taking a seat is an insert; the second insert of the same seat fails.
   - BR-3: `sp_getapplock` on the key `booking:{customerId}:{eventId}`, held until the transaction ends.

## Decision
Option 4.
- `ReserveSeats` checks `TakenSeats` first so the usual answer names the unavailable seats, then inserts the order and its `TakenSeats` rows in one `SaveChanges`. If another customer won the race, SQL Server refuses the duplicate key (error 2627; 1205 for a deadlock between overlapping requests), the transaction rolls back, and the customer gets 409 with the seats that are now taken. Nothing is reserved (all or nothing).
- For BR-3 the lock is pessimistic but narrow: only requests of the same customer for the same event wait for each other, and only for one short transaction. The domain (`Order.Reserve`) decides with the count of seats the customer already holds.
- Releasing or expiring a reservation deletes its `TakenSeats` rows in the same `SaveChanges` that changes the order.

## Consequences
- BR-1 holds whatever the load or the number of API instances; an integration test sends 100 parallel reservations for one seat and expects exactly one 201 and 99 409s.
- Customers competing for different seats never wait for each other.
- The lock is SQL Server specific; moving to another database means replacing one method.
- Two integration tests protect the two mechanisms: removing the lock or the duplicate-key handling makes them fail.