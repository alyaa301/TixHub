# 8. Modules talk through interfaces in their Contracts project

## Status
Accepted

## Context
US-1.3: an organizer assigns gate staff by email. Catalog must find the user and check the GateStaff role, but users live in the Identity module. NFR-12: modules are separated, and no module reads another module's tables.

## Options
1. Catalog queries `identity.Users` directly. Simple, but couples Catalog to Identity's tables and breaks NFR-12.
2. The organizer sends the user ID. Organizers do not know IDs, and the role still cannot be checked.
3. Identity publishes `IUserDirectory` in `TixHub.Modules.Identity.Contracts`; its `internal` implementation is registered in DI.
4. Catalog keeps its own copy of users, fed by events from Identity. Decoupled at runtime, but needs messaging we do not have yet.

## Decision
Option 3. Catalog depends only on `IUserDirectory` and `UserSummary` (ID, email, roles; never the password hash). The call is in-process and synchronous.

## Consequences
- Identity can change its tables freely as long as the contract keeps working.
- The role is read from the database, so a newly granted role works without a new login.
- Catalog needs Identity to be running in the same process. If modules are ever split into services, this interface becomes an HTTP or messaging call (option 4).