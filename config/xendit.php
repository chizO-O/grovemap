<?php
return [
    // xnd_development_... in Test Mode (free, no real money). xnd_production_... only after Xendit activates your business.
    // Create it at Dashboard -> Settings -> Developers -> API keys with "Write" permission for Money-in products.
    'secret_key' => env('XENDIT_SECRET_KEY'),
    // Dashboard -> Settings -> Webhooks -> "Webhook verification token". Xendit sends it back in the x-callback-token header.
    'callback_token' => env('XENDIT_CALLBACK_TOKEN'),
    'base_url' => env('XENDIT_BASE_URL', 'https://api.xendit.co'),
    'currency' => 'PHP',
    // Optional comma separated list restricting which methods the invoice page shows (leave empty = everything enabled on your Xendit account).
    'payment_methods' => array_values(array_filter(array_map('trim', explode(',', (string) env('XENDIT_PAYMENT_METHODS', ''))))),
    // Xendit does not sign webhooks (it only sends a shared token), so by default we also ask Xendit's API
    // "is this invoice really PAID?" before crediting any money. Turn off only for offline demos.
    'verify_with_api' => filter_var(env('XENDIT_VERIFY_WITH_API', true), FILTER_VALIDATE_BOOL),
    // How long the payment page stays open, in seconds.
    'invoice_duration' => (int) env('XENDIT_INVOICE_DURATION', 3600),
    // Smallest online payment in pesos (a business rule of ours; Xendit's own minimum for PH e-wallets is lower).
    'min_amount_cents' => ((int) env('XENDIT_MIN_AMOUNT', 100)) * 100,
    // A buyer who re-clicks "Pay" for the same amount within this window is sent back to the same payment page.
    'reuse_minutes' => 30,
];
