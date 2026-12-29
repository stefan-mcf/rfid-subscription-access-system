# Field tests and application records

## Site observations

| Date | Observation |
| :--- | :--- |
| **17 June 2026** | [Six synthetic observations on the site controller](local-edge-and-outbox.md#sqlite-storage-test). All six SQLite events had a matching pending message. |
| **28 June 2026** | [Two selected manual runs](case-study.md#manual-test-results). The repeat run showed no abort after the Structured Text change. |
| **30 June 2026** | [An online edge service with unavailable PLC variables](case-study.md#controller-availability). The operator view reported that wash output was unavailable. |

The [controller diagram](../assets/controller-readback.svg) combines the recorded pulse sample with the final readback. The raw traces remain private.

## Application and database records

The [asset manifest](../assets/manifest.json) lists dimensions and SHA-256 digests for the nine original frames and the full-resolution dashboard capture. The [current architecture diagram](../assets/platform-flow.svg) and [synthetic replay timeline](../assets/access-window.svg) are separate illustrations.

| Record | Contents |
| :--- | :--- |
| [System overview](../assets/01-subscription-to-access-decision.png) | Where the customer, billing, access and field systems exchange information. |
| [Plan selection](../assets/02-vehicle-plan-selection.png) | The link between a vehicle and its plan. |
| [Vehicle details](../assets/03-vehicle-details-before-checkout.png) | Which details the customer supplies before checkout. |
| [Customer account](../assets/04-customer-account-and-access-state.png) | The separate payment, vehicle and tag states. |
| [Stripe sandbox](../assets/05-stripe-sandbox-billing-state.png) | The test subscription and reconciliation sequence. The amount is a temporary sandbox price. |
| [Operator dashboard](../assets/operator-dashboard.png) | The reason for each decision alongside API and database status. [Original presentation frame](../assets/06-operator-and-edge-access-decisions.png) |
| [Tag assignment](../assets/07-tag-assignment-and-claim-lookup.png) | Customer lookup and tag assignment in the operator application. |
| [Wash controls](../assets/08-wash-controls-outputs-disabled.png) | Off mode and four inactive output indicators. The dashboard alone cannot establish a physical response. |
| [Aurora migration](../assets/09-aurora-serverless-database-migration.png) | The original and replacement databases, run totals and resume time. |

## System overview at publication

![Historical overview of the customer, billing, RFID, operator and field components.](../assets/01-subscription-to-access-decision.png)

[Delivery status](current-status.md) · [Engineering case study](case-study.md) · [Verification matrix](verification-matrix.md)
