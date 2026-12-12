<?php
namespace App\Services\PayMongo;
use Illuminate\Support\Facades\Http;
use RuntimeException;

/** Thin wrapper over PayMongo's Hosted Checkout API (v2). Uses Laravel's built-in HTTP client, no extra package needed. */
class PayMongoClient {
 /** @return array The created checkout session: ['id'=>'cs_...','attributes'=>['checkout_url'=>...]] */
 public function createCheckoutSession(array $attributes):array {
  $key=config('paymongo.secret_key');
  if(!$key)throw new RuntimeException('PayMongo is not configured: PAYMONGO_SECRET_KEY is empty.');
  $response=Http::withBasicAuth($key,'')->acceptJson()->asJson()->timeout(20)
   ->post(rtrim(config('paymongo.base_url'),'/').'/v2/checkout_sessions',['data'=>['attributes'=>$attributes]]);
  if($response->failed()){
   $detail=$response->json('errors.0.detail') ?? ('HTTP '.$response->status());
   throw new RuntimeException('PayMongo rejected the checkout request: '.$detail);
  }
  $session=$response->json('data');
  if(!is_array($session) || empty($session['id']) || empty($session['attributes']['checkout_url']))
   throw new RuntimeException('PayMongo returned an unexpected checkout response.');
  return $session;
 }
}
