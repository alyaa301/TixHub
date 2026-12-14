\# ADR-0004: Call handlers directly instead of using MediatR



\## Context

The course's Vertical Slice slides show Endpoint -> Mediator ->

Handler. Each of our features already lives in one file, and Minimal

APIs inject dependencies (DbContext, services) straight into the

handler method.



\## Options

1\. MediatR: pipeline behaviors for cross-cutting concerns, matches the

&#x20;  slides, but adds indirection and now needs a license key (v13+).

2\. No mediator: the endpoint calls the slice's Handle method directly.

&#x20;  Cross-cutting concerns use ASP.NET Core endpoint filters/middleware.



\## Decision

Option 2. The mediator is one way to build slices, not a requirement:

the core idea (everything a feature needs in one place) is kept.



\## Consequences

\+ Less code, F12 goes straight to the logic, easier to debug.

\+ No third-party license.

\- No pipeline behaviors; shared behavior must use endpoint filters.

\- If the same handler must be called from messages or jobs later,

&#x20; we may need to extract it into a class.

