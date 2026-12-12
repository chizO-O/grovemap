<?php
namespace App\Services\Xendit;
use Illuminate\Http\Client\PendingRequest;
use Illuminate\Support\Facades\Http;
use RuntimeException;

/** Thin wrapper over Xendit's Invoice API. Uses Laravel's built-in HTTP client, no extra package needed. */
class XenditClient {
 private function http():PendingRequest {
  $key=config('xendit.secret_key');
  if(!$key)throw new RuntimeException('Xendit is not configured: XENDIT_SECRET_KEY is empty.');
  // Xendit uses HTTP Basic auth: secret key as the username, empty password.
  return Http::withBasicAuth($key,'')->acceptJson()->timeout(20);
 }
 private function url(string $path):string {return rtrim(config('xendit.base_url'),'/').$path;}
 private function fail(string $what,$response):never {
  throw new RuntimeException('Xendit rejected the '.$what.': '.($response->json('message') ?? ('HTTP '.$response->status())));
 }

 /** @return array Created invoice, containing at least 'id' and 'invoice_url'. */
 public function createInvoice(array $payload):array {
  $response=$this->http()->asJson()->post($this->url('/v2/invoices'),$payload);
  if($response->failed())$this->fail('invoice request',$response);
  $invoice=$response->json();
  if(!is_array($invoice) || empty($invoice['id']) || empty($invoice['invoice_url']))
   throw new RuntimeException('Xendit returned an unexpected invoice response.');
  return $invoice;
 }

 /** @return array The invoice as Xendit currently knows it (status, amount, paid_amount, external_id...). */
 public function getInvoice(string $invoiceId):array {
  $response=$this->http()->get($this->url('/v2/invoices/'.rawurlencode($invoiceId)));
  if($response->failed())$this->fail('invoice lookup',$response);
  $invoice=$response->json();
  if(!is_array($invoice) || empty($invoice['id']))throw new RuntimeException('Xendit returned an unexpected invoice lookup response.');
  return $invoice;
 }
}
