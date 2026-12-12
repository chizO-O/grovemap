# Online Payments (Xendit) — GroveMAP

Buyers can pay their installments online (GCash, Maya, card — whatever is enabled on your Xendit account). When
Xendit confirms the payment, GroveMAP posts it to the buyer's account **automatically**: it is allocated to the
earliest unpaid installment, the balance and progress update, and the audit log records it. No cashier is involved.

No new Composer packages are needed — the module uses Laravel's built-in HTTP client.

## How it works

```mermaid
sequenceDiagram
    participant B as Buyer
    participant G as GroveMAP
    participant X as Xendit
    B->>G: Account page → "Pay Online" → enters amount
    G->>G: Validate amount (≤ outstanding, ≥ minimum), create pending attempt
    G->>X: POST /v2/invoices (external_id, amount, redirect URLs)
    X-->>G: invoice id + invoice_url
    G-->>B: Redirect to Xendit's hosted payment page
    B->>X: Pays with GCash / Maya / card
    X->>G: POST /webhooks/xendit (status PAID, header x-callback-token)
    G->>G: Check token
    G->>X: GET /v2/invoices/{id}  (is it really PAID?)
    X-->>G: status PAID, amount, payment channel
    G->>G: AccountLedger::record() → allocate → audit log
    X-->>B: Redirect to GroveMAP result page ("Payment received")
```

**Key rule: only the verified callback credits money.** The redirect back to the website is informational. A buyer
cannot get credit by typing a success URL.

## Why there are two checks on the callback

Xendit does **not** sign its webhook bodies (no HMAC). It only sends a shared *verification token* in the
`x-callback-token` header. A shared token is weaker than a signature, so GroveMAP adds a second, independent check:
before crediting anything it asks Xendit's own API whether that invoice is really paid
(`XENDIT_VERIFY_WITH_API=true`, the default). A forged or premature "PAID" callback is therefore rejected even if the
token ever leaked. Only turn this off for offline demos.

## Safety properties (all covered by `tests/Feature/OnlinePaymentTest.php`)

| Risk | Protection |
|---|---|
| Forged webhook / missing or wrong token | Constant-time token check; an unconfigured token never accepts anything (HTTP 401) |
| Callback says PAID but invoice is not paid | Re-check with Xendit's API; nothing credited, HTTP 500 so Xendit retries |
| Same callback delivered twice (Xendit retries) | Row lock on the attempt + ledger idempotency key + unique gateway payment id → posts once |
| Buyer double-clicks "Pay" | Open payment page for the same amount is reused for 30 min |
| Buyer pays someone else's account | Account must belong to the logged-in buyer |
| Overpayment | Amount capped at outstanding balance when starting, and the ledger re-checks when posting |
| Money collected but ledger refuses (e.g. balance settled at the office meanwhile) | Attempt is parked as **Needs Review** (visible in *Online Payments*), audit-logged, never silently lost |
| Wrong amount / currency / reference reported | Parked as **Needs Review**, not credited |
| Payment page times out unpaid | `EXPIRED` callback closes the attempt as **Expired**; nothing credited |

## Setup (Test Mode — free, no real money)

1. **Create a Xendit account** and stay in **Test Mode** (the mode switch is at the top-left of the dashboard).
2. **API key:** Settings → Developers → API keys → *Generate secret key* with **Write** permission for *Money-in products*.
   Test keys start with `xnd_development_`. Put it in `.env` as `XENDIT_SECRET_KEY`.
3. **Run the migration:** `php artisan migrate`
4. **Give Xendit a public HTTPS URL for the webhook.** On your laptop use a tunnel, e.g. `ngrok http 8000` or
   `cloudflared tunnel --url http://localhost:8000`. Set `APP_URL` to the tunnel URL (it is also used for the
   return links Xendit sends the buyer back to), then `php artisan config:clear`.
5. **Register the callback once** in Xendit: Settings → Webhooks → set the **Invoices paid** (and **Invoices expired**)
   URL to `https://<your-tunnel>/webhooks/xendit`.
   Copy the **Webhook verification token** into `.env` as `XENDIT_CALLBACK_TOKEN`.
   Test mode and live mode have separate settings.
6. **Try it:** log in as a buyer (Buyer Management → *Enable login* already exists) → *My Payment Accounts* → open an
   account → **Pay Online** → complete the payment on Xendit's page using their test payment options
   (see Xendit's testing guide). Within seconds the result page flips to "Payment received" and the
   installment shows as Paid.
7. **Monitor:** staff see every attempt under **Online Payments**.

## Settings (`.env`, see `.env.example`)

`XENDIT_SECRET_KEY`, `XENDIT_CALLBACK_TOKEN`, `XENDIT_VERIFY_WITH_API` (keep `true`), `XENDIT_PAYMENT_METHODS`
(optional restriction), `XENDIT_INVOICE_DURATION` (seconds the page stays open), `XENDIT_MIN_AMOUNT` (pesos).

## Files

New: `OnlinePaymentController`, `OnlinePayments` (service), `Xendit/{XenditClient,XenditCallback,XenditCallbackToken}`,
`OnlinePaymentAttempt` (model), `config/xendit.php`, migration `2026_11_02_000006_add_online_payments`,
views in `resources/views/online-payments/`, tests.

Changed: `Payment` model (2 fillable columns), `routes/web.php` (4 routes + public webhook), `bootstrap/app.php`
(CSRF exemption for the webhook only), sidebar link, account page (*Pay Online* button, "Online (Xendit)" label),
collections CSV (encoder column), `.env.example`.

Database: `payments.source` (`manual` | `online`), `payments.gateway_payment_id` (unique), and table `online_payment_attempts`
(`checkout_session_id` holds the Xendit invoice id). Nothing existing is altered or removed.

## Known limitations / next steps

- **Reversals do not refund money.** Reversing an online payment in GroveMAP fixes the ledger only. The refund itself
  must be issued in the Xendit dashboard (or via their refund API — a good extension).
- **"Needs Review" items are resolved by hand** (refund at Xendit, or post manually).
- **Missed callbacks:** Xendit retries failed callbacks, but a scheduled reconciliation command that asks Xendit about
  stale *pending* attempts would be the next hardening step.
- **Live mode** requires Xendit to activate/verify the business. For coursework, Test Mode demonstrates the full flow.
- **Payment method ids** for `XENDIT_PAYMENT_METHODS` must be taken from Xendit's docs; leave it empty to offer
  everything enabled on your account.
- The API re-check uses `GET /v2/invoices/{id}`. If Xendit ever changes it, set `XENDIT_VERIFY_WITH_API=false`
  temporarily and fix `XenditClient::getInvoice()`.
