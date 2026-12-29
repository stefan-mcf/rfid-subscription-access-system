# Publication scope

The repository includes a .NET 10 reference model, synthetic examples, seven JSON contracts and automated tests. The [evidence index](evidence.md) covers the application screenshots, controller observations, local SQLite test and database migration.

## Private material

| Area | Excluded material |
| :--- | :--- |
| **Customers** | Names, email addresses, phone numbers, registrations, live tag values and claim codes. |
| **Billing** | Provider identifiers for customers, checkouts, subscriptions, invoices and events. |
| **Infrastructure** | Account numbers, resource names, endpoints, network identifiers, device addresses and VPN routes. |
| **Controls** | PLC symbols, program mappings, controller project files, raw traces, site configuration, field runbooks and operational source. |
| **Credentials** | Tokens, cookies, signatures, connection strings, environment files and private account navigation. |

The [manual field comparison](case-study.md) covers a live tag read, PLC acknowledgement and sampled output states. Physical acceptance records remain private. The output signals alone cannot establish a completed wash.

## Billing and example data

The billing screens use Stripe sandbox and a temporary test price. They provide no evidence of live payments, approved pricing, sales volume, revenue or long-term savings.

Every example file declares `"fixture": "synthetic"`. The [sample reads](../examples/rfid-reads.json) use reserved hexadecimal tag values. Other records use `demo-` identifiers.

[Licence](../LICENSE)
