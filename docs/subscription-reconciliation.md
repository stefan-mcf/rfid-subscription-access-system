# Subscription reconciliation

A checkout redirect can reach the customer before the matching subscription event reaches the server. The access service uses the last confirmed subscription state until the update arrives.

## Duplicate and late events

In the [synthetic history](../examples/subscription-state-changes.json), event 1 records `pending_checkout` and event 2 records `active`. The [projection test](../tests/Rfid.ReferenceModel.Tests/StateControlTests.cs) starts with event 2, sends it again, then delivers event 1 late. The vehicle stays active at sequence 2.

| Delivery | Result in the [reference model](../src/Rfid.ReferenceModel/SubscriptionProjection.cs) |
| :--- | :--- |
| **Event 2** | Apply the active subscription and record its event ID. |
| **Event 2 again** | Return `Duplicate` because the ID has already been processed. |
| **Event 1** | Return `OutOfOrder` because its sequence is older than the current state. |

The hosted service verifies the provider signature and stores the provider event reference under a uniqueness constraint. It applies ordered updates and saves the receipt and resulting state in one transaction. The customer, operator and tag records use that state. The public model exercises ordering and duplicate handling in memory.

## Subscription states

| [Contract value](../contracts/subscription-state-change.schema.json) | Effect on access |
| :--- | :--- |
| `pending_checkout` | The customer has chosen a plan and payment is still pending. |
| `active` | The vehicle can qualify for access once the tag and site checks pass. |
| `past_due` | Access is suspended until the billing issue is resolved. |
| `paused` | The subscription is on hold. |
| `cancelled` | The subscription no longer grants access. |
| `incomplete` | The subscription setup never reached an eligible state. |

The [Stripe sandbox capture](../assets/05-stripe-sandbox-billing-state.png) uses a temporary test price. The [publication scope](publication-boundary.md) covers commercial exclusions.
