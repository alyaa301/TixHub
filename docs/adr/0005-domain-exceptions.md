# ADR-0005: Business rule violations as DomainException + ProblemDetails



## Context

Business rules must live inside the domain (aggregates), and F3 asks

that rejected actions return a clear reason.



## Options

1. Domain throws DomainException; one global handler maps it to a

   400 ProblemDetails response (the approach used in the course's DDD

   slides).

2. Domain returns a Result object (success/failure + reason) that

   every caller must check.



## Decision

Option 1. Endpoints stay thin; the rule and its message live in one

place.



## Consequences

+ Simple domain code and one consistent error format for the API.

- Exceptions are slower than return values; acceptable because rule

  violations are not on a hot path.

