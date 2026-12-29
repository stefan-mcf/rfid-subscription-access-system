# Application and migration evidence

## Site observations

| Date | What the project recorded |
| :--- | :--- |
| **17 June 2026** | [Six synthetic observations on the site controller](local-edge-and-outbox.md#checking-local-storage-on-the-controller). All six SQLite events had a matching pending message. |
| **28 June 2026** | [Two manual wash requests](case-study.md#comparing-the-two-manual-runs). The [controller figure](../assets/controller-readback.svg) summarises the repeat run after the Structured Text change. |
| **30 June 2026** | [An online edge service with unavailable PLC variables](case-study.md#why-controller-health-needs-its-own-check). The operator view reported that wash output was unavailable. |

These summaries omit site identifiers, tag values, PLC variable names and raw traces. The [delivery record](current-status.md) covers the later owner confirmation.

## Original application and migration records

These nine records come from the original project. The [asset manifest](../assets/manifest.json) lists each file’s dimensions and SHA-256 digest. The synthetic [CLI replay](../README.md#run-the-synthetic-demo) has its own inputs and expected results.

| Historical record | What to inspect |
| :--- | :--- |
| [System overview](../assets/01-subscription-to-access-decision.png) | Where the customer, billing, access and field systems exchange information. |
| [Plan selection](../assets/02-vehicle-plan-selection.png) | The link between a vehicle and its plan. |
| [Vehicle details](../assets/03-vehicle-details-before-checkout.png) | Which details the customer supplies before checkout. |
| [Customer account](../assets/04-customer-account-and-access-state.png) | The separate payment, vehicle and tag states. |
| [Stripe sandbox](../assets/05-stripe-sandbox-billing-state.png) | The test subscription and reconciliation sequence. The amount is a temporary sandbox price. |
| [Operator decisions](../assets/06-operator-and-edge-access-decisions.png) | The reason for each decision alongside API and database status. |
| [Tag assignment](../assets/07-tag-assignment-and-claim-lookup.png) | Customer lookup and tag assignment in the operator application. |
| [Wash controls](../assets/08-wash-controls-outputs-disabled.png) | Off mode and four inactive output indicators. The dashboard alone cannot establish a physical response. |
| [Aurora migration](../assets/09-aurora-serverless-database-migration.png) | The original and replacement databases, run totals and resume time. |

## Original system overview

![Historical overview of the customer, billing, RFID, operator and field components.](../assets/01-subscription-to-access-decision.png)

[Delivery status](current-status.md) · [Engineering case study](case-study.md) · [Verification matrix](verification-matrix.md)
