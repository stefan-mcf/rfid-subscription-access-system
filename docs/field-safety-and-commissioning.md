# Controller readiness and output verification

The application shows the operator the tag, access decision and controller status separately. A healthy reader can deliver a valid tag while the PLC interface is unavailable. The [June field runs](case-study.md) also showed that a successful command result could coexist with a conflicting status from another PLC routine.

## Which evidence answers each question?

| Operator question | Evidence |
| :--- | :--- |
| **Is this the right vehicle?** | The active tag still matches the vehicle shown when the operator approved the request. A missing or changed tag invalidates the approval. |
| **Does the vehicle qualify?** | A current entitlement, program and access decision, subject to the repeat lockout. |
| **Can the controller take a request?** | The required OPC UA variables are available and the local checks report no fault, busy state, existing request or active pulse. |
| **Did the PLC accept it?** | The controller reports the accepted sequence for that command. A rejected request or an acknowledgement timeout leaves the operator without a confirmed acceptance. |
| **Which output changed?** | A separate read of the selected and neighbouring wash signals during the pulse and after it ended. |
| **Did the wash complete?** | Confirmation of the mechanical cycle requires equipment feedback or onsite observation. |

## Operating modes

**Off** prevents wash requests. **Manual** requires the operator to approve the vehicle shown. **Automatic** uses a qualifying read to initiate the request when the site permits that mode. The field comparison covers manual approval only.

Output permission is a separate setting. With equipment outputs disabled, the application records the intent without queuing a physical command. The [reference model](../src/Rfid.ReferenceModel/OutputIntentPlanner.cs) runs this dry-run path. Its live-mode unit tests evaluate a software decision without connecting to equipment.

![Operator view in Off mode, with all four wash indicators off and the approval button disabled.](../assets/08-wash-controls-outputs-disabled.png)

*The screen shows wash automation in **Off** mode. The [controller readback](case-study.md#comparing-the-two-manual-runs) comes from a different, manually approved field test.*

## What remains site-specific

Reader placement and range, vehicle-presence inputs, physical wiring, program selection, timing limits, loss of communication and emergency controls require checks against the actual installation. The public package omits device addresses, output mappings and operational procedures.

[Delivery record](current-status.md) · [Verification matrix](verification-matrix.md)
