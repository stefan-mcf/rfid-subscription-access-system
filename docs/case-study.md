# CODESYS wash command integration

A manual wash approval produced two conflicting results. The .NET service recorded success and the selected wash output switched on. An older RFID routine in the PLC reported an aborted pulse.

The application command ID and PLC sequence number let the operator trace the approval across both systems. The site service returned the command ID that the dashboard was waiting for. The PLC acknowledged the sequence that the site service had sent. The discrepancy arose inside the controller.

## Manual approval

The operator approves the vehicle shown on the dashboard. If another vehicle has taken its place, the tag in the request no longer matches the tag at the bay. The API rejects the approval.

| Component | Responsibility |
| :--- | :--- |
| **Hosted API** | Check manual mode, vehicle eligibility, repeat lockout and site readiness. Assign a command ID to the approved request. |
| **Site service** | Collect queued work in the response to a status report. If the same command ID arrives again, the running worker can return its cached result. |
| **OPC UA client** | Check for a busy signal, fault, pending request or active pulse. Submit a numbered request for the selected program and wait for the PLC response. |
| **CODESYS function block** | Validate the program, time the output and record the accepted or rejected sequence. The sequence distinguishes a new request from one held across several PLC scans. |
| **Operator dashboard** | Associate the result in a later status report with the original approval using the command ID. |

The API records an output intent before it queues a physical command. If either step fails, it releases the lockout only when the tag, event and intent still match. An older failed request cannot release the lock on a later one.

If a heartbeat fails while returning a result, the worker puts the result back in its queue. A repeated wash command with a completed ID can use the cached response while that worker is running. The cache is in memory, so it gives no guarantee across a restart.

## OPC UA request and readback

The edge client reads the PLC state again after collecting the command. If the equipment is ready, it prepares the program and command details, then signals a new request. A request may remain visible across multiple PLC scans. The sequence lets the controller recognise which request it has already handled.

| Observation | Response |
| :--- | :--- |
| **An OPC UA operation fails** | The client checks the result for each variable. A failed read or write ends the attempt with a controller communication error. |
| **No acceptance before timeout** | The service cannot confirm acceptance. The operator can inspect the last controller state alongside the command result. |
| **Acceptance without observed activity** | The worker waits for the pulse indicator or selected output. If it observes neither within the monitoring window, it records a failure. |
| **Activity observed** | The command record includes the final controller state. The field comparison below also checks the neighbouring outputs and the busy signal independently. |

## Pulse ownership

The older routine handled pulses for pending tag reads. When the wash function block started its own pulse, both routines used the same operator indicators. The older routine saw the busy signal and applied its abort rule to a pulse it had never requested.

The **Structured Text** change restricted that rule to an active, pending read for which the older routine had started the pulse. The wash function block retained control of its timer and response while the operator kept the existing indicators.

## Manual test results

The [field records](evidence.md#site-observations) include two selected manual runs with the same approval path. The OPC UA samples show which outputs were active. A separate final readback captured the controller state after each pulse.

| Observation | Before the change | After the change |
| :--- | :--- | :--- |
| **Operator request** | Accepted and queued | Accepted and queued |
| **Command ID** | Matched the approval | Matched the approval |
| **PLC acknowledgement** | Matched the request sequence | Matched the request sequence |
| **Selected output active** | 2 of 81 samples | 1 of 79 samples |
| **Other outputs active** | 0 of 81 samples | 0 of 79 samples |
| **Older RFID routine** | Reported an abort | No abort recorded |
| **Final readback** | Wash outputs off, rig busy | Wash outputs off, rig busy |

![In the repeat trial, the selected output went active while the rig was busy. At the final check the rig was still busy and all wash outputs were off.](../assets/controller-readback.svg)

The samples record signal states at individual points in time. They cannot establish the exact pulse width or confirm a completed mechanical cycle.

## Controller availability

In a separate field observation, the site service continued sending status reports after it lost access to the required CODESYS variables over OPC UA. The application marked the wash output unavailable. The [operator checks](field-safety-and-commissioning.md) distinguish network connectivity, controller readiness and output activity.

The [public replay](../README.md#run-the-synthetic-demo) simulates loss of the controller connection on its fourth read. It stops at output planning. The PLC project, site configuration and raw recordings remain private.

[System architecture](architecture.md) · [Field evidence](evidence.md) · [Delivery status](current-status.md)
