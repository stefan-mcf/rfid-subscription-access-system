# RFID Subscription and Access Platform

[![Validate](https://github.com/stefan-mcf/rfid-subscription-access-system/actions/workflows/validate.yml/badge.svg)](https://github.com/stefan-mcf/rfid-subscription-access-system/actions/workflows/validate.yml)

**Subscription access for a car wash, built with .NET, AWS and a local RFID service**

An RFID reader can pick up the same vehicle several times as it enters a wash bay. A subscription gives the vehicle access, but each new signal could trigger a second wash if the site treated it as a new request.

The site service checks the vehicle’s entitlement, the controller state and the time since the last approval. In the [synthetic replay](#run-the-synthetic-demo), the first read qualifies for **program 2**. The same tag returns **65 seconds later**. The first decision has expired, but the two-minute lockout still applies. Dry-run mode keeps every equipment output disabled.

[Engineering case study](docs/case-study.md) · [Architecture](docs/architecture.md) · [Run the demo](#run-the-synthetic-demo) · [Verification](docs/verification-matrix.md)

## The access decision

The first approval lasts up to **15 seconds** or until the entitlement expires, whichever comes first. A separate timer prevents the reader from approving the same tag again while the vehicle is still in range. The reference model starts this timer when it grants access, even in dry-run mode.

![The first approval expires at 15 seconds. A second read at 65 seconds falls inside the 120-second lockout.](assets/access-window.svg)

| Elapsed time | What the local service decides |
| :--- | :--- |
| **0 seconds** | An active tag qualifies for program 2. Two seconds later, the output planner records `dry_run_only`. |
| **60 seconds** | A different tag has no entry in the local snapshot. Access is denied with `unknown_tag`. |
| **65 seconds** | The first tag returns inside the lockout. The service records `repeat_lockout`. |
| **120 seconds** | The field connection is unavailable. The service records `field_path_unavailable` before checking the third tag’s subscription. |

## Run the synthetic demo

From the repository root, use the [.NET 10 SDK](global.json). No reader, controller, provider account or credentials are required.

```bash
dotnet run --project src/Rfid.ReferenceModel
```

Look for `"decision": "allow"` and `"actuation_permitted": false` in the JSON for `demo-decision-001`. The [output record](examples/output-intents.json) shares the decision ID and expiry time. The first records the vehicle’s eligibility. The second records why the site withheld the command.

**Replay all four reads** and run the behavioural tests.

```bash
dotnet run --project src/Rfid.ReferenceModel -- --replay
dotnet test Rfid.SubscriptionAccess.Reference.slnx
```

The [replay](src/Rfid.ReferenceModel/Program.cs) reads the subscription events, full tag snapshot and reader observations. It computes the decisions, output intents, outbox messages and the first read’s event history. One simulated receipt acknowledges the second message. The other three remain pending in memory.

## What the operator sees

The operator can check the vehicle, tag assignment and reason for the latest decision alongside the reader and controller status. This helps distinguish a billing issue from a local connection fault.

![Historical operator dashboard with vehicle context, tag reads and recent access decisions.](assets/06-operator-and-edge-access-decisions.png)

*Historical application capture. The [output controls](assets/08-wash-controls-outputs-disabled.png) show where the operator can check whether a command is possible. The public demo runs in a terminal.*

## Platform design

The hosted service owns accounts and subscriptions. Reader timing, repeat protection and the controller interface stay at the site. The deployed edge service stores the tag snapshot and pending events in SQLite. The public .NET model exercises those state changes in memory.

| Engineering decision | Implementation and verification |
| :--- | :--- |
| **Reconcile billing events** | [SubscriptionProjection](src/Rfid.ReferenceModel/SubscriptionProjection.cs) applies an event once and rejects older sequences. The [sandbox workflow](docs/subscription-reconciliation.md) covers signed delivery and event ordering. |
| **Remove revoked tags** | [TagSnapshotStore](src/Rfid.ReferenceModel/TagSnapshotStore.cs) checks the replacement set before switching versions. A tag missing from the new set loses local access. |
| **Handle repeated reads** | [AccessDecisionEngine](src/Rfid.ReferenceModel/AccessDecisionEngine.cs) checks the field connection, busy state, entitlement and lockout. [Tests](tests/Rfid.ReferenceModel.Tests/AccessDecisionEngineTests.cs) cover expiry and the exact lockout boundary. |
| **Separate permission from output** | [OutputIntentPlanner](src/Rfid.ReferenceModel/OutputIntentPlanner.cs) rejects expired decisions and suppresses requests in dry-run mode. [Tests](tests/Rfid.ReferenceModel.Tests/OutputIntentPlannerTests.cs) also exercise the commissioning check. |
| **Recover from delayed delivery** | [LocalOutbox](src/Rfid.ReferenceModel/LocalOutbox.cs) keeps a stable message ID. [State tests](tests/Rfid.ReferenceModel.Tests/StateControlTests.cs) show what happens when a message or acknowledgement arrives twice. |

### Moving PostgreSQL to Aurora

The original database had no connections for **152 of 168 observed hours**. The hosted service moved to private Aurora Serverless v2. The [migration record](docs/aurora-migration.md) reports **2,515 matching event records** and **284 of 284 application checks** passing. The first cold resume after retirement of the original instance took **15.65 seconds**. A tag read at the wash bay does not wait for that database to wake up.

## Verify the repository

With Node.js 24 or later and the .NET SDK installed, run the full check from the repository root.

```bash
npm ci
npm run validate:all
```

The [validator](scripts/validate-public-repository.mjs) compares two replays byte for byte and checks the results against [seven JSON contracts](docs/verification-matrix.md#contract-map) and their examples. It also checks the screenshot hashes, documentation links and [claim matrix](verification/claim-matrix.json).

## Review guide

| Time | Where to start |
| :--- | :--- |
| **2 minutes** | Follow the [four reads](#the-access-decision) and compare the [operator view](#what-the-operator-sees) with the [disabled outputs](assets/08-wash-controls-outputs-disabled.png). |
| **5 minutes** | [Run the demo](#run-the-synthetic-demo) and trace the first decision through the [local outbox](docs/local-edge-and-outbox.md). |
| **15 minutes** | Run the full check, inspect the [failure cases](docs/case-study.md) and review the [Aurora cutover](docs/aurora-migration.md). |

The [delivery record](docs/current-status.md) contains the project owner’s confirmation from 24 October 2026. The public package includes synthetic data and [historical captures](docs/evidence.md). Billing examples use Stripe sandbox. Physical acceptance records, operational source and site configuration remain private.

[Publication scope](docs/publication-boundary.md) · [Licence](LICENSE)
