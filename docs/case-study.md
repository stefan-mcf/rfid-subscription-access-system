# A second read at the wash bay

A driver can hold a valid subscription, receive an access approval and still see an idle wash bay. To explain that outcome, the operator needs to see which vehicle qualified, when the approval expired and what happened to the output request.

The [public replay](../README.md#run-the-synthetic-demo) follows a synthetic vehicle through those checks. The application captures below come from the delivered project and use a separate set of records.

## Which vehicle qualifies?

A customer can own several vehicles. Each has its own plan, payment state and tag assignment. The service checks [account ownership](customer-account-security.md) before creating a checkout session and resolves the billing customer on the server.

![Historical customer view showing the plan, billing state and tag assignment for a vehicle.](../assets/04-customer-account-and-access-state.png)

*An active subscription can still be waiting for a tag. The [operator lookup](../assets/07-tag-assignment-and-claim-lookup.png) handles that assignment separately.*

The checkout redirect can arrive before a signed subscription event. The hosted service stores the event receipt and applies each transition in order. In the [synthetic history](../examples/subscription-state-changes.json), event 2 activates the vehicle. Replaying event 1 after that would send the vehicle back to checkout. The [projection test](../tests/Rfid.ReferenceModel.Tests/StateControlTests.cs) checks that the older event cannot do this.

## Why the second read fails

The first observation of `A1B2C3D4` matches an active vehicle in [snapshot 42](../examples/tag-snapshots.json). The reader sees the same tag again 65 seconds later. A decision that expires after 15 seconds cannot stop that second read by itself. The service remembers when it last approved the tag and checks a separate two-minute lockout.

| Time in UTC | Record for the first tag |
| :--- | :--- |
| **02:00:00** | [Decision 001](../examples/decisions.json) grants program 2. The lockout starts. |
| **02:00:01** | The site queues the decision for delivery. Its [outbox message](../examples/local-outbox.json) remains pending in this run. |
| **02:00:02** | [Intent 001](../examples/output-intents.json) records `dry_run_only`. The [event history](../examples/wash-events.json) ends with a simulated rejection. |
| **02:00:15** | The decision expires. The planner rejects a request that arrives exactly at this time. |
| **02:01:05** | The second read of the same tag produces `repeat_lockout`. The denial carries no program. |

Three details matter when investigating this case. The first decision remains an approval in the history. The dry run prevents a command. The pending message tells the operator that the upstream service has yet to acknowledge the event.

![Historical operator controls showing wash outputs switched off.](../assets/08-wash-controls-outputs-disabled.png)

*The operator view shows the output mode. A controller acknowledgement and an observed wash cycle have their own [acceptance checks](field-safety-and-commissioning.md).*

## When the connection drops

The fourth read belongs to a vehicle with a past-due subscription. In the replay, the field connection becomes unavailable at the same time. The local service checks connectivity first and returns `field_path_unavailable`. Correcting the billing state alone would leave the connection fault unresolved.

The [outbox](local-edge-and-outbox.md) handles a separate failure. When delivery to the hosted service stalls, the site retains the event and retries with the same ID. The reference tests exercise repeated acknowledgement in memory. SQLite persistence belongs to the deployed service.

## Why the database can pause

The hosted PostgreSQL workload had long periods without connections. Moving to Aurora Serverless v2 allowed the database to pause at idle, with a delay on the next request. The [recorded cold resume](aurora-migration.md) took **15.65 seconds**. That observation illustrates the risk of putting a hosted database call inside a short-lived local decision.

[Platform architecture](architecture.md) · [What the tests cover](verification-matrix.md) · [Delivery record](current-status.md)
