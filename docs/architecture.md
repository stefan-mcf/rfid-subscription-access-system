# RFID edge and AWS architecture

The site handles tag reads, access decisions and wash control. AWS hosts the customer and operator applications and stores the vehicle and subscription records.

![The on-site .NET service connects the reader and PLC to the hosted application on AWS App Runner and Aurora PostgreSQL.](../assets/platform-flow.svg)

## Wash bay equipment

| Component | Role |
| :--- | :--- |
| **Pepperl+Fuchs RFID reader** | Reports the tag identifier and available antenna information over Ethernet. The access service looks up the vehicle and subscription. |
| **Berghof MC-Pi Pro** | Runs the on-site .NET services and stores the local tag register and pending events in SQLite. The reader worker runs independently of the operator’s browser. |
| **CODESYS runtime** | Executes the PLC logic in Structured Text. A function block validates the program request, times the output and records the accepted or rejected sequence. |
| **OPC UA client** | Checks the status of individual reads and writes. The dashboard can report a controller fault even while the site service is online. |

### Reader interfaces

**Direct reader.** A .NET worker normalises the identifier and attaches the reader, bay and time of observation. It filters repeated reports and waits through brief gaps in detection before clearing the vehicle. It sends the read to the configured access API. CODESYS can still handle wash control in this configuration.

**PLC acquisition.** A separate .NET bridge checks the controller’s pending, busy and fault states over OPC UA. It filters duplicates, stages the tag data and signals that a read is available. If an OPC UA operation fails, the bridge ends that attempt and reconnects.

The reader filters reduce duplicate observations. A fresh observation can still reach the [access engine](../src/Rfid.ReferenceModel/AccessDecisionEngine.cs) during the repeat lockout. The engine checks the last approval time for that tag.

## Accounts and tag updates

Amazon CloudFront routes customer and operator requests to ASP.NET Core on AWS App Runner. The application connects privately to Aurora PostgreSQL.

1. The customer selects a vehicle and plan. The server verifies [account ownership](customer-account-security.md) before opening the billing portal.
2. The subscription service verifies signed events, ignores duplicates and applies changes in sequence. The [billing example](subscription-reconciliation.md) uses Stripe sandbox.
3. An operator links the tag to the vehicle. Assignment changes can trigger a refresh of the site register.
4. The site retrieves the complete register. A SQLite transaction applies the update and deactivates tags missing from the new set. If the refresh fails, the last committed register remains in use.

![Customer account showing a vehicle, its membership plan, access status and billing controls.](../assets/04-customer-account-and-access-state.png)

*The subscription can be active before the operator [assigns a tag](../assets/07-tag-assignment-and-claim-lookup.png).*

## Operator commands

The site sends an outbound heartbeat to the hosted API. The request carries reader status, controller readiness, supported operations and results of earlier commands. The response can contain a new request queued by the operator. The site checks local conditions again before passing it to the PLC.

On [30 June](case-study.md#controller-availability), the heartbeat was still arriving when the site lost access to the CODESYS variables. The dashboard reported the wash output as unavailable.

| Record | What it confirms |
| :--- | :--- |
| **Tag refresh** | The site committed the updated register. |
| **Heartbeat** | The hosted API received a site status report. |
| **PLC acknowledgement** | The controller accepted the numbered request. The [output readback](case-study.md#manual-test-results) records which signal changed. |
| **Outbox acknowledgement** | The upstream receiver acknowledged an event. Until then, a saved event can remain pending. |

## Loss of connectivity

During a cloud outage the site can evaluate a tag against the last valid register, subject to expiry and local freshness rules. It saves the event and pending message in one SQLite transaction. New subscription changes and remote approvals require a connection to the hosted application.

Loss of the controller connection blocks the wash output even if the customer’s account is current.

[SQLite and event delivery](local-edge-and-outbox.md) · [Controller checks](field-safety-and-commissioning.md) · [Database migration](aurora-migration.md)
