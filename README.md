# RFID Subscription and Access Platform

[![Validate](https://github.com/stefan-mcf/rfid-subscription-access-system/actions/workflows/validate.yml/badge.svg)](https://github.com/stefan-mcf/rfid-subscription-access-system/actions/workflows/validate.yml)

**Edge control for a subscription car wash using .NET, CODESYS and AWS**

The platform links a vehicle’s RFID tag to its subscription and the wash program included in its plan. Customers manage vehicles and plans online. At the wash bay, a **Pepperl+Fuchs reader** identifies the vehicle and an on-site .NET service checks its access. The operator can see which vehicle is present, why it qualifies and whether the controller is ready.

The .NET service communicates with a **CODESYS programmable logic controller (PLC) over OPC UA**. For an approved wash, it sends a numbered request for the selected program. The PLC controls the output pulse and reports its state. AWS hosts the customer and operator applications, while the site can make access decisions from a local SQLite database.

[Platform architecture](docs/architecture.md) · [CODESYS case study](docs/case-study.md) · [Run the demo](#run-the-synthetic-demo) · [Verification](docs/verification-matrix.md)

![An Ethernet RFID reader and a CODESYS PLC connect to the local .NET service. The site exchanges tag updates, requests, health and command results with AWS.](assets/platform-flow.svg)

## From a tag read to a wash request

| Stage | What happens |
| :--- | :--- |
| **Vehicle registration** | The customer selects a plan for a vehicle. The hosted service reconciles subscription events and an operator [assigns the tag](assets/07-tag-assignment-and-claim-lookup.png). |
| **Reader acquisition** | The edge worker normalises the tag ID and associates it with a reader, bay and observation time. It filters repeated reports while the vehicle remains in range. |
| **Local access** | In [local mode](docs/local-edge-and-outbox.md), the site checks the tag register in SQLite and records the decision and its pending delivery together. |
| **Manual approval** | The application checks that the same tag is still present and saves the operator’s request before it queues a command. With outputs disabled, it records the intent and stops there. |
| **PLC execution** | The .NET service checks controller status over OPC UA. A CODESYS function block validates the request, times the selected output and reports acceptance or rejection. |

## Integrating .NET with CODESYS

A command can reach the controller successfully and still leave the operator with conflicting information. During a **28 June 2026** field test, the edge service recorded success and the selected output went active. An older PLC routine also reported that the pulse had aborted.

Both routines could see the same pulse state. The fix limited the older routine’s abort logic to pulses it had started. In the repeat test, a real tag read led to manual approval, the controller acknowledged the matching request and **only the selected wash output went active** in the samples. The output switched off while the rig still reported busy. The dashboard showed that another approval was unavailable.

![Controller observations from the manual trial. Only the selected output went active. All wash outputs returned to off while the busy signal stayed on.](assets/controller-readback.svg)

*The [field case study](docs/case-study.md) compares both runs. These observations cover the PLC signals. Confirming a completed wash requires separate onsite evidence.*

## How the site works with AWS

The ASP.NET Core application runs on **AWS App Runner** behind CloudFront. It maintains accounts, vehicle plans and tag assignments in **Aurora PostgreSQL**. The site pulls a complete tag register. If a successful update omits a previously active tag, the local service deactivates it.

The on-site service also sends a regular status report to the hosted API. The response can carry queued operator requests. A later report returns the command result. This gives the dashboard visibility into the reader and controller while the PLC retains control of output timing.

![Historical operator dashboard with vehicle details, tag reads and access decisions alongside API and database status.](assets/06-operator-and-edge-access-decisions.png)

*Historical operator view. The [wash controls](assets/08-wash-controls-outputs-disabled.png) show **Off** mode with all four output indicators off.*

| Engineering check | Recorded result |
| :--- | :--- |
| **Local storage** | [Six synthetic events on the edge controller](docs/local-edge-and-outbox.md#checking-local-storage-on-the-controller) produced three approvals and three denials. SQLite held all six events and six matching messages awaiting delivery. |
| **Database migration** | [2,515 event records matched](docs/aurora-migration.md) after the move from fixed RDS compute to Aurora Serverless v2. All 284 application checks passed. |
| **Idle recovery** | The recorded cold resume took **15.65 seconds**. With the tag register on site, a local eligibility check can finish without waiting for the hosted database to wake up. |

## Run the synthetic demo

The public .NET model reproduces the access rules, output planning and message handling in memory. It uses synthetic tags, keeps all outputs disabled and makes no connection to AWS or a PLC. The operational software and CODESYS project remain private.

From the repository root, use the [.NET 10 SDK](global.json) to follow a single read.

```bash
dotnet run --project src/Rfid.ReferenceModel
```

The first tag qualifies for **program 2**. Look for `"decision": "allow"` and `"actuation_permitted": false`. The [output intent](examples/output-intents.json) records `dry_run_only`.

**Replay all four reads** and run the tests.

```bash
dotnet run --project src/Rfid.ReferenceModel -- --replay
dotnet test Rfid.SubscriptionAccess.Reference.slnx
```

![The decision expires after 15 seconds. The same tag returns at 65 seconds, inside the 120-second lockout.](assets/access-window.svg)

| Elapsed time | Result in the [replay](src/Rfid.ReferenceModel/Program.cs) |
| :--- | :--- |
| **0 seconds** | The first approval lasts up to 15 seconds. The [planner](src/Rfid.ReferenceModel/OutputIntentPlanner.cs) suppresses the output two seconds later. |
| **60 seconds** | The [access engine](src/Rfid.ReferenceModel/AccessDecisionEngine.cs) returns `unknown_tag` for an unregistered vehicle. |
| **65 seconds** | The first tag returns during the two-minute lockout. The decision is `repeat_lockout`. |
| **120 seconds** | The simulated controller connection is down. The service returns `field_path_unavailable` before checking the third tag’s subscription. |

## Verify the repository

With Node.js 24 or later and the .NET SDK installed, run the full check from the repository root.

```bash
npm ci
npm run validate:all
```

The [validator](scripts/validate-public-repository.mjs) compares two replays byte for byte and checks the results against [seven JSON contracts](docs/verification-matrix.md#contract-map). It also checks the screenshot hashes, documentation links and [claim matrix](verification/claim-matrix.json).

## Review guide

| Time | Where to start |
| :--- | :--- |
| **2 minutes** | Follow the [system diagram](#rfid-subscription-and-access-platform) and the [controller readback](#integrating-net-with-codesys). |
| **5 minutes** | Compare the two [CODESYS field runs](docs/case-study.md) and trace the [edge connection to AWS](docs/architecture.md). |
| **15 minutes** | [Run the replay](#run-the-synthetic-demo), inspect the [state tests](tests/Rfid.ReferenceModel.Tests/StateControlTests.cs) and review the [Aurora migration](docs/aurora-migration.md). |

The [delivery record](docs/current-status.md) contains the project owner’s confirmation from 24 October 2026. The [evidence index](docs/evidence.md) distinguishes historical controller observations, application captures and Stripe sandbox examples.

[Publication scope](docs/publication-boundary.md) · [Licence](LICENSE)
