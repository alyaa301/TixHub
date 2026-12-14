\# ADR-0002: Modular monolith



\## Context

NFR-12 requires clearly separated areas, where changing one area's

storage does not force changes in another. I am one developer with

one week, and NFR-11 requires the whole system to start with one

command.



\## Options

1\. One normal project (all tables in one DbContext): fastest, but any

&#x20;  code can read any table, so it breaks NFR-12.

2\. Microservices (one service per area): strong separation, but many

&#x20;  deployables, databases and network failures. Too much for one week,

&#x20;  and the SRS does not need separate deployment.

3\. Modular monolith: one application, split into modules. Each module

&#x20;  owns its own tables and talks to others only through events or

&#x20;  small public contracts.



\## Decision

Modular monolith with these modules: Identity, Catalog, Booking,

Payments, Notifications, Reporting, CheckIn.



\## Consequences

\+ One application to run, debug and demo.

\+ Real boundaries: each module has its own database schema.

\- Nothing physically stops a module from reading another module's

&#x20; tables; we must enforce it with tests and code review.

