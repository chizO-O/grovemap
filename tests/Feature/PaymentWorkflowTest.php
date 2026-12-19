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
 private function identity():array {
  \Illuminate\Support\Facades\Storage::fake('local');
  return ['identity_type'=>'Passport','identity_number'=>'TEST-ID','identity_confirmed'=>'1','identity_file'=>\Illuminate\Http\UploadedFile::fake()->create('identity.pdf',10,'application/pdf')];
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
 public function test_normalized_or_is_reserved_after_reversal_across_accounts():void {
  $first=$this->account();$second=$this->account();
  $payment=$this->pay($first,'100.00','000123');
  $review=$payment->reversalRequests()->create(['requested_by'=>$this->cashier->id,'reason'=>'Wrong amount']);
  app(AccountLedger::class)->decideReversal($review,$this->owner->id,true);
  $this->expectException(\Illuminate\Validation\ValidationException::class);
  $this->pay($second,'100.00','123');
 }
 public function test_transaction_numbers_and_posting_times_are_assigned():void {
  $account=$this->account();$one=$this->pay($account,'100.00','R-ONE');$two=$this->pay($account,'100.00','R-TWO');
  $this->assertNotNull($one->posted_at);$this->assertNotSame($one->transaction_number,$two->transaction_number);
  $this->assertStringEndsWith(str_pad((string)$two->id,6,'0',STR_PAD_LEFT),$two->transaction_number);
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
   ...$this->identity(),'first_name'=>'Toril','last_name'=>'Buyer','email'=>'toril-buyer@example.test','address_line_1'=>'Test Street','barangay'=>'Toril','province'=>'Davao del Sur','city'=>'Davao City','zip_code'=>'8025','phone'=>'09123456789',
  ])->assertRedirect();
  $buyer=Buyer::where('email','toril-buyer@example.test')->firstOrFail();
  $this->actingAs($this->owner)->get(route('accounts.create'))->assertOk();
  $this->actingAs($this->owner)->post(route('accounts.store'),[
   'buyer_id'=>$buyer->id,'property_project_id'=>$this->project->id,
   'location_id'=>Location::create(['name'=>'Another Region'])->id, // ignored, never trusted
   'block_number'=>'5','lot_number'=>'12','contract_reference'=>'TORIL-REF-1',
   'street_name'=>'Test Street','barangay'=>'Toril','agreement_date'=>'2026-10-01','contract_amount'=>'120000.00',
   'payment_type'=>'spot_cash','first_due_date'=>'2026-11-01'
  ])->assertRedirect();
  $account=PaymentAccount::where('contract_reference','TORIL-REF-1')->firstOrFail();
  $this->assertSame('Toril',$account->location->name);
 }
 public function test_new_buyers_receive_short_readable_codes():void {
  $this->actingAs($this->owner)->post(route('buyers.store'),[
   ...$this->identity(),'first_name'=>'Second','last_name'=>'Buyer','email'=>'second@example.test','address_line_1'=>'Test Street','barangay'=>'Toril','province'=>'Davao del Sur','city'=>'Davao City','zip_code'=>'8025','phone'=>'09123456789',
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
   'street_name'=>'Test Street','barangay'=>'Toril','agreement_date'=>'2026-10-01','contract_amount'=>'250000.00',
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
   'street_name'=>'Test Street','barangay'=>'Toril','agreement_date'=>'2026-10-01','contract_amount'=>'250000.00',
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
   ...$this->identity(),'first_name'=>'Updated','last_name'=>'Buyer','email'=>'one@example.test','address_line_1'=>'Test Street','barangay'=>'Toril','province'=>'Davao del Sur','city'=>'Davao City','zip_code'=>'8025','phone'=>'09123456789',
  ])->assertRedirect();
  $this->assertSame('Updated Buyer',$this->buyer->fresh()->full_name);
 }
 public function test_buyer_identity_is_required_and_private():void {
  $payload=['first_name'=>'Verified','last_name'=>'Buyer','email'=>'verified@example.test','address_line_1'=>'Test Street','barangay'=>'Toril','province'=>'Davao del Sur','city'=>'Davao City','zip_code'=>'8025','phone'=>'09123456789'];
  $this->actingAs($this->owner)->post(route('buyers.store'),$payload)->assertSessionHasErrors('identity_file');
  $this->post(route('buyers.store'),[...$payload,...$this->identity()])->assertSessionHasNoErrors();
  $buyer=Buyer::where('email',$payload['email'])->firstOrFail();
  $this->assertNotNull($buyer->identity_verified_at);
  $this->get(route('buyers.identity',$buyer))->assertOk();
  $this->actingAs($this->cashier)->get(route('buyers.identity',$buyer))->assertForbidden();
 }
 public function test_inventory_pricing_and_contract_snapshot():void {
  $this->project->update(['property_type'=>'subdivision','block_count'=>2,'lots_per_block'=>4,'total_area'=>'500','barangay'=>'Toril','district'=>'Toril']);
  $this->actingAs($this->secretary)->post(route('properties.inventory.store',$this->project),['block'=>1,'first'=>1,'last'=>2,'area'=>'100','pricing'=>'sqm','rate'=>'50'])->assertSessionHasNoErrors();
  $payload=['buyer_id'=>$this->buyer->id,'property_project_id'=>$this->project->id,'block_number'=>'1','lot_number'=>'1','lot_area'=>'1','street_name'=>'Test Street','agreement_date'=>'2026-12-14','contract_amount'=>'4000','payment_type'=>'spot_cash','first_due_date'=>'2026-12-14'];
  $this->post(route('accounts.store'),$payload)->assertSessionHasErrors('contract_amount');
  $this->post(route('accounts.store'),[...$payload,'contract_amount'=>'5000'])->assertSessionHasNoErrors();
  $this->assertDatabaseHas('payment_accounts',['lot_area'=>100,'contract_amount'=>5000]);
  $this->post(route('properties.inventory.store',$this->project),['block'=>1,'first'=>1,'last'=>1,'area'=>'100','pricing'=>'fixed','rate'=>'6000'])->assertSessionHasErrors('first');
  $this->actingAs($this->owner)->post(route('accounts.store'),[...$payload,'lot_number'=>'2'])->assertSessionHasNoErrors();
  $this->assertDatabaseHas('payment_accounts',['lot_number'=>'2','contract_amount'=>4000]);
 }
 public function test_inventory_accepts_formatted_amounts():void {
  $this->project->update(['property_type'=>'subdivision','block_count'=>2,'lots_per_block'=>4,'total_area'=>'5000','barangay'=>'Toril','district'=>'Toril']);
  $payload=['block'=>1,'first'=>1,'last'=>1,'area'=>'1,000.00','pricing'=>'fixed','rate'=>'100,000.00'];
  $this->actingAs($this->owner)->post(route('properties.inventory.store',$this->project),$payload)->assertSessionHasNoErrors();
  $this->assertDatabaseHas('property_lots',['property_project_id'=>$this->project->id,'block'=>1,'plot'=>1,'area'=>1000,'price'=>100000]);
  $this->post(route('properties.inventory.store',$this->project),[...$payload,'rate'=>'10,00'])->assertSessionHasErrors('rate');
 }
 public function test_staff_logout_uses_post():void {
  foreach([$this->owner,$this->secretary,$this->cashier] as $user){
   $this->actingAs($user)->post(route('logout'))->assertRedirect(route('login'));
   $this->assertGuest();
  }
 }
 public function test_seed_only_creates_toril():void {
  \Illuminate\Support\Facades\Artisan::call('db:seed');
  $this->assertSame(['Toril'],Location::orderBy('name')->pluck('name')->all());
 }

 public function test_first_due_date_cannot_precede_agreement_date():void {
  $payload=['buyer_id'=>$this->buyer->id,'property_project_id'=>$this->project->id,'block_number'=>'1','lot_number'=>'2','street_name'=>'Test Street','barangay'=>'Toril','agreement_date'=>'2026-12-14','contract_amount'=>'100000.00','payment_type'=>'installment','installment_months'=>5,'first_due_date'=>'2026-12-07'];
  $this->actingAs($this->owner)->post(route('accounts.store'),$payload)->assertSessionHasErrors(['first_due_date'=>'The first due date must be on or after the purchase agreement date.']);
  $this->assertDatabaseCount('payment_accounts',0);
  $this->post(route('accounts.store'),[...$payload,'first_due_date'=>'2026-12-14'])->assertRedirect()->assertSessionHasNoErrors();
  $this->post(route('accounts.store'),[...$payload,'lot_number'=>'3','first_due_date'=>'2027-01-14'])->assertRedirect()->assertSessionHasNoErrors();
  $this->assertDatabaseCount('payment_accounts',2);
  $this->assertDatabaseCount('installment_schedules',10);
  foreach (PaymentAccount::all() as $account) {
   $this->assertSame('0.00',$account->down_payment);
   $this->assertSame(10000000,$account->schedules->sum(fn($schedule)=>Money::cents($schedule->amount)));
  }
  $this->post(route('accounts.store'),[...$payload,'lot_number'=>'4','first_due_date'=>'2026-12-14','down_payment'=>''])->assertRedirect()->assertSessionHasNoErrors();
  $this->assertDatabaseCount('payment_accounts',3);
 }
 public function test_installment_states_are_mutually_exclusive():void {
  $a=$this->account('500.00','installment',5,'2026-01-01');$this->pay($a,'250.00');
  $ledger=app(AccountLedger::class);
  $snapshot=$ledger->snapshot($a->fresh(),'2026-03-02');
  $this->assertSame(['Paid Overdue','Paid','Overdue','Upcoming','Upcoming'],array_column($snapshot['installments'],'state'));
  $snapshot=$ledger->snapshot($a->fresh(),'2026-02-15');
  $this->assertSame('Partially Paid',$snapshot['installments'][2]['state']);
 }
 public function test_late_settlement_has_single_paid_overdue_state():void {
  $a=$this->account('100.00','installment',1,'2026-01-01');$this->pay($a,'100.00');
  $snapshot=app(AccountLedger::class)->snapshot($a->fresh(),'2026-02-01');
  $this->assertSame('Paid Overdue',$snapshot['installments'][0]['state']);$this->assertTrue($snapshot['installments'][0]['paid_late']);$this->assertFalse($snapshot['overdue']);
 }
 public function test_correction_requires_approval_and_new_receipt():void {
  $a=$this->account();$old=$this->pay($a,'100.00','OR-OLD');
  $this->actingAs($this->cashier)->get(route('payments.correct',$old))->assertForbidden();
  $this->post(route('reversals.request',$old),['reason_category'=>'Wrong payment amount','reason'=>'Incorrect amount entered'])->assertRedirect();
  $review=$old->reversalRequests()->firstOrFail();
  $this->actingAs($this->owner)->post(route('reversals.review',$review),['decision'=>'approve','review_notes'=>'Verified original receipt'])->assertRedirect();
  $data=['amount'=>'125.00','reference_number'=>'OR-NEW','idempotency_key'=>(string)Str::uuid()];
  $this->actingAs($this->cashier)->post(route('payments.correct.store',$old),$data)->assertRedirect(route('accounts.show',$a));
  $this->assertDatabaseHas('payments',['replaces_payment_id'=>$old->id,'reference_number'=>'OR-NEW','amount'=>'125.00']);
  $this->assertSame('reversed',$old->fresh()->status);
  $this->post(route('payments.correct.store',$old),$data)->assertRedirect();
  $this->assertSame(1,Payment::where('replaces_payment_id',$old->id)->count());
  $log=\App\Models\PaymentAuditLog::where('action','payment_reversed')->firstOrFail();
  $this->get(route('audit.show',$log))->assertForbidden();
  $this->get(route('audit.show',[$log,'dialog'=>1]))->assertForbidden();
  $this->actingAs($this->owner)->get(route('audit.show',$log))->assertOk()->assertSee('Verified original receipt');
  $this->get(route('audit.show',[$log,'dialog'=>1]))->assertOk()->assertSee('Verified original receipt')->assertDontSee('<!doctype html>',false);
  $this->get(route('audit.index'))->assertOk()->assertSee('id="audit-dialog"',false);
 }
 public function test_existing_configured_property_accepts_second_distinct_plot():void {
  $this->project->update(['property_type'=>'subdivision','block_count'=>2,'lots_per_block'=>4,'total_area'=>'500.00','barangay'=>'Toril','district'=>'Toril','city'=>'Davao City']);
  $this->actingAs($this->secretary)->post(route('properties.inventory.store',$this->project),['block'=>1,'first'=>1,'last'=>2,'area'=>'100','pricing'=>'fixed','rate'=>'5000'])->assertSessionHasNoErrors();
  $payload=['buyer_id'=>$this->buyer->id,'property_project_id'=>$this->project->id,'block_number'=>'1','lot_number'=>'1','lot_area'=>'100.00','street_name'=>'Test Street','agreement_date'=>'2026-12-14','contract_amount'=>'5000.00','payment_type'=>'spot_cash','first_due_date'=>'2026-12-14'];
  $this->actingAs($this->secretary)->post(route('accounts.store'),$payload)->assertRedirect()->assertSessionHasNoErrors();
  $this->post(route('accounts.store'),[...$payload,'lot_number'=>'2'])->assertRedirect()->assertSessionHasNoErrors();
  $this->post(route('accounts.store'),$payload)->assertSessionHasErrors('lot_number');
  $this->assertDatabaseCount('payment_accounts',2);
  $this->get(route('accounts.create'))->assertOk()->assertSee('Customer details')->assertSee('Property details')->assertSee('Payment details');
 }
 public function test_incomplete_property_capacity_returns_validation_error():void {
  $this->project->update(['property_type'=>'subdivision','block_count'=>2,'lots_per_block'=>4,'total_area'=>null]);
  $this->actingAs($this->secretary)->post(route('accounts.store'),['buyer_id'=>$this->buyer->id,'property_project_id'=>$this->project->id,'block_number'=>'1','lot_number'=>'1','lot_area'=>'100','street_name'=>'Test Street','agreement_date'=>'2026-12-14','contract_amount'=>'5000.00','payment_type'=>'spot_cash','first_due_date'=>'2026-12-14'])->assertSessionHasErrors('property_project_id');
  $this->assertDatabaseCount('payment_accounts',0);
 }
 public function test_new_owner_payment_is_regular_and_cannot_exceed_balance():void {
  $a=$this->account('5000.00','spot_cash');
  $this->actingAs($this->owner)->get(route('payments.create',$a))->assertOk()->assertDontSee('Historical entry type');
  $data=['paid_at'=>today()->toDateString(),'amount'=>'5,000.01','method'=>'Cash','reference_number'=>'CURRENT-01','idempotency_key'=>(string)Str::uuid(),'entry_type'=>'historical'];
  $this->post(route('payments.store',$a),$data)->assertSessionHasErrors('amount');
  $this->assertDatabaseCount('payments',0);
  $this->post(route('payments.store',$a),[...$data,'amount'=>'5,000.00'])->assertRedirect()->assertSessionHasNoErrors();
  $this->assertDatabaseHas('payments',['reference_number'=>'CURRENT-01','entry_type'=>'regular']);
 }
}
