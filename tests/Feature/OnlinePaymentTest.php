<?php
namespace Tests\Feature;
use App\Models\{Buyer,Location,OnlinePaymentAttempt,Payment,PaymentAccount,PaymentAuditLog,PropertyProject,User};
use App\Services\{AccountLedger,Money,ScheduleBuilder};
use App\Services\Xendit\XenditCallbackToken;
use Illuminate\Foundation\Testing\RefreshDatabase;
use Illuminate\Support\Facades\Http;
use Illuminate\Support\Str;
use Tests\TestCase;

class OnlinePaymentTest extends TestCase {
 use RefreshDatabase;
 private const TOKEN='cb_token_unit_test';
 private const INVOICE_ID='inv_unit_1';
 private User $buyerUser;private User $otherBuyerUser;private User $cashier;private User $secretary;private Buyer $buyer;private PaymentAccount $account;
 /** What Xendit's "get invoice" API will answer; tests change this to simulate PAID / PENDING / etc. */
 private array $remoteInvoice=[];

 protected function setUp():void {
  parent::setUp();
  config(['xendit.secret_key'=>'xnd_development_unit','xendit.callback_token'=>self::TOKEN,'xendit.verify_with_api'=>true,'xendit.min_amount_cents'=>10000,'xendit.payment_methods'=>[]]);
  $this->secretary=User::create(['name'=>'Secretary','email'=>'sec@example.test','password'=>'Password123!','role'=>'admin']);
  $this->cashier=User::create(['name'=>'Cashier','email'=>'cash@example.test','password'=>'Password123!','role'=>'cashier']);
  $this->buyerUser=User::create(['name'=>'Buyer One','email'=>'b1@example.test','password'=>'Password123!','role'=>'buyer']);
  $this->otherBuyerUser=User::create(['name'=>'Buyer Two','email'=>'b2@example.test','password'=>'Password123!','role'=>'buyer']);
  $this->buyer=Buyer::create(['user_id'=>$this->buyerUser->id,'buyer_code'=>'BUY-0001','full_name'=>'Buyer One','email'=>'b1@example.test','registered_at'=>'2026-01-01','created_by'=>$this->secretary->id]);
  Buyer::create(['user_id'=>$this->otherBuyerUser->id,'buyer_code'=>'BUY-0002','full_name'=>'Buyer Two','registered_at'=>'2026-01-01','created_by'=>$this->secretary->id]);
  $location=Location::create(['name'=>'Toril']);
  $project=PropertyProject::create(['location_id'=>$location->id,'name'=>'Sample Development Alpha','active'=>true]);
  // 120,000 over 12 months => 12 installments of 10,000.
  $this->account=PaymentAccount::create(['account_code'=>'A-'.Str::random(8),'buyer_id'=>$this->buyer->id,'location_id'=>$location->id,'property_project_id'=>$project->id,
   'block_number'=>'3','lot_number'=>'12','contract_reference'=>'CON-'.Str::random(8),'agreement_date'=>'2025-12-01','contract_amount'=>'120000.00','payment_type'=>'installment',
   'down_payment'=>'0.00','installment_months'=>12,'first_due_date'=>'2026-01-15','activated_at'=>'2026-01-01','created_by'=>$this->secretary->id]);
  app(ScheduleBuilder::class)->build($this->account);
 }

 // ---------- helpers ----------
 /** POST /v2/invoices creates; GET /v2/invoices/{id} answers with $this->remoteInvoice. */
 private function fakeGateway():void {
  Http::fake(function($request){
   if($request->method()==='POST')return Http::response(['id'=>self::INVOICE_ID,'external_id'=>$request['external_id'],'status'=>'PENDING','invoice_url'=>'https://checkout.xendit.co/web/'.self::INVOICE_ID],200);
   return Http::response($this->remoteInvoice,200);
  });
 }
 private function startCheckout(string $amount='10000.00'):OnlinePaymentAttempt {
  $this->fakeGateway();
  $this->actingAs($this->buyerUser)->post(route('online-payments.store',$this->account),['amount'=>$amount])->assertRedirect('https://checkout.xendit.co/web/'.self::INVOICE_ID);
  return OnlinePaymentAttempt::firstOrFail();
 }
 private function paidInvoice(OnlinePaymentAttempt $a,array $over=[]):array {
  $cents=Money::cents($a->amount);
  return array_merge(['id'=>self::INVOICE_ID,'external_id'=>$a->reference_number,'status'=>'PAID','amount'=>$cents/100,'paid_amount'=>$cents/100,'currency'=>'PHP',
   'payment_method'=>'EWALLET','payment_channel'=>'GCASH','payment_id'=>'pay_unit_1'],$over);
 }
 /** Simulates Xendit: the invoice is PAID on their side AND they call our webhook. */
 private function xenditPays(OnlinePaymentAttempt $a,array $over=[],?string $token=self::TOKEN){
  $this->remoteInvoice=$this->paidInvoice($a,$over);
  return $this->deliver($this->remoteInvoice,$token);
 }
 private function deliver(array $payload,?string $token=self::TOKEN){
  $server=['CONTENT_TYPE'=>'application/json'];
  if($token!==null)$server['HTTP_X_CALLBACK_TOKEN']=$token;
  return $this->call('POST','/webhooks/xendit',[],[],[],$server,json_encode($payload));
 }
 private function snapshot():array {return app(AccountLedger::class)->snapshot($this->account->fresh());}

 // ---------- starting a checkout ----------
 public function test_buyer_is_redirected_to_xendit_and_nothing_is_credited_yet():void {
  $attempt=$this->startCheckout('10000.00');
  $this->assertSame('pending',$attempt->status);$this->assertSame(self::INVOICE_ID,$attempt->checkout_session_id);
  $this->assertSame(0,Payment::count());$this->assertSame(0,$this->snapshot()['paid_cents']);
  Http::assertSent(function($request)use($attempt){
   return $request->method()==='POST' && $request->url()==='https://api.xendit.co/v2/invoices'
    && $request->hasHeader('Authorization','Basic '.base64_encode('xnd_development_unit:'))
    && $request['external_id']===$attempt->reference_number && (float)$request['amount']===10000.0 && $request['currency']==='PHP'
    && $request['payer_email']==='b1@example.test' && str_contains($request['success_redirect_url'],$attempt->reference_number)
    && str_contains($request['failure_redirect_url'],'cancelled=1') && !isset($request['payment_methods']);
  });
 }
 public function test_amount_rules_are_enforced_before_calling_xendit():void {
  Http::fake();$url=route('online-payments.store',$this->account);
  $this->actingAs($this->buyerUser)->post($url,['amount'=>'120000.01'])->assertSessionHasErrors('amount');   // above outstanding
  $this->actingAs($this->buyerUser)->post($url,['amount'=>'50.00'])->assertSessionHasErrors('amount');       // below minimum
  $this->actingAs($this->buyerUser)->post($url,['amount'=>'abc'])->assertSessionHasErrors('amount');
  $this->actingAs($this->buyerUser)->post($url,['amount'=>'-5'])->assertSessionHasErrors('amount');
  Http::assertNothingSent();$this->assertSame(0,OnlinePaymentAttempt::count());
 }
 public function test_only_the_account_owner_buyer_can_pay_and_staff_cannot_use_the_buyer_route():void {
  $this->actingAs($this->otherBuyerUser)->get(route('online-payments.create',$this->account))->assertForbidden();
  $this->actingAs($this->otherBuyerUser)->post(route('online-payments.store',$this->account),['amount'=>'1000'])->assertForbidden();
  $this->actingAs($this->cashier)->get(route('online-payments.create',$this->account))->assertForbidden();
  $this->actingAs($this->buyerUser)->get(route('online-payments.create',$this->account))->assertOk()->assertSee('Pay online')->assertSee('Xendit');
 }
 public function test_double_click_reuses_the_open_payment_page_instead_of_creating_two():void {
  $this->fakeGateway();$url=route('online-payments.store',$this->account);
  $this->actingAs($this->buyerUser)->post($url,['amount'=>'10000'])->assertRedirect();
  $this->actingAs($this->buyerUser)->post($url,['amount'=>'10000.00'])->assertRedirect();
  $this->assertSame(1,OnlinePaymentAttempt::count());Http::assertSentCount(1);
 }
 public function test_configured_payment_methods_are_forwarded_to_xendit():void {
  config(['xendit.payment_methods'=>['GCASH','PAYMAYA']]);$this->startCheckout();
  Http::assertSent(fn($r)=>$r->method()==='POST' && $r['payment_methods']===['GCASH','PAYMAYA']);
 }
 public function test_gateway_failure_marks_attempt_failed_and_shows_a_friendly_error():void {
  Http::fake(['api.xendit.co/*'=>Http::response(['error_code'=>'API_VALIDATION_ERROR','message'=>'amount invalid'],400)]);
  $this->actingAs($this->buyerUser)->post(route('online-payments.store',$this->account),['amount'=>'10000'])->assertSessionHasErrors('amount');
  $this->assertSame('failed',OnlinePaymentAttempt::firstOrFail()->status);$this->assertSame(0,Payment::count());
 }

 // ---------- the callback: the only thing that credits money ----------
 public function test_verified_callback_posts_the_payment_and_allocates_it_automatically():void {
  $this->travelTo(\Illuminate\Support\Carbon::parse('2026-01-15 12:00:00')); 
  $attempt=$this->startCheckout('10000.00');
  $this->xenditPays($attempt)->assertOk()->assertJson(['outcome'=>'posted']);
  $payment=Payment::firstOrFail();
  $this->assertSame('online',$payment->source);$this->assertSame('GCash',$payment->method);$this->assertSame('pay_unit_1',$payment->reference_number);
  $this->assertSame('regular',$payment->entry_type);$this->assertSame('posted',$payment->status);$this->assertSame(1000000,Money::cents($payment->amount));
  $snap=$this->snapshot();
  $this->assertSame(1000000,$snap['paid_cents']);$this->assertSame(11000000,$snap['outstanding_cents']);
  $this->assertSame('Paid',$snap['installments'][0]['state']);                       // earliest installment settled
  $this->assertSame(1000000,Money::cents($payment->allocations()->sum('amount')));
  $attempt->refresh();$this->assertSame('paid',$attempt->status);$this->assertSame($payment->id,$attempt->payment_id);
  $this->assertTrue(PaymentAuditLog::where('payment_id',$payment->id)->where('action','payment_recorded')->exists());
  $this->assertTrue(PaymentAuditLog::where('payment_id',$payment->id)->where('action','online_payment_confirmed')->exists());
  Http::assertSent(fn($r)=>$r->method()==='GET' && $r->url()==='https://api.xendit.co/v2/invoices/'.self::INVOICE_ID);   // we asked Xendit to confirm
 }
 public function test_payment_channels_map_to_readable_methods():void {
  $attempt=$this->startCheckout('10000.00');
  $this->xenditPays($attempt,['payment_channel'=>'PAYMAYA'])->assertOk();$this->assertSame('Maya',Payment::firstOrFail()->method);
 }
 public function test_card_payment_is_labelled_card_and_falls_back_to_invoice_id_without_payment_id():void {
  $attempt=$this->startCheckout('10000.00');
  $this->xenditPays($attempt,['payment_method'=>'CREDIT_CARD','payment_channel'=>null,'payment_id'=>null])->assertOk();
  $p=Payment::firstOrFail();$this->assertSame('Card',$p->method);$this->assertSame(self::INVOICE_ID,$p->reference_number);
 }
 public function test_partial_amounts_split_across_installments_like_manual_payments_do():void {
  $this->travelTo(\Illuminate\Support\Carbon::parse('2026-01-15 12:00:00')); 
  $attempt=$this->startCheckout('15000.00');
  $this->xenditPays($attempt)->assertOk();
  $snap=$this->snapshot();$this->assertSame('Paid',$snap['installments'][0]['state']);$this->assertSame(500000,$snap['installments'][1]['paid_cents']);
 }
 public function test_callbacks_without_the_right_token_are_rejected_and_credit_nothing():void {
  $attempt=$this->startCheckout('10000.00');$payload=$this->paidInvoice($attempt);$this->remoteInvoice=$payload;
  $this->deliver($payload,null)->assertStatus(401);                 // no header
  $this->deliver($payload,'')->assertStatus(401);                   // empty header
  $this->deliver($payload,'wrong-token')->assertStatus(401);        // wrong token
  config(['xendit.callback_token'=>'']);                             // server misconfigured: must never accept anything
  $this->deliver($payload,'')->assertStatus(401);$this->deliver($payload,self::TOKEN)->assertStatus(401);
  $this->assertSame(0,Payment::count());$this->assertSame('pending',$attempt->fresh()->status);
  Http::assertNotSent(fn($r)=>$r->method()==='GET');                 // rejected before we even called Xendit
 }
 public function test_a_callback_claiming_paid_is_not_trusted_when_xendit_says_the_invoice_is_pending():void {
  $attempt=$this->startCheckout('10000.00');
  $this->remoteInvoice=$this->paidInvoice($attempt,['status'=>'PENDING','paid_amount'=>null]);          // the truth at Xendit
  $this->deliver($this->paidInvoice($attempt))->assertStatus(500);                                      // forged / premature callback
  $this->assertSame(0,Payment::count());$this->assertSame('pending',$attempt->fresh()->status);
 }
 public function test_without_api_verification_the_callback_alone_is_enough_for_offline_demos():void {
  config(['xendit.verify_with_api'=>false]);
  $attempt=$this->startCheckout('10000.00');
  $this->deliver($this->paidInvoice($attempt))->assertOk()->assertJson(['outcome'=>'posted']);
  Http::assertNotSent(fn($r)=>$r->method()==='GET');
 }
 public function test_xendit_invoice_for_a_different_reference_is_parked_for_review():void {
  $attempt=$this->startCheckout('10000.00');
  $this->remoteInvoice=$this->paidInvoice($attempt,['external_id'=>'GM-SOMETHINGELSE']);
  $this->deliver($this->paidInvoice($attempt))->assertOk()->assertJson(['outcome'=>'needs_review']);
  $this->assertSame(0,Payment::count());
 }
 public function test_duplicate_deliveries_post_exactly_once():void {
  $attempt=$this->startCheckout('10000.00');
  $this->xenditPays($attempt)->assertJson(['outcome'=>'posted']);
  $this->deliver($this->remoteInvoice)->assertOk()->assertJson(['outcome'=>'duplicate']);
  $this->deliver($this->remoteInvoice)->assertOk()->assertJson(['outcome'=>'duplicate']);
  $this->assertSame(1,Payment::count());$this->assertSame(1000000,$this->snapshot()['paid_cents']);
 }
 public function test_money_collected_after_the_balance_was_settled_elsewhere_is_parked_for_review_not_lost():void {
  $attempt=$this->startCheckout('10000.00');
  // Meanwhile the buyer settles everything at the office.
  app(AccountLedger::class)->record($this->account,['paid_at'=>now()->toDateString(),'amount'=>'120000.00','method'=>'Cash','reference_number'=>'OR-1','entry_type'=>'regular','idempotency_key'=>(string)Str::uuid()],$this->cashier->id);
  $this->xenditPays($attempt)->assertOk()->assertJson(['outcome'=>'needs_review']);   // 200 so Xendit stops retrying
  $attempt->refresh();$this->assertSame('needs_review',$attempt->status);$this->assertStringContainsString('outstanding balance',$attempt->review_reason);
  $this->assertSame(1,Payment::count());$this->assertSame(0,$this->snapshot()['outstanding_cents']);        // no overpayment recorded
  $this->assertTrue(PaymentAuditLog::where('action','online_payment_needs_review')->exists());
  $this->actingAs($this->cashier)->get(route('online-payments.index'))->assertOk()->assertSee('need review');
 }
 public function test_underpayment_reported_by_xendit_is_not_credited():void {
  $attempt=$this->startCheckout('10000.00');
  $this->xenditPays($attempt,['paid_amount'=>5000])->assertOk()->assertJson(['outcome'=>'needs_review']);
  $this->assertSame(0,Payment::count());
 }
 public function test_unexpected_currency_is_not_credited():void {
  $attempt=$this->startCheckout('10000.00');
  $this->xenditPays($attempt,['currency'=>'USD'])->assertOk()->assertJson(['outcome'=>'needs_review']);
  $this->assertSame(0,Payment::count());
 }
 public function test_expired_invoice_closes_the_attempt_without_crediting_anything():void {
  $attempt=$this->startCheckout('10000.00');
  $this->deliver($this->paidInvoice($attempt,['status'=>'EXPIRED']))->assertOk()->assertJson(['outcome'=>'expired']);
  $this->assertSame('expired',$attempt->fresh()->status);$this->assertSame(0,Payment::count());
  $this->actingAs($this->buyerUser)->get(route('online-payments.result',$attempt->reference_number))->assertOk()->assertSee('Payment link expired');
  // an expired attempt is never reused: clicking Pay again creates a fresh payment page
  $this->actingAs($this->buyerUser)->post(route('online-payments.store',$this->account),['amount'=>'10000'])->assertRedirect();
  $this->assertSame(2,OnlinePaymentAttempt::count());
 }
 public function test_unknown_references_and_non_invoice_payloads_are_acknowledged_and_ignored():void {
  $attempt=$this->startCheckout('10000.00');
  $this->deliver(['id'=>'inv_ghost','external_id'=>'GM-DOESNOTEXIST','status'=>'PAID','amount'=>10000])->assertOk()->assertJson(['outcome'=>'ignored']);
  $this->deliver(['event'=>'payment.capture','data'=>['id'=>'x','status'=>'SUCCEEDED']])->assertOk()->assertJson(['handled'=>false]);
  $this->deliver(['hello'=>'world'])->assertOk()->assertJson(['handled'=>false]);
  $this->deliver($this->paidInvoice($attempt,['status'=>'PENDING']))->assertOk()->assertJson(['outcome'=>'ignored']);
  $this->assertSame(0,Payment::count());
 }
 public function test_token_check_is_exact_and_never_accepts_when_unconfigured():void {
  $this->assertTrue(XenditCallbackToken::valid('abc','abc'));
  $this->assertFalse(XenditCallbackToken::valid('abd','abc'));
  $this->assertFalse(XenditCallbackToken::valid('abc',''));$this->assertFalse(XenditCallbackToken::valid('',''));
  $this->assertFalse(XenditCallbackToken::valid(null,'abc'));$this->assertFalse(XenditCallbackToken::valid('abc',null));
 }

 // ---------- screens ----------
 public function test_result_page_reflects_status_and_is_private_to_the_buyer():void {
  $attempt=$this->startCheckout('10000.00');
  $this->actingAs($this->buyerUser)->get(route('online-payments.result',$attempt->reference_number))->assertOk()->assertSee('Confirming your payment');
  $this->actingAs($this->buyerUser)->get(route('online-payments.result',[$attempt->reference_number,'cancelled'=>1]))->assertOk()->assertSee('Payment not completed');
  $this->xenditPays($attempt)->assertOk();
  $this->actingAs($this->buyerUser)->get(route('online-payments.result',$attempt->reference_number))->assertOk()->assertSee('Payment received');
  $this->actingAs($this->otherBuyerUser)->get(route('online-payments.result',$attempt->reference_number))->assertForbidden();
 }
 public function test_account_page_shows_pay_button_to_buyers_and_labels_online_payments():void {
  $this->actingAs($this->buyerUser)->get(route('accounts.show',$this->account))->assertOk()->assertSee('Pay Online');
  $this->actingAs($this->cashier)->get(route('accounts.show',$this->account))->assertOk()->assertDontSee('Pay Online');
  $attempt=$this->startCheckout('10000.00');$this->xenditPays($attempt)->assertOk();
  $this->actingAs($this->buyerUser)->get(route('accounts.show',$this->account))->assertOk()->assertSee('Online (Xendit)');
  $this->actingAs($this->buyerUser)->get(route('payments.index'))->assertOk()->assertSee('pay_unit_1');
 }
 public function test_monitoring_list_is_staff_only():void {
  $this->actingAs($this->buyerUser)->get(route('online-payments.index'))->assertForbidden();
  $this->actingAs($this->secretary)->get(route('online-payments.index'))->assertOk()->assertSee('XENDIT');
 }
}
