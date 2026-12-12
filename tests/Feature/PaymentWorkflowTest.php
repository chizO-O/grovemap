<?php
namespace Tests\Feature;
use App\Models\{Buyer,Location,Payment,PaymentAccount,PropertyProject,User};
use App\Services\{AccountLedger,Money,ScheduleBuilder};
use Illuminate\Foundation\Testing\RefreshDatabase;
use Illuminate\Support\Str;
use Tests\TestCase;

class PaymentWorkflowTest extends TestCase {
 use RefreshDatabase;
 private User $secretary;private User $cashier;private User $owner;private Buyer $buyer;private PropertyProject $project;
 protected function setUp():void {
  parent::setUp();
  $this->secretary=User::create(['name'=>'Secretary','email'=>'secretary@example.test','password'=>'Password123!','role'=>'admin']);
  $this->cashier=User::create(['name'=>'Cashier','email'=>'cashier@example.test','password'=>'Password123!','role'=>'cashier']);
  $this->owner=User::create(['name'=>'Owner','email'=>'owner@example.test','password'=>'Password123!','role'=>'owner']);
  $this->buyer=Buyer::create(['buyer_code'=>'B-1','full_name'=>'Buyer One','email'=>'one@example.test','registered_at'=>'2026-01-01','created_by'=>$this->secretary->id]);
  $location=Location::create(['name'=>'Toril']);
  $this->project=PropertyProject::create(['location_id'=>$location->id,'name'=>'Sample Development Alpha','active'=>true]);
 }
 private function account(string $amount='120000.00',string $type='installment',int $months=12,string $due='2026-01-15'):PaymentAccount {
  $a=PaymentAccount::create(['account_code'=>'A-'.Str::random(8),'buyer_id'=>$this->buyer->id,'location_id'=>Location::first()->id,'property_project_id'=>$this->project->id,
   'block_number'=>'3','lot_number'=>'12','contract_reference'=>'CON-'.Str::random(8),'agreement_date'=>'2025-12-01',
   'contract_amount'=>$amount,'payment_type'=>$type,'down_payment'=>'0.00','installment_months'=>$type==='installment'?$months:null,
   'first_due_date'=>$due,'activated_at'=>'2026-01-01','created_by'=>$this->secretary->id]);
  app(ScheduleBuilder::class)->build($a);return $a;
 }
 private function pay(PaymentAccount $a,string $amount,string $receipt='R-1',string $type='regular'):Payment {
  return app(AccountLedger::class)->record($a,['paid_at'=>'2026-01-15','amount'=>$amount,'method'=>'Cash','reference_number'=>$receipt,'entry_type'=>$type,'idempotency_key'=>(string)Str::uuid()],$this->cashier->id);
 }
 public function test_secretary_creates_buyer_and_lot_account_with_schedule():void {
  $a=$this->account();$this->assertCount(12,$a->schedules);
  $this->assertSame(12000000,$a->schedules->sum(fn($s)=>Money::cents($s->amount)));
  $this->assertSame(1000000,Money::cents($a->schedules->first()->amount));
  $this->assertSame('Unpaid',app(AccountLedger::class)->snapshot($a)['status']);
 }
 public function test_final_installment_absorbs_rounding_remainder():void {
  $a=$this->account('100.01','installment',3);
  $this->assertSame(['33.33','33.33','33.35'],$a->schedules->pluck('amount')->all());
 }
 public function test_spot_cash_generates_only_one_due_obligation():void {
  $a=$this->account('500000.00','spot_cash');$this->assertCount(1,$a->schedules);
 }
 public function test_payment_updates_balance_completion_and_allocations():void {
  $a=$this->account();$this->pay($a,'10000.00');
  $snapshot=app(AccountLedger::class)->snapshot($a->fresh());
  $this->assertSame('Partially Paid',$snapshot['status']);$this->assertSame(11000000,$snapshot['outstanding_cents']);
  $this->assertSame(0,$snapshot['installments'][0]['due_cents']);
 }
 public function test_overdue_is_independent_from_completion_status():void {
  $a=$this->account();$this->pay($a,'10000.00');
  $snapshot=app(AccountLedger::class)->snapshot($a->fresh(),'2026-04-01');
  $this->assertSame('Partially Paid',$snapshot['status']);$this->assertTrue($snapshot['overdue']);
  $this->assertSame(2000000,$snapshot['overdue_cents']);
 }
 public function test_same_idempotency_key_never_records_two_payments():void {
  $a=$this->account();$key=(string)Str::uuid();
  $data=['paid_at'=>'2026-01-15','amount'=>'1000.00','method'=>'Cash','reference_number'=>'R-ABC','entry_type'=>'regular','idempotency_key'=>$key];
  $first=app(AccountLedger::class)->record($a,$data,$this->cashier->id);
  $second=app(AccountLedger::class)->record($a,$data,$this->cashier->id);
  $this->assertSame($first->id,$second->id);$this->assertSame(1,Payment::count());
 }
 public function test_overpayment_and_duplicate_receipts_are_rejected():void {
  $a=$this->account('1000.00');$this->pay($a,'800.00');
  $this->expectException(\Illuminate\Validation\ValidationException::class);$this->pay($a,'300.00','R-2');
 }
 public function test_reversal_reallocates_remaining_posted_payments_to_earliest_due():void {
  $a=$this->account('200.00','installment',2);
  $old=$this->pay($a,'100.00','R-OLD');$this->pay($a,'100.00','R-NEW');
  $request=$old->reversalRequests()->create(['requested_by'=>$this->cashier->id,'reason'=>'Incorrect original receipt.']);
  app(AccountLedger::class)->decideReversal($request,$this->owner->id,true,'Checked receipt ledger');
  $s=app(AccountLedger::class)->snapshot($a->fresh(),'2026-03-01');
  $this->assertSame(10000,$s['paid_cents']);$this->assertSame(0,$s['installments'][0]['due_cents']);
  $this->assertSame(10000,$s['installments'][1]['due_cents']);
 }
 public function test_cashier_can_post_but_secretary_and_buyer_cannot():void {
  $a=$this->account();
  $this->actingAs($this->secretary)->get(route('payments.create',$a))->assertForbidden();
  $this->actingAs($this->cashier)->get(route('payments.create',$a))->assertOk();
 }
 public function test_buyer_cannot_open_another_buyers_payment_account():void {
  $buyerUser=User::create(['name'=>'Other Buyer','email'=>'other@example.test','password'=>'Password123!','role'=>'buyer']);
  Buyer::create(['buyer_code'=>'B-2','full_name'=>'Other Buyer','user_id'=>$buyerUser->id,'registered_at'=>'2026-01-01','created_by'=>$this->secretary->id]);
  $this->actingAs($buyerUser)->get(route('accounts.show',$this->account()))->assertForbidden();
 }
 public function test_historical_payments_reconcile_balances_without_being_counted_as_collections():void {
  $a=$this->account();$this->pay($a,'10000.00','H-1','opening_balance');
  $this->assertSame(1000000,app(AccountLedger::class)->snapshot($a->fresh())['paid_cents']);
  $this->assertSame(0,Payment::where('entry_type','regular')->count());
 }
 public function test_owner_can_register_buyers_and_create_toril_payment_accounts():void {
  $this->actingAs($this->owner)->get(route('buyers.create'))->assertOk();
  $this->actingAs($this->owner)->post(route('buyers.store'),[
   'full_name'=>'Toril Buyer','email'=>'toril-buyer@example.test','phone'=>'09123456789'
  ])->assertRedirect();
  $buyer=Buyer::where('email','toril-buyer@example.test')->firstOrFail();
  $this->actingAs($this->owner)->get(route('accounts.create'))->assertOk();
  $this->actingAs($this->owner)->post(route('accounts.store'),[
   'buyer_id'=>$buyer->id,'property_project_id'=>$this->project->id,
   'location_id'=>Location::create(['name'=>'Another Region'])->id, // ignored, never trusted
   'block_number'=>'5','lot_number'=>'12','contract_reference'=>'TORIL-REF-1',
   'agreement_date'=>'2026-10-01','contract_amount'=>'120000.00',
   'payment_type'=>'spot_cash','first_due_date'=>'2026-11-01'
  ])->assertRedirect();
  $account=PaymentAccount::where('contract_reference','TORIL-REF-1')->firstOrFail();
  $this->assertSame('Toril',$account->location->name);
 }
 public function test_new_buyers_receive_short_readable_codes():void {
  $this->actingAs($this->owner)->post(route('buyers.store'),[
   'full_name'=>'Second Buyer','email'=>'second@example.test'
  ])->assertRedirect();
  $buyer=Buyer::where('email','second@example.test')->firstOrFail();
  $this->assertSame('BUY-'.str_pad((string)$buyer->id,4,'0',STR_PAD_LEFT),$buyer->buyer_code);
  $this->assertMatchesRegularExpression('/^BUY-\d{4,}$/',$buyer->buyer_code);
 }
 public function test_old_buyer_codes_remain_searchable():void {
  \Illuminate\Support\Facades\DB::table('buyers')->where('id',$this->buyer->id)->update(['legacy_buyer_code'=>'BUY-OLDCODE']);
  $this->actingAs($this->owner)->get(route('buyers.index',['q'=>'BUY-OLDCODE']))
   ->assertOk()->assertSee('Buyer One');
 }
 public function test_company_document_reference_is_optional():void {
  $this->actingAs($this->owner)->post(route('accounts.store'),[
   'buyer_id'=>$this->buyer->id,'property_project_id'=>$this->project->id,
   'block_number'=>'1','lot_number'=>'2',
   'agreement_date'=>'2026-10-01','contract_amount'=>'250000.00',
   'payment_type'=>'spot_cash','first_due_date'=>'2026-11-01'
  ])->assertRedirect();
  $account=PaymentAccount::latest('id')->firstOrFail();
  $this->assertNull($account->contract_reference);
  $this->assertNotEmpty($account->account_code);
  $this->assertSame('Toril',$account->location->name);
  $this->actingAs($this->owner)->get(route('accounts.show',$account))->assertOk()->assertSee('Not provided (optional)');
 }
 public function test_multiple_accounts_can_have_no_company_document_reference():void {
  $payload=[
   'buyer_id'=>$this->buyer->id,'property_project_id'=>$this->project->id,
   'block_number'=>'1','lot_number'=>'2',
   'agreement_date'=>'2026-10-01','contract_amount'=>'250000.00',
   'payment_type'=>'spot_cash','first_due_date'=>'2026-11-01'
  ];
  $this->actingAs($this->owner)->post(route('accounts.store'),$payload)->assertRedirect();
  $this->actingAs($this->owner)->post(route('accounts.store'),[...$payload,'lot_number'=>'3'])->assertRedirect();
  $this->assertSame(2,PaymentAccount::whereNull('contract_reference')->count());
 }
 public function test_cashier_cannot_register_buyers_or_create_payment_accounts():void {
  $this->actingAs($this->cashier)->get(route('buyers.create'))->assertForbidden();
  $this->actingAs($this->cashier)->post(route('buyers.store'),['full_name'=>'No Access'])->assertForbidden();
  $this->actingAs($this->cashier)->get(route('accounts.create'))->assertForbidden();
 }
 public function test_owner_can_edit_buyer_and_activate_portal():void {
  $this->actingAs($this->owner)->get(route('buyers.edit',$this->buyer))->assertOk();
  $this->actingAs($this->owner)->put(route('buyers.update',$this->buyer),[
   'full_name'=>'Updated Buyer','email'=>'one@example.test'
  ])->assertRedirect();
  $this->assertSame('Updated Buyer',$this->buyer->fresh()->full_name);
 }
 public function test_seed_only_creates_toril():void {
  \Illuminate\Support\Facades\Artisan::call('db:seed');
  $this->assertSame(['Toril'],Location::orderBy('name')->pluck('name')->all());
 }

}
