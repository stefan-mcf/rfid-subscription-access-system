# CODESYS wash command integration

On 28 June 2026, an operator approved a wash for a vehicle identified by its RFID tag. The .NET service logged success. The PLC reported an aborted pulse, even though the selected output had switched on.

The site service returned the same command ID the application had assigned. The PLC acknowledged the sequence number the site service had sent. The conflicting status came from an older RFID routine that could see the same pulse.

## Manual approval

The operator approves the vehicle shown on the dashboard. The API checks that its tag is still present and saves the output intent before it queues a command. If the tag has changed or the write fails, the API stops the request.

| Component | Responsibility |
| :--- | :--- |
| **Hosted API** | Check manual mode, vehicle eligibility, repeat lockout and site readiness. Assign a command ID to the approved request. |
| **Site service** | Collect queued work in the response to a status report. If the same command ID arrives again, the running worker can return its cached result. |
| **OPC UA client** | Check for a busy signal, fault, pending request or active pulse. Submit a numbered request for the selected program and wait for the PLC response. |
| **CODESYS function block** | Validate the program, time the output and record the accepted or rejected sequence. The sequence distinguishes a new request from one held across several PLC scans. |
| **Operator dashboard** | Associate the result in a later status report with the original approval using the command ID. |

## Pulse ownership

The older routine handled pulses for pending tag reads. When the wash function block started its own pulse, both routines used the same operator indicators. The older routine saw the busy signal and applied its abort rule to a pulse it had never requested.

The **Structured Text** change restricted that rule to an active, pending read for which the older routine had started the pulse. The wash function block retained control of its timer and response while the operator kept the existing indicators.

## Manual test results

The OPC UA recordings for two selected runs on 28 June show which outputs were active during each sample. A separate final readback captured the controller state after each pulse.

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

Both runs showed activity on the selected output. Only the earlier run recorded an **abort**. Sampling alone cannot establish the exact pulse width or confirm a completed mechanical cycle.

## Controller availability

On 30 June, the site service was still sending status reports, but it could no longer read the required CODESYS variables over OPC UA. The application marked the wash output unavailable. The [operator checks](field-safety-and-commissioning.md) distinguish network connectivity, controller readiness and output activity.

The [public replay](../README.md#run-the-synthetic-demo) simulates loss of the controller connection on its fourth read. It stops at output planning. The PLC project, site configuration and raw recordings remain private.

[System architecture](architecture.md) · [Field evidence](evidence.md) · [Delivery status](current-status.md)
