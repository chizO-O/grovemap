<?php
namespace App\Services\PayMongo;

/**
 * Verifies the `Paymongo-Signature` header: "t=<timestamp>,te=<test signature>,li=<live signature>".
 * Signature = HMAC-SHA256( "<t>.<raw request body>" ) keyed with the webhook endpoint's secret.
 * Compare `te` for test-mode events and `li` for live-mode events.
 *
 * We deliberately do NOT reject old timestamps: PayMongo retries failed deliveries up to 12 times and a
 * time window could make us drop a real payment. Replays are harmless because processing is idempotent.
 */
final class PayMongoSignature {
 public static function verify(string $rawBody,?string $header,string $secret,bool $live):bool {
  if($header===null || $header==='' || $secret==='')return false;
  $parts=[];
  foreach(explode(',',$header) as $piece){$kv=explode('=',trim($piece),2);if(count($kv)===2)$parts[trim($kv[0])]=trim($kv[1]);}
  $timestamp=$parts['t'] ?? '';$given=$parts[$live?'li':'te'] ?? '';
  if($timestamp==='' || $given==='')return false;
  return hash_equals(self::compute($timestamp,$rawBody,$secret),$given);
 }
 public static function compute(string $timestamp,string $rawBody,string $secret):string {
  return hash_hmac('sha256',$timestamp.'.'.$rawBody,$secret);
 }
}
