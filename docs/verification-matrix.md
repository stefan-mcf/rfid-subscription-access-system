# Verification matrix

The [claim matrix](../verification/claim-matrix.json) lists the supporting records for 12 published claims. Automated checks cover the public model and examples. The site observations and migration counts come from earlier project records.

| Evidence | Scope |
| :--- | :--- |
| **Validated locally** | Access decisions, ordered event processing, complete tag replacement, repeat-safe acknowledgements and output suppression. See RFID-001, RFID-002, RFID-004, RFID-005 and RFID-006. |
| **Demonstrated** | The [historical captures](evidence.md) show customer states, operator assignment and tag lookup. See RFID-003 and RFID-007. |
| **Demonstrated on site** | [Local SQLite writes](local-edge-and-outbox.md#sqlite-storage-test) used synthetic inputs. The [manual field comparison](case-study.md) covers PLC acknowledgement and observed wash outputs. See RFID-011 and RFID-012. |
| **Validated at migration** | [Event counts, hosted reads and writes, recovery settings, idle capacity and cold start](aurora-migration.md). See RFID-008. |
| **Owner confirmed** | [Project owner’s delivery confirmation](current-status.md). See RFID-009. |
| **Excluded** | Live charging, approved pricing, client revenue and savings. See [publication scope](publication-boundary.md) and RFID-010. |

## Contract map

The [CLI](../src/Rfid.ReferenceModel/Program.cs) reads the subscription events, tag snapshot and RFID observations. It computes the other four sets of records. The [validator](../scripts/validate-public-repository.mjs) checks both inputs and results against JSON Schema 2020-12.

| Contract and examples | Check |
| :--- | :--- |
| [Subscription changes](../contracts/subscription-state-change.schema.json) · [Events](../examples/subscription-state-changes.json) | Project the two ordered events for the same vehicle. The latest state must agree with the snapshot. |
| [Tag snapshot](../contracts/tag-snapshot.schema.json) · [Tags](../examples/tag-snapshots.json) | Accept a complete version with unique tag IDs. |
| [RFID read](../contracts/rfid-read.schema.json) · [Reads](../examples/rfid-reads.json) | Four ordered observations have unique sequences. The fixture also sets the time of the field outage. |
| [Decision](../contracts/access-decision.json) · [Results](../examples/decisions.json) | Match each read to the corresponding tag, timestamp and decision. Denials carry no program or validity window. |
| [Output intent](../contracts/output-intent.schema.json) · [Intents](../examples/output-intents.json) | All four dry-run requests stay suppressed. A denial takes precedence over the mode when choosing the reason. |
| [Local outbox](../contracts/local-outbox.schema.json) · [Messages](../examples/local-outbox.json) | Match message order, decision ID, payload digest and acknowledgement state. |
| [Wash event](../contracts/wash-event.json) · [Trace](../examples/wash-events.json) | The first read, decision and simulated rejection share one correlation ID. |

## Application test coverage

A separate local run against the operational application passed **56 selected tests**. These tests used simulated reader and service responses, test accounts and local storage. The application suite remains private. The public commands below run the reference model.

| Area | Tests passed | Selected cases |
| :--- | ---: | :--- |
| [Local storage](local-edge-and-outbox.md) | 20 | Reopen SQLite, remove an omitted tag, roll back a failed refresh and retain an unacknowledged message. |
| [Wash approval](field-safety-and-commissioning.md) | 17 | Block a busy PLC, missing controller variables and a failed intent write. Check that viewing dashboard status cannot start a wash. |
| [Reader and output worker](architecture.md#reader-interfaces) | 7 | Filter repeat reads, wait through a brief loss of detection and return a previous result for a duplicate command. |
| [Customer accounts](customer-account-security.md) | 5 | Recover an interrupted checkout, reuse a reservation, preserve newer billing state, assign a tag and reject another customer’s billing request. |
| [Billing and site management](architecture.md#site-management) | 7 | Handle a repeated invoice and same-second subscription changes, reject a stale result, assemble a package and catch a bad checksum or oversized package. |

## Reproduce the checks

Use Node.js 24 or later and the [.NET 10 SDK](../global.json). Run `npm ci` at the repository root.

| Command | What runs |
| :--- | :--- |
| `npm run validate` | Schemas, fixtures, cross-record checks, claim references, local links and section references, asset integrity and checks for common private identifiers. |
| `npm run validate:dotnet` | Release build and state-transition tests with warnings treated as errors. |
| `npm run validate:all` | Both sets of checks plus the default demo and two full replays. The replays must match byte for byte and agree with the seven example files. |

The [workflow](../.github/workflows/validate.yml) runs on pull requests and pushes to `main` and preview branches. It includes an npm dependency audit. The [state tests](../tests/Rfid.ReferenceModel.Tests/StateControlTests.cs) exercise in-memory acknowledgements. Restart recovery requires the site runtime.
