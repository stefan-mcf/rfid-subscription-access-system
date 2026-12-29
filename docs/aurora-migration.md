# Aurora Serverless v2 migration

The original RDS PostgreSQL instance had no connections for **152 of 168 observed hours**. Aurora could pause compute during those idle periods. The trade-off was a delay on the first request after a pause.

## Cutover checks

The existing App Runner service stayed in place. The migration included an inventory of connections and extensions, a source backup and a transfer of the schema and data. The application switched to the new cluster after the record counts matched.

| Check | Recorded result |
| :--- | :--- |
| **Events** | The event count was 2,515 in each database. |
| **Application** | 284 of 284 application checks and 20 of 20 broker checks passed. Hosted reads and writes completed. |
| **Recovery** | The source backup preceded retirement. The target retained private networking, storage encryption and deletion protection. |
| **Idle capacity** | The cluster used a range of 0 to 1 Aurora capacity units (ACUs) and a 300-second auto-pause interval. Idle capacity reached 0 ACUs. |
| **Cold start** | After retirement of the original RDS instance, the recorded resume took 15.65 seconds. |

![Recorded RDS and Aurora configurations, event counts, application and broker results, idle capacity and resume time.](../assets/09-aurora-serverless-database-migration.png)

The [site service](local-edge-and-outbox.md) checks the local tag register while Aurora resumes. Remote approvals still depend on the hosted application.

The 15.65-second figure covers one cold start. Estimating long-term savings would require billing and workload history.

[Platform architecture](architecture.md) · [Evidence index](evidence.md)
