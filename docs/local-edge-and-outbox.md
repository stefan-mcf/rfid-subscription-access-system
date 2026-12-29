# Local decisions and event delivery

The on-site service keeps a local tag register and an outbox of events awaiting delivery. SQLite commits each event and its outbox row in one transaction. If the second write fails, the service rolls back both writes.

## Tag register updates

A site can miss a tag deletion during a network interruption. The next successful refresh deactivates any previously active tag missing from the complete register.

In the reference model, [TagSnapshotStore](../src/Rfid.ReferenceModel/TagSnapshotStore.cs) checks the full-snapshot flag and version, then builds a replacement dictionary. A duplicate tag stops the update before the current set changes. The [state tests](../tests/Rfid.ReferenceModel.Tests/StateControlTests.cs) cover omitted tags, older versions, partial updates and duplicate tags.

The [access engine](../src/Rfid.ReferenceModel/AccessDecisionEngine.cs) denies access if the entitlement has expired, the snapshot is missing or dated after the read, or a tag update is newer than the snapshot. An approval expires after 15 seconds or at the end of the entitlement, whichever comes first. The model leaves site-specific freshness rules to the installation.

## SQLite storage test

On 17 June 2026, the local API on the MC-Pi processed six synthetic reads against the on-site database. The test bypassed the reader and wash outputs.

| Check | Recorded result |
| :--- | :--- |
| **Access decisions** | Three approvals and three denials, including an unregistered tag. |
| **SQLite records** | Six distinct event IDs. Each event had a matching outbox entry. |
| **Delivery state** | All six entries remained pending. None had an upstream acknowledgement. |

## In-memory replay

Run `dotnet run --project src/Rfid.ReferenceModel -- --replay` and find `local_outbox`. Each of the four messages uses its decision ID as the `aggregate_ref`. A separate message ID identifies retries.

| Observation | What it means |
| :--- | :--- |
| **Message 001** | The first decision is still pending after one simulated attempt. Its output intent was suppressed. |
| **Message 002** | The simulated receiver acknowledges the denial one second after the event enters the outbox. The receipt confirms message delivery only. |
| **Messages 003 and 004** | The repeat denial and the unavailable field connection remain pending. |
| **Duplicate delivery** | Enqueueing an existing ID returns false. A second acknowledgement preserves the timestamp of the first. The tests also reject an acknowledgement before message creation. |

The [validator](../scripts/validate-public-repository.mjs) recomputes `payload_sha256` over each compact UTF-8 decision in the property order emitted by the CLI. UTC timestamps in those bytes use `+00:00`. The comparison with the [expected decisions](../examples/decisions.json) treats that offset and `Z` as equivalent.

The [outbox contract](../contracts/local-outbox.schema.json) defines pending, acknowledged and dead letter states. A matching receipt acknowledges the message. An unsuccessful attempt leaves it pending for retry.

The [reference outbox](../src/Rfid.ReferenceModel/LocalOutbox.cs) implements pending and acknowledged states in memory. Restarting the demo clears the messages.

[Architecture](architecture.md) · [Verification matrix](verification-matrix.md)
