\# ADR-0003: Simple user store with JWT instead of ASP.NET Core Identity



\## Context

F1 needs register, login and four roles (Customer, Organizer,

Gate Staff, Administrator). NFR-9 requires that passwords are never

stored in readable form.



\## Options

1\. ASP.NET Core Identity: proven and complete, but creates 7 tables

&#x20;  and many features we do not need (2FA, external logins, email

&#x20;  confirmation).

2\. Own small Users table + Microsoft's PasswordHasher (PBKDF2) +

&#x20;  JWT tokens.

3\. External identity provider (e.g. Keycloak): another container and

&#x20;  a lot of setup for no requirement in the SRS.



\## Decision

Option 2. We do not write our own hashing: we use Microsoft's

PasswordHasher. After login the API returns a JWT that carries the

user id and roles.



\## Consequences

\+ Small, fully understood code that covers F1 exactly.

\+ Passwords are hashed with a salted, slow algorithm (NFR-9).

\- Features like 2FA or account lockout would have to be built by us.

