# Local decisions and event delivery

The site has two different connections to manage. A lost controller connection blocks the output path. A lost connection to the hosted service interrupts remote approvals and tag updates. The deployed service keeps the current tag snapshot and pending messages in SQLite. The public model uses in-memory collections, so restarting it resets the state.

## Replacing the tag list

A site can miss a deletion when it receives only changes. The next complete snapshot repairs that gap because every tag must appear in the replacement set to retain access.

[TagSnapshotStore](../src/Rfid.ReferenceModel/TagSnapshotStore.cs) checks the full-snapshot flag and version, then builds a replacement dictionary. A duplicate tag stops the update before the current set changes. The [state tests](../tests/Rfid.ReferenceModel.Tests/StateControlTests.cs) check omission, a repeated or older version, a partial update and a duplicate tag.

A locally cached entitlement still expires. The public engine rejects a missing or future snapshot, a future tag update and an expired entitlement. The deployed site also applies its own freshness and commissioning policy. The public model has no site-specific maximum offline duration.

## Checking local storage on the controller

On **17 June 2026**, six synthetic observations entered the local API on the MC-Pi. This exercise used the on-site SQLite database. It bypassed the physical reader and the wash outputs.

| Check | Recorded result |
| :--- | :--- |
| **Access decisions** | Three approvals and three denials, including an unregistered tag. |
| **SQLite records** | Six distinct event IDs. Each event had a matching outbox entry. |
| **Delivery state** | All six entries remained pending. None had an upstream acknowledgement. |

The SQLite service writes each event and its outbox row in a single transaction. This prevents a committed event from losing its delivery record if the second write fails. The check established local storage. Confirming an upload would require evidence from the receiver.

## Follow a message through the outbox

The public replay uses a separate set of four reads in memory.

Run `dotnet run --project src/Rfid.ReferenceModel -- --replay` and find `local_outbox`. The four messages use the decision ID as their `aggregate_ref`. Each has a separate message ID so the receiver can identify a retry.

| Observation | What it means |
| :--- | :--- |
| **Message 001** | The first decision is still pending after one simulated attempt. Its output intent was suppressed. |
| **Message 002** | The simulated receiver acknowledges the denial one second after the event enters the outbox. This receipt says nothing about the controller. |
| **Messages 003 and 004** | The repeat denial and the unavailable field connection remain pending. |
| **Duplicate delivery** | Enqueueing an existing ID returns false. A second acknowledgement preserves the timestamp of the first. The tests also reject an acknowledgement before message creation. |

The [validator](../scripts/validate-public-repository.mjs) recomputes `payload_sha256` over each compact UTF-8 decision in the property order emitted by the CLI. UTC timestamps in those bytes use `+00:00`. The comparison with the [expected decisions](../examples/decisions.json) treats that offset and `Z` as equivalent.

## Recovery scope

The [outbox contract](../contracts/local-outbox.schema.json) defines pending, acknowledged and dead letter states. A matching receipt acknowledges the message. An unsuccessful attempt leaves it pending for retry. The local storage exercise covered pending messages only.

The [reference outbox](../src/Rfid.ReferenceModel/LocalOutbox.cs) implements pending and acknowledged states only. Its tests cover message identity and acknowledgement order. Testing transport retries, durable recovery after a restart or controller behaviour requires the corresponding runtime.

[Architecture](architecture.md) · [Verification matrix](verification-matrix.md)
