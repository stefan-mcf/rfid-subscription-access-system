# RFID Subscription and Access Platform

[![Validate](https://github.com/stefan-mcf/rfid-subscription-access-system/actions/workflows/validate.yml/badge.svg)](https://github.com/stefan-mcf/rfid-subscription-access-system/actions/workflows/validate.yml)

**Car wash access control with .NET, CODESYS and AWS**

The platform recognises a vehicle at the wash bay, checks its subscription and selects the wash program included in the plan. Customers manage vehicles and billing online. An operator assigns each RFID tag and can see which vehicle is present, why access was granted or denied and whether the equipment is ready.

The **Berghof MC-Pi Pro** runs the .NET reader service, the local access API and the **CODESYS** runtime on the same industrial controller. During an internet outage the site can still check tag registrations and expiry times in SQLite. The hosted application needs a connection to the site to issue manual or automatic wash requests.

[Platform architecture](docs/architecture.md) · [CODESYS case study](docs/case-study.md) · [Run the demo](#run-the-synthetic-demo) · [Verification](docs/verification-matrix.md)

![The RFID reader and CODESYS PLC communicate with the on-site .NET service. AWS hosts the operator and customer applications.](assets/platform-flow.svg)

## RFID access and wash approval

| Component | Responsibility |
| :--- | :--- |
| **Customer account** | One [verified account](docs/customer-account-security.md) can hold several vehicles. Each has its own plan, billing state and tag assignment. If checkout loses its connection, a retry can [recover the original session](docs/customer-account-security.md#checkout-recovery). |
| **Subscription service** | A paid subscription can still be awaiting a tag. The operator [looks up the claim and assigns the tag](assets/07-tag-assignment-and-claim-lookup.png). The service [reconciles subsequent billing events](docs/subscription-reconciliation.md) with the assigned tag. |
| **RFID reader** | A Pepperl+Fuchs reader reports the tag over Ethernet. The [reader worker](docs/architecture.md#reader-interfaces) associates the observation with a bay and reader, filters repeated reports and tracks when the tag leaves range. |
| **Local access service** | An active, unexpired registration qualifies for access. The service records the decision and a pending message in [one SQLite transaction](docs/local-edge-and-outbox.md). |
| **Operator dashboard** | In manual mode, the API rechecks the tag on screen against the one at the bay. It checks the repeat lockout and saves the request before queuing a command. |
| **Wash controller** | The edge service exchanges numbered requests with a CODESYS programmable logic controller (PLC) over OPC UA. The PLC checks the program, times the output pulse and reports the result. |

## CODESYS command handling

The standard .NET build required a newer C library than the MC-Pi provided. The [edge deployment](docs/architecture.md#controller-runtime) ran the API and reader worker in an Alpine Linux environment for ARMv7. CODESYS retained control of the physical outputs on the host.

A vehicle can sit within range of the antenna for the entire approval process. The reader may report the same tag repeatedly or briefly lose sight of it. The .NET worker waits for a sustained absence before clearing the displayed vehicle. A brief gap in detection does not clear the **bay lockout** for that tag.

In [automatic mode](docs/field-safety-and-commissioning.md#operating-modes), the hosted application evaluates the current vehicle each time the site reports its status. For both manual and automatic requests, the edge service checks the controller again before sending the command. A busy controller, a fault or an outstanding pulse blocks the request.

| Signal | Interpretation |
| :--- | :--- |
| **Application command ID** | Associates a dashboard approval with the result returned by the site. If a result goes missing in transit, the running worker can recognise a repeated command and return its saved result. |
| **PLC sequence number** | Identifies a new request across repeated PLC scans. The service checks the accepted and rejected sequences before reporting the outcome. |
| **Output readback** | Shows which signal went active and whether it returned to off. The rig can remain busy after the pulse ends. |

In a [manual field test](docs/case-study.md#manual-test-results), the service logged a successful request while an older PLC routine reported an abort. The older routine shared a status indicator with the wash function block, so it could abort a pulse that the block had started. The **Structured Text** change restricted the abort rule to the older routine’s own pulses.

![During the repeat test the selected output switched on and then off. The other outputs stayed off in the samples and the rig remained busy at the final check.](assets/controller-readback.svg)

In the repeat run, the selected output was active in **1 of 79 samples**. The other outputs stayed off in every sample. The older routine reported no abort. Confirming a completed mechanical cycle requires a separate [equipment check](docs/field-safety-and-commissioning.md#operator-checks).

## AWS services and local storage

Amazon CloudFront routes customer and operator requests to **ASP.NET Core on AWS App Runner**. Aurora PostgreSQL holds the account, subscription and tag records. When a subscription changes, the application can ask the site to refresh its register.

### Tag updates and event delivery

The site downloads a complete tag register. After a successful download, the service deactivates any previously active tag absent from the new register. If the download or a database write fails, the site keeps the previous register and its expiry times.

Each local decision creates an [outbox entry](docs/local-edge-and-outbox.md#sqlite-storage-test). A failed delivery leaves the message available for retry. Updating the register leaves pending messages untouched.

### Site monitoring and recovery

The site sends an outbound status report with reader health, controller readiness and completed commands. The hosted API can return queued requests in its response. In one [recorded fault](docs/case-study.md#controller-availability), those reports continued while the OPC UA client could no longer read the required controller variables. The dashboard showed the site online and wash output unavailable.

![Operator dashboard showing an approved scan, the subscription tier, recent events and API and database status.](assets/06-operator-and-edge-access-decisions.png)

*This archived dashboard shows an approval for an active Premium plan and a denial for a registered tag without an active subscription. The [wash controls](assets/08-wash-controls-outputs-disabled.png) show Off mode with all four indicators off.*

The [site management service](docs/architecture.md#site-management) lets operators collect health reports, request a tag refresh and verify software packages. Each job has a time limit and an identifier for the current attempt. A late result from an earlier attempt cannot overwrite a newer one.

### Database capacity

The original RDS PostgreSQL instance had no connections for **152 of 168 observed hours**. Aurora Serverless v2 could pause during idle periods. A local tag lookup can finish while the hosted database is still resuming.

| Engineering check | Recorded result |
| :--- | :--- |
| **On-site storage** | [Six synthetic reads](docs/local-edge-and-outbox.md#sqlite-storage-test) produced three approvals and three denials on the MC-Pi. Each event had a matching pending message. |
| **Database migration** | The [cutover checks](docs/aurora-migration.md) counted 2,515 events in each database. All 284 application checks and 20 broker checks passed. |
| **Idle recovery** | Aurora reached zero capacity units and took **15.65 seconds** to resume in the recorded cold start. Hosted requests could incur that delay. |

## Run the synthetic demo

The public .NET model runs in memory with synthetic tags. It needs the [.NET 10 SDK](global.json) and makes no AWS, reader or PLC connection. Run the following at the repository root.

```bash
dotnet run --project src/Rfid.ReferenceModel
```

The first vehicle qualifies for **program 2**. The [access decision](examples/decisions.json) reads `"decision": "allow"`. The [output intent](examples/output-intents.json) records `"actuation_permitted": false` with reason `dry_run_only`.

The replay uses a 15-second approval window and a two-minute lockout per tag. The site installation applies its lockout at the bay. Run all four reads and the behavioural tests.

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

Follow `demo-decision-001` in the [event trace](examples/wash-events.json) to see the read, the approval and the suppressed command. The [outbox](examples/local-outbox.json) still lists that approval as pending. The only simulated receipt belongs to the second read, which the access engine denied.

## Repository checks

With Node.js 24 or later and the .NET SDK installed, run the model and contract checks used by [GitHub Actions](.github/workflows/validate.yml).

```bash
npm ci
npm run validate:all
```

The [access tests](tests/Rfid.ReferenceModel.Tests/AccessDecisionEngineTests.cs) accept a fresh read exactly at the lockout boundary. The [planner tests](tests/Rfid.ReferenceModel.Tests/OutputIntentPlannerTests.cs) reject a request that arrives exactly at expiry. The [validator](scripts/validate-public-repository.mjs) compares two replays byte for byte and checks the results against [seven JSON contracts](docs/verification-matrix.md#contract-map).

## Review in 2, 5 or 15 minutes

| Time | Review path |
| :--- | :--- |
| **2 minutes** | Locate the PLC in the [system diagram](assets/platform-flow.svg) and compare the [output signals](#codesys-command-handling) before and after the pulse. |
| **5 minutes** | Check which routine [controls the pulse](docs/case-study.md#pulse-ownership) and how the site [handles a failed update](docs/local-edge-and-outbox.md#tag-register-updates). |
| **15 minutes** | [Run the replay](#run-the-synthetic-demo), inspect the [state tests](tests/Rfid.ReferenceModel.Tests/StateControlTests.cs) and review the [Aurora cutover](docs/aurora-migration.md). |

## Evidence and reuse

The [evidence index](docs/evidence.md) includes the controller observations, dashboard captures and database measurements. The [application test summary](docs/verification-matrix.md#application-test-coverage) covers checkout recovery, local storage and command handling. The project owner [confirmed delivery](docs/current-status.md). Billing examples use Stripe sandbox. The operational software, PLC project and site configuration remain private.

[Verification matrix](docs/verification-matrix.md) · [Publication scope](docs/publication-boundary.md) · [Proprietary licence](LICENSE)
