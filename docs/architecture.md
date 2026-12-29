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

### Controller runtime

The MC-Pi already ran the CODESYS runtime. Its ARMv7 operating system had no installed .NET runtime and the host C library was too old for the standard Linux ARM build. Replacing that library would have changed the environment used by the controller.

The API package included its own .NET runtime. Both the API and the reader worker targeted `linux-musl-arm` and ran inside an Alpine Linux `chroot`. This gave the applications their own filesystem and compatible libraries while sharing the controller’s kernel. CODESYS continued to run outside that environment, with OPC UA carrying requests and status between the processes.

The local API reads SQLite for tag decisions. The reader worker reports equipment status separately to the hosted service. That separation lets the dashboard distinguish a lost connection to the site from a failed read of the controller variables.

### Reader interfaces

**Direct reader.** A .NET worker polls the Ethernet reader. A valid observation carries the tag identifier and read time. The worker adds the reader and bay, records signal strength when available and submits the event to the access API. In presence-only mode it records the detected tag locally without asking for an access decision. The PLC can handle wash control even when the .NET worker reads tags directly.

Three different reader responses affect the vehicle shown on screen.

| Reader response | Behaviour at the bay |
| :--- | :--- |
| **Same tag** | After a successful submission, the worker suppresses further submissions for that tag during a configurable interval. Once the interval expires a stationary tag can produce another observation. |
| **No tag detected** | The first empty result starts a timer. A new observation cancels it. If the absence persists, the worker clears the last tag and decision. |
| **Reader communication failure** | The worker records a reader error. Repeated transport failures can suspend polling temporarily. A failed request gives no information about whether the vehicle has left. |

**PLC acquisition.** A separate .NET bridge checks the controller’s pending, busy and fault states over OPC UA. It filters duplicates, stages the tag data and signals that a read is available. If an OPC UA operation fails, the bridge ends that attempt and reconnects.

A fresh observation can update the operator’s view while the [wash lockout](field-safety-and-commissioning.md#operating-modes) still blocks a second activation.

## Accounts and tag updates

Amazon CloudFront routes customer and operator requests to ASP.NET Core on AWS App Runner. The application connects privately to Aurora PostgreSQL.

1. The customer selects a vehicle and plan. The server verifies [account ownership](customer-account-security.md) before opening the billing portal.
2. The subscription service verifies signed events, recognises duplicate IDs and checks the recorded state before changing access. The [billing example](subscription-reconciliation.md) uses Stripe sandbox.
3. An operator links the tag to the vehicle. Assignment changes can trigger a refresh of the site register.
4. The site retrieves the complete register. A SQLite transaction applies the update and deactivates tags missing from the new set. If the refresh fails, the last committed register remains in use.

![Customer account showing a vehicle, its membership plan, access status and billing controls.](../assets/04-customer-account-and-access-state.png)

*The subscription can be active before the operator [assigns a tag](../assets/07-tag-assignment-and-claim-lookup.png).*

## Operator commands

The site sends an outbound heartbeat to the hosted API. The request carries reader status, controller readiness, supported operations and results of earlier commands. The response can contain a new request queued by the operator. The site checks local conditions again before passing it to the PLC.

Each response can carry up to five commands for that device, oldest first. The API records when it issued a command. If the site fails to return a result within the lease period, the same command becomes eligible for delivery again. The site worker keeps completed wash results in memory by command ID. The [controller case study](case-study.md#manual-approval) covers what happens on a retry.

| Record | What it confirms |
| :--- | :--- |
| **Tag refresh** | The site committed the updated register. |
| **Heartbeat** | The hosted API received a site status report. |
| **PLC acknowledgement** | The controller accepted the numbered request. The [output readback](case-study.md#manual-test-results) records which signal changed. |
| **Outbox acknowledgement** | The upstream receiver acknowledged an event. Until then, a saved event can remain pending. |

## Site management

The on-site management agent initiates its own connection to the hosted service. An operator requests a specific job, such as collecting reader health, refreshing tag registrations or staging an application package. The worker accepts a defined set of job types. An unsupported job returns a blocked result.

A job ID identifies the work. A lease ID identifies one attempt. The service checks the returned lease ID against the one it issued, so a delayed result cannot complete the wrong attempt. The operator can distinguish a failed job from one that expired without a result.

For package transfers, the worker checks the declared size against the site limit. It verifies each chunk’s byte count and SHA-256 digest before storing it. A retry can reuse a verified chunk. Assembly and whole-package verification are separate jobs. A verified package still requires a separate service change to run.

## Loss of connectivity

During a cloud outage the site can evaluate a tag against the last valid register, subject to expiry and local freshness rules. It saves the event and pending message in one SQLite transaction. New subscription changes, remote approvals and automatic commands issued through the heartbeat require a connection to the hosted application.

A [controller interface failure](case-study.md#controller-availability) has a different effect. The hosted service can still receive status reports and display account details while wash commands remain blocked.

[SQLite and event delivery](local-edge-and-outbox.md) · [Controller checks](field-safety-and-commissioning.md) · [Database migration](aurora-migration.md)
