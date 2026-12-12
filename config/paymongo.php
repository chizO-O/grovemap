<?php
return [
 // sk_test_... while developing (free, no real money). sk_live_... only after PayMongo approves your business.
 'secret_key'=>env('PAYMONGO_SECRET_KEY'),
 // whsec_... shown when you create the webhook endpoint in the PayMongo dashboard (test and live have different ones).
 'webhook_secret'=>env('PAYMONGO_WEBHOOK_SECRET'),
 'base_url'=>env('PAYMONGO_BASE_URL','https://api.paymongo.com'),
 // Comma separated PayMongo payment method ids offered on the hosted checkout page.
 'payment_methods'=>array_values(array_filter(array_map('trim',explode(',',(string)env('PAYMONGO_PAYMENT_METHODS','gcash,qrph,card'))))),
 // false = the company absorbs PayMongo's fee (buyer pays exactly the installment). true = fee is added on top for the buyer.
 'pass_on_fees'=>filter_var(env('PAYMONGO_PASS_ON_FEES',false),FILTER_VALIDATE_BOOL),
 // Smallest online payment, in pesos. PayMongo has a minimum charge; verify the current value in their docs.
 'min_amount_cents'=>((int)env('PAYMONGO_MIN_AMOUNT',100))*100,
 // A buyer who re-clicks "Pay" for the same amount within this window is sent back to the same checkout page.
 'reuse_minutes'=>30,
];
