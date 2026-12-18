# 6. Event lifecycle as a transition table

## Status
Accepted

## Context
F3: an event moves only Draft → Published → OnSale ⇄ SoldOut → Completed, with Cancelled from any state before Completed. Any other change must be rejected with a clear reason.

## Options
1. An `if` in every method that changes the status. Simple at first, but the rules are scattered.
2. One table of allowed transitions inside the `Event` aggregate. The whole diagram is in one place.
3. A state machine library (e.g. Stateless). Powerful, but a dependency for six states.

## Decision
Option 2. `Event.AllowedTransitions` lists the allowed next states. Every status change goes through `EnsureCanMoveTo`, which throws a `DomainException` ("An event cannot move from X to Y.") that the API returns as 400.

## Consequences
- The SRS diagram maps one-to-one to the table and to a single unit test theory.
- A new transition is one line in the table.
- Rules beyond the status (e.g. every seat covered before publishing) stay in the method that performs the transition.