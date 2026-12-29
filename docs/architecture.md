# Platform architecture

The **hosted service** reconciles accounts, vehicles and subscriptions. The **site service** decides what to do with a tag read using a local copy of the vehicle’s entitlement. Updates travel in both directions. A subscription change replaces local state, while the site sends the history of each decision back to the operator.

![Signed sandbox events reach the subscription service. It sends a full snapshot to the site and receives events from the local outbox.](../assets/platform-flow.svg)

## From checkout to a local entitlement

| Component | Responsibility |
| :--- | :--- |
| **Customer application** | Resolve the account from the verified session. Check vehicle ownership before opening Checkout or the Billing Portal. [Account controls](customer-account-security.md) |
| **Stripe sandbox** | Supply signed subscription events. The browser can return from checkout while the application still has an earlier subscription state. [Billing capture](../assets/05-stripe-sandbox-billing-state.png) |
| **Subscription API** | Verify delivery, deduplicate the provider reference and apply events in order. Persist the receipt and the current state. [Reconciliation](subscription-reconciliation.md) |
| **Aurora PostgreSQL** | Store commercial records and the upstream history of tags, decisions and intents. [Database migration](aurora-migration.md) |
| **Local snapshot** | Replace the complete set only after validating the incoming version and checking for duplicate tags. [State tests](../tests/Rfid.ReferenceModel.Tests/StateControlTests.cs) |

The synthetic example follows one vehicle. Event 2 changes its state from `pending_checkout` to `active`. Snapshot 42 contains that vehicle and a second vehicle with an overdue subscription. The [replay](../src/Rfid.ReferenceModel/Program.cs) checks that the active vehicle’s snapshot reflects the latest event before reading either tag.

## From the reader to the operator

1. The reader adapter assigns a correlation ID and a sequence number to the observation.
2. The [access service](../src/Rfid.ReferenceModel/AccessDecisionEngine.cs) checks snapshot and field availability, controller state, tag, subscription expiry and repeat lockout, in that order.
3. The site records the decision in the [outbox](local-edge-and-outbox.md). An unavailable upstream receiver leaves the message pending.
4. The [output planner](../src/Rfid.ReferenceModel/OutputIntentPlanner.cs) checks the decision, program, request time, mode and commissioning state. The public replay always selects dry run.
5. In the deployed system, the PLC bridge records an acknowledgement or rejection for a command. The operator can inspect the decision and command history separately. Confirming equipment movement requires [onsite observation](field-safety-and-commissioning.md).

## Failure behaviour

| Failure | Result |
| :--- | :--- |
| **Payment event arrives twice** | Keep one transition. Older sequence numbers cannot roll back the current subscription. |
| **A replacement snapshot omits a tag** | Remove its entitlement when the complete update takes effect. |
| **Local field connection fails** | Deny access before looking up a subscription. A working cloud connection cannot restore the local path. |
| **Upstream delivery stalls** | Keep the local record for retry. A retry delivers the event history without issuing the wash command again. |
| **A request arrives at expiry** | Suppress the output. A request has to arrive strictly before the deadline. |

The [original system overview](../assets/01-subscription-to-access-decision.png) includes the customer and operator interfaces. The [verification matrix](verification-matrix.md) distinguishes executable checks from historical observations.
