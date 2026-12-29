# Moving PostgreSQL to Aurora Serverless v2

The original RDS instance had no connections for **152 of 168 observed hours**. The service needed to retain private database access, backups and the existing application behaviour. Moving to Aurora introduced a trade-off. Idle capacity could drop to zero, but the first request after a pause had to wait for the database.

## Cutover and acceptance

The migration began with an inventory of application connections and database extensions, followed by a source backup. The move to a private PostgreSQL-compatible cluster included a schema and data transfer, followed by record-count checks before the application switched connections. The existing App Runner service stayed in place.

| Check | Recorded observation |
| :--- | :--- |
| **Data** | 2,515 event records matched across the migration. |
| **Application** | 284 of 284 application checks and 20 of 20 broker checks passed. Hosted reads and writes completed. |
| **Recovery** | The source backup preceded retirement. The target retained private networking, storage encryption and deletion protection. |
| **Idle** | The cluster used a range of 0 to 1 Aurora capacity units (ACUs) with a 300-second auto-pause interval. Idle capacity reached 0 ACUs. |
| **Resume** | After retirement of the original RDS instance, the recorded cold resume took 15.65 seconds. |

![Recorded RDS and Aurora configurations, record counts, application and broker results, idle capacity and cold resume.](../assets/09-aurora-serverless-database-migration.png)

*Historical migration summary. The public .NET demo runs without AWS and cannot repeat these checks.*

## Implications for the site

The [site service](local-edge-and-outbox.md) keeps its current tag snapshot and pending events locally. A database cold start can delay upstream delivery without consuming the local decision window.

The acceptance run establishes one observed resume time. Estimating latency across different traffic patterns or any long-term savings requires additional workload and billing history.

[Platform architecture](architecture.md) · [Evidence index](evidence.md)
