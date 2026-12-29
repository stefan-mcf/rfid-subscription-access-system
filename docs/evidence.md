# Application and migration evidence

These nine records come from the original project. The [asset manifest](../assets/manifest.json) lists each file’s dimensions and SHA-256 digest. The synthetic [CLI replay](../README.md#run-the-synthetic-demo) has its own inputs and expected results.

| Historical record | What to inspect |
| :--- | :--- |
| [System overview](../assets/01-subscription-to-access-decision.png) | Where the customer, billing, access and field systems exchange information. |
| [Plan selection](../assets/02-vehicle-plan-selection.png) | The link between a vehicle and its plan. |
| [Vehicle details](../assets/03-vehicle-details-before-checkout.png) | Which details the customer supplies before checkout. |
| [Customer account](../assets/04-customer-account-and-access-state.png) | The separate payment, vehicle and tag states. |
| [Stripe sandbox](../assets/05-stripe-sandbox-billing-state.png) | The test subscription and reconciliation sequence. The amount is a temporary sandbox price. |
| [Operator decisions](../assets/06-operator-and-edge-access-decisions.png) | The reason for each decision alongside site status. |
| [Tag assignment](../assets/07-tag-assignment-and-claim-lookup.png) | Customer lookup and tag assignment in the operator application. |
| [Wash controls](../assets/08-wash-controls-outputs-disabled.png) | The disabled output path. A dashboard state alone cannot establish a physical response. |
| [Aurora migration](../assets/09-aurora-serverless-database-migration.png) | The original and replacement databases, run totals and resume time. |

## Original system overview

![Historical overview of the customer, billing, RFID, operator and field components.](../assets/01-subscription-to-access-decision.png)

[Delivery status](current-status.md) · [Engineering case study](case-study.md) · [Verification matrix](verification-matrix.md)
