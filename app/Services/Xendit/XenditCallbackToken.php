<?php
namespace App\Services\Xendit;

/**
 * Xendit does NOT sign webhook bodies. It sends the "webhook verification token" from your dashboard, unchanged,
 * in the x-callback-token header. We compare it in constant time and never accept anything when no token is configured.
 * Because a shared token is weaker than an HMAC signature, OnlinePayments also re-checks the invoice with Xendit's API.
 */
final class XenditCallbackToken {
 public static function valid(?string $received,?string $expected):bool {
  if($expected===null || $expected==='' || $received===null || $received==='')return false;
  return hash_equals(hash('sha256',$expected,true),hash('sha256',$received,true));
 }
}
