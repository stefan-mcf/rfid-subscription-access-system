# Customer account security

Customers manage their vehicles, subscriptions and billing details. Operators assign tags and review access decisions. The server checks vehicle ownership against the signed-in account on each request.

## Sign-in and billing

The customer enters an email address and receives a verification link for that sign-in. Successful verification creates a server-side session. The application uses that session to look up the customer’s vehicles and resolve the billing account before opening the Stripe Billing Portal.

| Risk | Application control |
| :--- | :--- |
| **Account discovery** | The sign-in response is the same for known and unknown email addresses. |
| **Expired or misused links** | A verification token expires and can serve only its original purpose. |
| **Cookie access** | The session cookie uses `HttpOnly` to prevent client-side scripts reading it. |
| **Cross-site requests** | The session cookie uses a strict same-site policy. |
| **Unencrypted traffic** | Production uses a secure session cookie over TLS. |
| **Vehicle substitution** | The server looks up the requested vehicle within the verified account. |
| **Billing account substitution** | The server obtains the provider customer reference from the account record. |

## Vehicle access

The [customer view](../assets/04-customer-account-and-access-state.png) shows the plan, payment status and tag assignment separately. A customer can select a plan before checkout or have an active subscription while awaiting a tag. A payment issue can suspend access while the vehicle stays on the account.

[Subscription reconciliation](subscription-reconciliation.md) · [Private data exclusions](publication-boundary.md)
