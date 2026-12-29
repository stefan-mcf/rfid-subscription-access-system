# RFID edge and AWS architecture

The platform has two operating locations. The wash bay handles tag acquisition, local access checks and the controller interface. AWS hosts the customer and operator applications and stores account, vehicle and subscription records.

![RFID and PLC connections to the on-site .NET service and the application on AWS App Runner with Aurora PostgreSQL.](../assets/platform-flow.svg)

## Equipment and software at the bay

| Component | Role |
| :--- | :--- |
| **Pepperl+Fuchs Ethernet RFID reader** | Reports the vehicle tag and available antenna information. A read identifies a tag. The access service resolves the corresponding vehicle and subscription. |
| **Berghof MC-Pi Pro** | Provides the on-site computing environment for the .NET services and local SQLite state. The reader worker runs independently of the operator’s browser. |
| **CODESYS runtime** | Runs the PLC logic in Structured Text. A function block validates a program request, manages the timed output and records the accepted or rejected sequence. |
| **OPC UA interface** | Connects the .NET client to the controller. The client checks the status of individual reads and writes and exposes controller readiness independently of network health. |

### How a reader observation enters the system

The project supports two ways to acquire a tag. These are alternative inputs. A direct connection to the reader can still use CODESYS later for wash control.

**Direct reader.** A .NET worker reads the device over Ethernet, normalises the identifier and attaches the reader, bay and observation time. It holds back repeated reports of the same tag and waits through a brief absence before treating the vehicle as gone. The worker sends the observation to the configured access API.

**PLC acquisition.** A separate .NET bridge reads the controller’s pending, busy and fault states over OPC UA. When those checks permit a new observation, it stages the tag data and signals that a read is available. A duplicate filter prevents the same observation from being submitted twice. A failed OPC UA operation ends that attempt and the bridge reconnects.

These checks handle reader noise. The [access lockout](../README.md#run-the-synthetic-demo) serves a different purpose. It prevents another approval for the same tag during the configured interval even if the reader sends a fresh observation.

## Hosted accounts and site state

Customer and operator requests reach the ASP.NET Core application through **Amazon CloudFront** and **AWS App Runner**. A private connection links the application to **Aurora PostgreSQL**. The reader and PLC use the site service to communicate with the application.

1. The customer selects a vehicle and plan. The server checks [account ownership](customer-account-security.md) before opening the billing portal.
2. The subscription service verifies signed events, ignores duplicates and applies changes in sequence. The [billing example](subscription-reconciliation.md) uses Stripe sandbox.
3. An operator links a tag to the vehicle. Changes to assignments can trigger a refresh of the site register.
4. The site retrieves the complete tag set. A SQLite transaction applies the update and deactivates tags omitted from the new set. A failed refresh leaves the last committed state in place.

![Historical customer application with vehicle access, plan selection and billing controls.](../assets/04-customer-account-and-access-state.png)

*The [operator lookup](../assets/07-tag-assignment-and-claim-lookup.png) connects the customer’s vehicle to a physical tag. A subscription can be active before a tag has been assigned.*

## How the dashboard reaches the PLC

The site starts an outbound request to the hosted API. Each heartbeat can report reader status, controller readiness, supported operations and results from earlier commands. The response can carry work queued by the operator. The browser has no direct connection to PLC variables.

The site checks its local state again before passing a request to the PLC. A heartbeat can be recent even when the controller interface is unavailable. The [CODESYS case study](case-study.md) describes how the application detected that condition and how a manual approval was traced to a specific output.

| Exchange | What a successful result means |
| :--- | :--- |
| **Tag refresh** | The site has committed an updated register for local access decisions. |
| **Edge heartbeat** | The hosted service has received a site status report. The next report can carry command results. |
| **PLC acknowledgement** | The controller accepted a numbered request. Observing the selected output requires a separate check. |
| **Outbox acknowledgement** | An upstream receiver has acknowledged an event. Saving a local event alone leaves delivery pending. |

## Operation during a network interruption

In local mode, the access service consults SQLite and writes the event and its pending message in one transaction. It can evaluate a tag while the hosted database is unavailable. A site can only use the subscription changes it has received. Entitlement expiry and the site’s freshness policy still apply.

A remote approval still needs connectivity to the hosted application. The offline storage check covered a local decision and event capture. It did not establish offline operation of the remote dashboard or automatic wash control.

[SQLite and event delivery](local-edge-and-outbox.md) · [Controller checks](field-safety-and-commissioning.md) · [Database migration](aurora-migration.md)
