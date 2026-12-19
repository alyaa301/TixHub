# 11. Simulators for the payment gateway and the messaging provider

## Status
Accepted

## Context
TixHub must take payments and send emails and SMS, but the course gives no real payment gateway or messaging provider. The SRS asks for simulators that behave like real ones: slow answers, declined payments, technical errors and timeouts. TixHub's own guarantees (never charge twice, refund a payment that arrives after the reservation expired, a slow gateway must not slow other customers) can only be tested against a partner that really fails.

## Options
1. Fake classes inside the TixHub process. Simple, but calls never cross the network, so timeouts, retries and HTTP errors are never exercised.
2. A mocking tool such as WireMock. Real HTTP, but scripted answers cannot keep state, so idempotency and refunds of earlier charges cannot be simulated.
3. Two small ASP.NET Core services of our own, called over HTTP like the real systems.

## Decision
Option 3. `TixHub.Simulators.Payment` (port 5101) and `TixHub.Simulators.Messaging` (port 5102) are separate projects with their own Dockerfiles and run in `docker-compose.yml` next to the API. They do not reference any TixHub module.

- Every delay and failure rate is a setting in `SimulatorOptions`. The defaults are the SRS numbers; any of them can be overridden with `Simulator__*` environment variables, for example `Simulator__TimeoutRate=0` for a fast demo or `Simulator__DeclineRate=1` to show a decline.
- Records are kept in memory (`PaymentLedger`, `MessageLog`) and can be read back with `GET /charges`, `GET /refunds` and `GET /messages?recipient=`, so tests and the demo can check what really happened.
- Payment: every charge and refund needs an `Idempotency-Key` header. Repeating a key returns the first answer with `Idempotent-Replayed: true`; the same key with a different request returns 422. A lock makes concurrent duplicates safe.
- Payment timeout: the charge is recorded first and then the answer hangs. This is the hardest real case: TixHub cannot tell from the timeout whether the customer was charged, and must retry with the same key instead of creating a second charge.
- Messaging has no idempotency key, like many real providers. A failed send is not recorded. Not sending a notification twice (NFR-5) is TixHub's responsibility, not the provider's.

## Consequences
- TixHub's payment and notification code is tested against real network failures, both in integration tests and in load tests.
- Records disappear when a simulator restarts. That is acceptable for a simulator and keeps it simple.
- The simulators are extra processes to run, but `docker compose up` starts everything with one command (NFR-11).
- Open question for M2: a message whose answer is lost may have been sent. TixHub will aim for at-least-once delivery with a record of what was sent, and accepts a rare duplicate rather than a lost ticket email.