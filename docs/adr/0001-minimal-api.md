\# ADR-0001: Minimal APIs instead of Controllers



\## Context

We need a way to expose HTTP endpoints. The SRS is organized by

features (F1, F2, ...), and the course recommends Vertical Slice

Architecture, where each feature lives in its own folder.



\## Options

1\. Controllers: familiar, but they tend to group many actions per

&#x20;  entity (one big EventsController), which works against slices.

2\. Minimal APIs: one small endpoint per feature, less code, slightly

&#x20;  lighter at runtime.



\## Decision

Minimal APIs. Each feature has one file with its endpoint and logic.

The endpoint stays thin: it only binds the request and returns the

result (as in the course's Vertical Slice slides).



\## Consequences

\+ A feature is easy to find, review and demo (one folder).

\+ Fits "one pull request per feature".

\- New to me, so a small learning cost.

