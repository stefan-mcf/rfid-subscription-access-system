# Connecting RFID access to a CODESYS wash controller

A subscription determines which wash program a vehicle can use. The site still has to identify the vehicle in the bay, select the correct program and establish what the controller did with the request. The project joined those steps across an Ethernet RFID reader, an on-site .NET service, a CODESYS PLC and an operator dashboard hosted on AWS.

The most revealing field test produced two different accounts of the same command. The .NET service recorded success. The PLC’s older control logic recorded an aborted pulse. Resolving that discrepancy required tracing the request through both programs.

## Following one approval

The manual workflow starts with a live tag. When the operator approves a wash, the API checks that the current tag still matches the one presented for approval. It saves the output intent before making a command available to the site. A failed save stops the request there.

| Handoff | What the receiving component checks |
| :--- | :--- |
| **Operator to API** | Manual mode, the current vehicle, its program, the repeat lockout and readiness of the site service. |
| **API to edge** | The site polls the hosted service. The response carries the queued request. A repeated command ID can return a cached result while the worker is running. |
| **Edge to PLC** | The .NET worker reads controller state through OPC UA, checks for an existing request, active pulse, busy signal or fault, then submits a numbered program request. |
| **PLC to edge** | The CODESYS function block reports which sequence it accepted or rejected. The worker checks for a response within a time limit and monitors the pulse and the selected output. |
| **Edge to operator** | A later status report carries the result back to the dashboard. The command ID links it to the original approval. |

The two identifiers serve different purposes. The application **command ID** follows the operator’s request across services. The **PLC sequence** lets the controller distinguish a new request from the same request held across multiple scans.

## The fault in the first run

On **28 June 2026**, the controller accepted a manually approved command. The requested output went active, the edge worker returned success and the rig reported busy. At the same time, the older RFID routine reported an abort.

An existing routine handled pulses for pending tag reads. The new wash function block also exposed its pulse through existing operator indicators. The older routine could see that shared state and apply its own busy or fault check to a pulse another routine had started.

### Changing the Structured Text logic

The change restricted the older abort rule to its own pending read and its own pulse. While the wash function block controlled a pulse, the older routine could still display it without changing its outcome. The wash command retained its own program validation, timer and response state.

This preserved the operator’s familiar indicators and gave each routine responsibility for the commands it started.

## Comparing the two manual runs

| Observation | First run | After the change |
| :--- | :--- | :--- |
| **Operator approval** | Accepted | Accepted |
| **Command ID and accepted sequence** | Matched | Matched |
| **Selected wash output** | Seen active | Seen active |
| **Other wash outputs** | No activity sampled | No activity sampled |
| **Older RFID routine** | Reported an abort | No abort recorded |
| **Final controller state** | Outputs off, rig busy | Outputs off, rig busy |

![Manual field test with the selected output active in one sample and all outputs off in the final controller readback.](../assets/controller-readback.svg)

The repeat run captured **79 OPC UA samples**. One sample showed the selected output active and the rig busy. The other wash outputs stayed off in all 79. The edge worker’s separate final readback confirmed that the pulse had ended and all wash outputs were off. The rig still reported busy, and the operator view showed that another approval was unavailable.

The sample count describes the observation window. It cannot establish the exact pulse width. The controller signals establish which output was seen and how the software reported it. A completed mechanical wash cycle would require separate observation.

## Why controller health needs its own check

On **30 June 2026**, a later status check found the edge service online while the required CODESYS variables were unavailable over OPC UA. The application reported that the wash output was unavailable. A successful network heartbeat alone could have given the operator the wrong impression.

The [field checks](field-safety-and-commissioning.md) separate reader presence, access, command readiness, acknowledgement and output observation. The [October delivery update](current-status.md) records the project owner’s later confirmation.

## What can be reproduced publicly

The [public demo](../README.md#run-the-synthetic-demo) stops at a suppressed output intent. It demonstrates why an eligible tag can leave the equipment idle, how a repeat read is denied and how a missing field connection affects the result. The controller program, site configuration and raw field traces remain private.

[System architecture](architecture.md) · [Local event storage](local-edge-and-outbox.md) · [Evidence index](evidence.md)
