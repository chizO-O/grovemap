<?php
namespace App\Services\Xendit;
use App\Services\Money;

/**
 * An Invoice callback from Xendit, e.g.
 *   {"id":"593f4ed1...","external_id":"GM-ABC...","status":"PAID","amount":10000,"paid_amount":10000,
 *    "payment_method":"EWALLET","payment_channel":"GCASH","currency":"PHP","payment_id":"..."}
 * Invoice callbacks carry no "event" field; payloads that do (other Xendit products) are not ours and are ignored.
 */
final class XenditCallback {
 public function __construct(
  public readonly string $invoiceId,public readonly ?string $externalId,public readonly string $status,
  public readonly ?int $amountCents,public readonly ?int $paidAmountCents,public readonly ?string $currency,
  public readonly ?string $paymentMethod,public readonly ?string $paymentChannel,public readonly ?string $paymentId) {}

 public static function fromPayload(array $p):?self {
  if(isset($p['event']) || empty($p['id']) || !is_string($p['id']) || !isset($p['status']) || !is_string($p['status']))return null;
  return new self($p['id'],self::str($p['external_id'] ?? null),strtoupper($p['status']),self::cents($p['amount'] ?? null),
   self::cents($p['paid_amount'] ?? null),self::str($p['currency'] ?? null),self::str($p['payment_method'] ?? null),
   self::str($p['payment_channel'] ?? null),self::str($p['payment_id'] ?? null));
 }
 /** Same shape from the "get invoice" API response, so both sources go through one code path. */
 public static function fromInvoice(array $invoice):?self {return self::fromPayload($invoice);}

 public function isPaid():bool {return in_array($this->status,['PAID','SETTLED'],true);}
 public function isExpired():bool {return $this->status==='EXPIRED';}

 private static function str(mixed $v):?string {return is_scalar($v) && $v!=='' ? (string)$v : null;}
 private static function cents(mixed $v):?int {return is_numeric($v) ? Money::cents(number_format((float)$v,2,'.','')) : null;}
}
