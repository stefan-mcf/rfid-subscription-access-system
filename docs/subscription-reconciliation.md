# Subscription reconciliation

A checkout redirect can reach the customer before the matching subscription event reaches the server. The access service uses the last confirmed subscription state until the update arrives.

## Billing changes at the bay

The hosted service verifies the signature of an incoming Stripe webhook and checks its event ID. A completed event can be acknowledged again without repeating the work. For a new event the processor locks the affected signup and reads it again. That second read picks up any change made while another event was being processed.

| Billing event | Effect on the vehicle |
| :--- | :--- |
| **Checkout completes** | The service attaches the billing references to the signup. A pending checkout can still be awaiting payment confirmation. |
| **Payment confirmed** | A vehicle waiting for a tag can now have an assignment claim. An assigned tag receives the current plan, access status and expiry. |
| **Payment fails or the plan pauses** | The service disables the assigned tag in the hosted register. The bay sees the change when its next refresh succeeds. |
| **Plan or renewal changes** | A change in tier, active status or expiry advances the tag’s entitlement version and queues a refresh for connected sites. Reapplying those same values leaves the version unchanged. |

Ordinary webhook processing compares event times. An older event cannot overwrite a newer state. If two timestamps are equal, the application gives inactive or overdue states priority over active ones. A pause and a resume can arrive within the same second, so the integration broker can supply the provider’s current subscription state to resolve that tie.

### Retry after a partial update

The processor updates access before it marks the billing event as processed. An [application test](verification-matrix.md#application-test-coverage) forces that final write to fail after a paid invoice has activated the tag. The first request returns an error. Replaying the invoice succeeds and the tag retains the same entitlement version. The retry finds the intended state already stored.

## Duplicate and late events

In the [synthetic history](../examples/subscription-state-changes.json), event 1 records `pending_checkout` and event 2 records `active`. The [projection test](../tests/Rfid.ReferenceModel.Tests/StateControlTests.cs) starts with event 2, sends it again, then delivers event 1 late. The vehicle stays active at sequence 2.

| Delivery | Result in the [reference model](../src/Rfid.ReferenceModel/SubscriptionProjection.cs) |
| :--- | :--- |
| **Event 2** | Apply the active subscription and record its event ID. |
| **Event 2 again** | Return `Duplicate` because the ID has already been processed. |
| **Event 1** | Return `OutOfOrder` because its sequence is older than the current state. |

The public model uses explicit sequence numbers to make the ordering rule reproducible. It runs in memory without a billing provider. The [site register](local-edge-and-outbox.md#tag-register-updates) determines when an updated subscription takes effect at the reader.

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
