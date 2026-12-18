# 10. Optimistic concurrency with a version token on the Event aggregate

## Status
Accepted

## Context
Two changes to the same event can run at the same moment: an organizer changing ticket prices while the sales scheduler opens sales (ADR-0007), or the same organizer in two browser tabs. Each request loads the event, checks the rules and saves. Without protection, the second save overwrites the first, and a rule such as "prices cannot change once sales are open" can be broken even though each request passed its own check (lost update).

## Options
1. No protection (last write wins). Simple, but rules can be broken silently.
2. Pessimistic locking: lock the row while a request works on it. No conflicts, but requests wait for each other, which does not fit the load targets in NFR-1.
3. SQL Server `rowversion`. Automatic, but it changes only when the `Events` row itself is updated. Assigning gate staff or replacing ticket categories writes only child tables, so those conflicts would be missed.
4. A `Guid Version` concurrency token that the aggregate replaces in every method that changes it.

## Decision
Option 4. `Event.Version` is configured with `IsConcurrencyToken()`. Every state-changing method ends with `MarkChanged()`, which sets a new version. EF Core adds `WHERE Version = @original` to the update; if another request saved first, no row matches and `DbUpdateConcurrencyException` is thrown. `ConcurrencyExceptionHandler` turns it into **409 Conflict** with a "load it again and retry" message. The scheduler logs the conflict and tries again on its next run, which is safe because it is idempotent.

## Consequences
- Conflicts are detected for every change to the aggregate, including changes to child rows only.
- No locks are held, so reads and unrelated writes are never blocked.
- Every new method on `Event` must call `MarkChanged()`. `EventVersionTests` fails if one is forgotten, and `ConcurrencyTests` proves the conflict with two `DbContext`s on a real database.
- The same pattern will protect seats in M2, where NFR-2 requires exactly one of 100 concurrent reservations of a seat to succeed.