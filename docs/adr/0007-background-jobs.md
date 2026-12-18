# 7. Opening and closing sales with a polling BackgroundService

## Status
Accepted

## Context
F3: sales open automatically at the scheduled time without manual action. BR-10: sales close automatically when the event starts. A restart must not make the system miss either moment.

## Options
1. `BackgroundService` + `PeriodicTimer` that asks the database every 10 seconds which events are due. Built in, no packages.
2. Hangfire: schedule one delayed job per event at publish time. Persistent and retried, but needs its own tables, and changing or cancelling an event means finding and deleting its job.
3. Quartz.NET: a trigger per event. Rich schedules we do not need.

## Decision
Option 1. `EventSalesScheduler` runs once at startup and then every 10 seconds. It opens sales for `Published` events whose `SalesOpenAtUtc` has passed, then closes sales (→ `Completed`) for `OnSale`/`SoldOut` events whose `StartsAtUtc` has passed. Status changes go through the domain methods `OpenSales` and `CloseSales`.

## Consequences
- Nothing is lost on restart: the schedule is the data itself, so the first run after a restart catches up.
- Idempotent: an event that is already `OnSale` is no longer picked up.
- Sales open or close up to 10 seconds late, which is acceptable.
- BR-10 is modelled as `OnSale`/`SoldOut` → `Completed` when the event starts, so an event cannot be cancelled after it starts.
- With several API instances, two schedulers could change the same event at once. Optimistic concurrency on `Event` (next step) makes the second save fail safely.