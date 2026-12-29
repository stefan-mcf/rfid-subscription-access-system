# Controller readiness and output verification

The dashboard shows the current tag, the access decision and the PLC state separately. A reader can report a valid tag while the [controller interface is unavailable](case-study.md#controller-availability).

## Operator checks

| Check | Evidence |
| :--- | :--- |
| **Vehicle identity** | The tag at approval still matches the vehicle on screen. A missing or changed tag invalidates the request. |
| **Access** | The vehicle has a current entitlement, an assigned program and an approval outside the repeat lockout. |
| **Controller readiness** | The required OPC UA variables are available. A fault, busy signal, outstanding request or active pulse blocks a new command. |
| **Acceptance** | The PLC acknowledges the sequence of the current request. A timeout leaves acceptance unconfirmed. |
| **Output activity** | Readback of the selected and neighbouring outputs records which signals changed during the pulse and which remained active afterwards. |
| **Wash completion** | Equipment feedback or an on-site observation confirms the mechanical cycle. |

## Operating modes

| Mode | Behaviour |
| :--- | :--- |
| **Off** | The operator can inspect the tag and controller state. A manual approval request is rejected. |
| **Manual** | The operator approves the displayed vehicle. The API rechecks the current tag and subscription, resolves the wash program and checks that the site supports it. |
| **Automatic** | When enabled, the application evaluates the current vehicle on a site heartbeat. Refreshing the operator dashboard cannot queue a wash. An ineligible tag produces a blocked event. |

The same tag can remain within range throughout a wash. For physical requests the manual lockout applies to a particular device, reader and bay. Automatic mode can use a timed lockout or require a different tag before the same one can trigger another wash. Brief radio silence alone cannot establish that the vehicle has left.

The [field comparison](case-study.md#manual-test-results) covers manual approval. The [application tests](verification-matrix.md#application-test-coverage) check all three operating modes with simulated equipment.

With equipment outputs disabled, the application can record an intent without queuing a physical command. The [reference model](../src/Rfid.ReferenceModel/OutputIntentPlanner.cs) runs this dry-run path. Its [live-mode tests](../tests/Rfid.ReferenceModel.Tests/OutputIntentPlannerTests.cs) check the software decision without connecting to equipment.

![Wash automation in Off mode with all four output indicators off and the approval button disabled.](../assets/08-wash-controls-outputs-disabled.png)

## Installation checks

Each installation requires checks of reader placement and range, vehicle-presence inputs, wiring, program selection, timing limits, loss of communication and emergency controls. The [public repository](publication-boundary.md) excludes site-specific mappings and procedures.

[Delivery record](current-status.md) · [Verification matrix](verification-matrix.md)
