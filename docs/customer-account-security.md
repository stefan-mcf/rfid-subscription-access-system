# Customer account security

Customers manage their vehicles, subscriptions and billing details. Operators assign tags and review access decisions. The server checks vehicle ownership against the signed-in account on each request.

## Sign-in and billing

During account setup the customer receives an email verification link. Successful verification creates a server-side session. The application uses that session to look up the customer’s vehicles and resolve the billing account before opening the Stripe Billing Portal.

| Risk | Application control |
| :--- | :--- |
| **Account discovery** | The sign-in response is the same for known and unknown email addresses. |
| **Expired or misused links** | The verification link expires and can create a session only once. |
| **Cookie access** | The session cookie uses `HttpOnly` to prevent client-side scripts reading it. |
| **Cross-site requests** | The session cookie uses a strict same-site policy. |
| **Unencrypted traffic** | Production uses a secure session cookie over TLS. |
| **Vehicle substitution** | The server looks up the requested vehicle within the verified account. |
| **Billing account substitution** | The server obtains the provider customer reference from the account record. |

## Checkout recovery

A customer can have more than one vehicle on the same account. The application reserves a signup for the selected vehicle before requesting a checkout session. Two concurrent submissions for that vehicle can reuse one reservation.

| Interruption | Recovery |
| :--- | :--- |
| **Checkout response lost** | The application looks for an existing provider session on the reservation. It can recover that checkout without creating a second signup. |
| **Subscription changes during checkout** | The application attaches the session and customer references without overwriting a newer subscription state received by webhook. |
| **Previous checkout expired** | The application marks the old reservation inactive. The customer can submit the plan again. |

The [application tests](verification-matrix.md#application-test-coverage) cover concurrent submissions, a lost response and a webhook arriving before the checkout response. A separate ownership test checks that one verified customer cannot open another customer’s billing portal.

## Vehicle access

The [customer view](../assets/04-customer-account-and-access-state.png) shows the plan, payment status and tag assignment separately. An active subscription can still be waiting for a tag. An authorised operator uses the [assignment screen](../assets/07-tag-assignment-and-claim-lookup.png) to link the physical tag with the vehicle. A payment issue can later suspend access while the vehicle stays on the account.

[Subscription reconciliation](subscription-reconciliation.md) · [Private data exclusions](publication-boundary.md)
