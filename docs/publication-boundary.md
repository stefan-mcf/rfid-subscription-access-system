# Publication boundary

## Included

- dated summaries of the controller signals and the on-site SQLite check
- system architecture and responsibility boundaries
- selected screens with personal and client data removed
- provider-neutral JSON Schemas
- synthetic examples with deterministic identifiers
- a small .NET 10 reference model
- behavioural tests for state and safety controls
- migration and verification notes
- explicit hosted-versus-onsite acceptance status

## Excluded

- customer names, email addresses, phone numbers, and vehicle registrations
- live RFID tag values and claim codes
- payment customer, checkout, subscription, invoice, and event identifiers
- account numbers, cloud resource names, endpoints, and network topology identifiers
- device addresses, VPN routes, controller symbols, and program mappings
- credentials, tokens, cookies, signatures, connection strings, and environment files
- client configuration and field runbooks
- operational source code
- screenshots that expose browser chrome, private account navigation, or unrelated provider controls

## Commercial boundary

The billing material is sandbox-only and uses a temporary test price. The repository does not claim live payments, approved production pricing, client revenue, final long-term savings, or production transaction volume.

## Physical boundary

The [manual field comparison](case-study.md) reports the original tag read, PLC response and sampled output states. The public package omits raw controller traces and physical acceptance records. Output activity alone cannot establish a completed mechanical cycle.

## Synthetic data rule

All public JSON example files declare `"fixture": "synthetic"`. Identifiers use deterministic `demo-` references or reserved hexadecimal tag examples. They are not copied from customer, payment, cloud, device, or field systems.
