# RFID Subscription and Access Platform

[![Validate](https://github.com/stefan-mcf/rfid-subscription-access-system/actions/workflows/validate.yml/badge.svg)](https://github.com/stefan-mcf/rfid-subscription-access-system/actions/workflows/validate.yml)

**Car wash access control with .NET, CODESYS and AWS**

The platform matches a vehicle’s RFID tag to its subscription and selects the wash program included in its plan. Customers manage their vehicles online. At the bay, a .NET service checks the tag against a local SQLite register. The operator sees the vehicle, its access decision and the controller’s status on a dashboard hosted on AWS.

The site service sends approved requests to a CODESYS programmable logic controller (PLC) over OPC UA. In a [manual field test](docs/case-study.md#manual-test-results), the PLC acknowledged the request. The recording showed **a pulse on the selected output**. The other wash outputs stayed off in the samples, and the controller still reported busy at the final check.

[Platform architecture](docs/architecture.md) · [CODESYS case study](docs/case-study.md) · [Run the demo](#run-the-synthetic-demo) · [Verification](docs/verification-matrix.md)

![The RFID reader and CODESYS PLC communicate with the on-site .NET service. AWS hosts the operator and customer applications.](assets/platform-flow.svg)

## RFID access and wash approval

| Stage | Control |
| :--- | :--- |
| **Tag assignment** | An operator [links a tag to a vehicle](assets/07-tag-assignment-and-claim-lookup.png). The [subscription service](docs/subscription-reconciliation.md) applies billing events in sequence so a late event cannot reverse a newer update. |
| **Tag detection** | A Pepperl+Fuchs reader reports the tag over Ethernet. The .NET worker on the Berghof MC-Pi Pro filters repeated reads while the vehicle stays in range. |
| **Local access** | The service checks the tag, subscription expiry and repeat lockout. It saves the event and a pending [outbox entry](docs/local-edge-and-outbox.md) in one SQLite transaction. |
| **Manual approval** | The API checks that the tag still matches the vehicle on the operator’s screen. It saves the request before queuing a command. |
| **Wash output** | The site checks for a busy controller, an active pulse or a fault. A CODESYS function block validates the program, times the output and reports the result. |

## CODESYS command handling

On 28 June 2026, the .NET service logged a successful command while an older PLC routine reported an aborted pulse. The older routine shared a status indicator with the new wash function block. When the block started a pulse, the older routine could mistake it for its own and apply its abort rule.

A change to the **Structured Text** logic restricted the older routine to pulses it had started. A repeat run recorded no abort. All wash outputs were off at the final check. The dashboard showed that another approval was unavailable.

![During the repeat test the selected output switched on and then off. The other outputs stayed off in the samples and the rig remained busy at the final check.](assets/controller-readback.svg)

The [field comparison](docs/case-study.md#manual-test-results) covers PLC signals. Confirming a completed wash requires a separate [equipment check](docs/field-safety-and-commissioning.md#operator-checks).

## AWS services and local storage

CloudFront routes customer and operator requests to ASP.NET Core on AWS App Runner. Aurora PostgreSQL stores [customer accounts](docs/customer-account-security.md), vehicle plans and tag assignments. Each site downloads a complete tag register. A successful refresh deactivates previously active tags missing from the new register.

The site collects queued commands when it sends a status report to the hosted API. A later report carries the result back to the dashboard. If the connection drops, [remote approvals](docs/architecture.md#operator-commands) have to wait. Local tag checks can continue against the last valid register.

![Operator dashboard showing an approved scan, the subscription tier, recent events and API and database status.](assets/06-operator-and-edge-access-decisions.png)

*This archived dashboard shows an approval for an active Premium plan and a denial for a registered tag without an active subscription. The separate [wash controls](assets/08-wash-controls-outputs-disabled.png) show Off mode with all four indicators off.*

| Check | Recorded result |
| :--- | :--- |
| **On-site SQLite** | [Six synthetic events](docs/local-edge-and-outbox.md#sqlite-storage-test) produced three approvals and three denials. All six messages were still pending at readback. |
| **Aurora migration** | The [cutover checks](docs/aurora-migration.md) counted 2,515 events in each database. All 284 application checks and 20 broker checks passed. |
| **Cold start** | After retirement of the original RDS instance, Aurora took **15.65 seconds** to resume in the recorded test. The local tag lookup avoids that wait. |

## Run the synthetic demo

Run the in-memory model with the [.NET 10 SDK](global.json) at the repository root. It uses synthetic tags and has no AWS or PLC connection.

```bash
dotnet run --project src/Rfid.ReferenceModel
```

The first tag qualifies for program 2. The [decision](examples/decisions.json) reads `"decision": "allow"`. The matching [output intent](examples/output-intents.json) records `"actuation_permitted": false` with reason `dry_run_only`.

Replay all four reads and run the behavioural tests.

```bash
dotnet run --project src/Rfid.ReferenceModel -- --replay
dotnet test Rfid.SubscriptionAccess.Reference.slnx
```

![The approval expires after 15 seconds. The same tag returns 65 seconds after approval, inside the 120-second lockout.](assets/access-window.svg)

| Elapsed time | Result in the [replay](src/Rfid.ReferenceModel/Program.cs) |
| :--- | :--- |
| **0 seconds** | The first approval lasts 15 seconds. The [output planner](src/Rfid.ReferenceModel/OutputIntentPlanner.cs) suppresses the request two seconds after approval. |
| **60 seconds** | The [access engine](src/Rfid.ReferenceModel/AccessDecisionEngine.cs) returns `unknown_tag` for an unregistered tag. |
| **65 seconds** | The first tag returns. Its approval has expired, but the two-minute lockout still applies. The result is `repeat_lockout`. |
| **120 seconds** | The simulated controller connection drops. The engine returns `field_path_unavailable` before checking the third tag’s overdue subscription. |

## Repository checks

With Node.js 24 or later and the .NET SDK installed, run the model and contract checks used by [GitHub Actions](.github/workflows/validate.yml).

```bash
npm ci
npm run validate:all
```

The [access tests](tests/Rfid.ReferenceModel.Tests/AccessDecisionEngineTests.cs) check the exact lockout boundary. The [planner tests](tests/Rfid.ReferenceModel.Tests/OutputIntentPlannerTests.cs) reject a request that arrives exactly at expiry. The [validator](scripts/validate-public-repository.mjs) compares two replays byte for byte and checks the results against [seven JSON contracts](docs/verification-matrix.md#contract-map).

## Review in 2, 5 or 15 minutes

| Time | Review path |
| :--- | :--- |
| **2 minutes** | Locate the PLC in the [system diagram](assets/platform-flow.svg) and compare the [output signals](#codesys-command-handling) before and after the pulse. |
| **5 minutes** | Check which routine [controls the pulse](docs/case-study.md#pulse-ownership) and what the [local database test](docs/local-edge-and-outbox.md#sqlite-storage-test) recorded. |
| **15 minutes** | [Run the replay](#run-the-synthetic-demo), inspect the [state tests](tests/Rfid.ReferenceModel.Tests/StateControlTests.cs) and review the [Aurora cutover](docs/aurora-migration.md). |

## Evidence and reuse

The [field observations and application captures](docs/evidence.md) document the delivered project. The [October delivery confirmation](docs/current-status.md) came from the project owner. Billing examples use Stripe sandbox. The operational software, PLC project and site configuration remain private.

[Verification matrix](docs/verification-matrix.md) · [Publication scope](docs/publication-boundary.md) · [Proprietary licence](LICENSE)
