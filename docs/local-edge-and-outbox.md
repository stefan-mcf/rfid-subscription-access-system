# Local decisions and event delivery

The on-site service keeps a local tag register and an outbox of events awaiting delivery. SQLite commits each event and its outbox row in one transaction. If the second write fails, the service rolls back both writes.

## Tag register updates

A subscription can lapse while the site has no connection to AWS. The service checks the expiry stored with the local registration. Once that time passes, it denies access. An early suspension or a new renewal can take effect at the bay only after a successful refresh.

The site downloads a complete register and writes it to SQLite in batches within one transaction. The update tracks the tag IDs it has seen. Once all batches have been written, the service deactivates previously active tags missing from the new set.

| Condition | Local result |
| :--- | :--- |
| **Download fails** | The service keeps the existing register and the time of the last successful refresh. |
| **A later batch fails** | SQLite rolls back the earlier writes in the same transaction. The service records no successful refresh. |
| **A tag becomes inactive** | The existing row receives the new status. The next read can report that the tag is registered but has no active subscription. |
| **A tag disappears** | The service deactivates its local record during the successful refresh. An old copy cannot keep granting access. |

A registered tag qualifies locally if it is active and any recorded expiry lies in the future. The separate [wash approval](field-safety-and-commissioning.md#operating-modes) checks the vehicle at the bay and the controller.

## Public snapshot model

In the reference model, [TagSnapshotStore](../src/Rfid.ReferenceModel/TagSnapshotStore.cs) checks the full-snapshot flag and version, then builds a replacement dictionary. A duplicate tag stops the update before the current set changes. The [state tests](../tests/Rfid.ReferenceModel.Tests/StateControlTests.cs) cover omitted tags, older versions, partial updates and duplicate tags.

The [access engine](../src/Rfid.ReferenceModel/AccessDecisionEngine.cs) denies access if the entitlement has expired, the snapshot is missing or dated after the read, or a tag update is newer than the snapshot. An approval expires after 15 seconds or at the end of the entitlement, whichever comes first. The model leaves site-specific freshness rules to the installation.

## SQLite storage test

The [site storage test](evidence.md#site-observations) sent six synthetic reads to the local API on the MC-Pi. The test bypassed the reader and wash outputs.

| Check | Recorded result |
| :--- | :--- |
| **Access decisions** | Three approvals and three denials, including an unregistered tag. |
| **SQLite records** | Six distinct event IDs. Each event had a matching outbox entry. |
| **Delivery state** | All six entries remained pending. None had an upstream acknowledgement. |

## Pending events and retries

A tag refresh and a delivery receipt update different records. An event stays pending when the site downloads a new register or the receiver fails to respond. The local worker records a failed attempt against the message so it remains available for a retry.

The application tests reopen the SQLite database in a second application instance and check that the event and pending message remain. A duplicate event ID cannot create a second outbox row. The delivery tests use a mock receiver. The on-site observations above end before any upstream acknowledgement.

## In-memory replay

Run `dotnet run --project src/Rfid.ReferenceModel -- --replay` and find `local_outbox`. Each of the four messages uses its decision ID as the `aggregate_ref`. The outbox uses a separate message ID to recognise duplicate submissions and match acknowledgements.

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
