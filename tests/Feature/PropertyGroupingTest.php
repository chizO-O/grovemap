<?php
namespace Tests\Feature;
use App\Models\{Buyer,Location,PaymentAccount,PropertyProject,User};
use App\Services\{AccountLedger,ScheduleBuilder};
use Illuminate\Foundation\Testing\RefreshDatabase;
use Illuminate\Support\Str;
use Tests\TestCase;

class PropertyGroupingTest extends TestCase {
 use RefreshDatabase;
 private User $owner;private User $cashier;private User $buyerUser;
 private Buyer $buyer;private PropertyProject $alpha;private PropertyProject $beta;
 protected function setUp():void {
  parent::setUp();
  $this->owner=User::create(['name'=>'Owner','email'=>'owner@testing.local','password'=>'Password123!','role'=>'owner']);
  $this->cashier=User::create(['name'=>'Cashier','email'=>'cashier@testing.local','password'=>'Password123!','role'=>'cashier']);
  $this->buyerUser=User::create(['name'=>'Buyer','email'=>'buyer@testing.local','password'=>'Password123!','role'=>'buyer']);
  $this->buyer=Buyer::create(['buyer_code'=>'BUY-0001','full_name'=>'Buyer One','email'=>'buyer@testing.local','user_id'=>$this->buyerUser->id,'registered_at'=>today(),'created_by'=>$this->owner->id]);
  $location=Location::create(['name'=>'Toril']);
  $this->alpha=PropertyProject::create(['location_id'=>$location->id,'name'=>'Sample Development Alpha']);
  $this->beta=PropertyProject::create(['location_id'=>$location->id,'name'=>'Sample Development Beta']);
 }
 private function account(?PropertyProject $property,string $block='2',string $lot='3'):PaymentAccount {
  $account=PaymentAccount::create([
   'account_code'=>'ACC-'.Str::upper(Str::random(10)),
   'buyer_id'=>$this->buyer->id,'location_id'=>Location::where('name','Toril')->value('id'),
   'property_project_id'=>$property?->id,'project_name'=>$property?->name,
   'block_number'=>$block,'lot_number'=>$lot,'agreement_date'=>'2026-01-01',
   'contract_amount'=>'120000.00','payment_type'=>'spot_cash','down_payment'=>'0.00',
   'first_due_date'=>'2026-11-01','activated_at'=>'2026-01-01','created_by'=>$this->owner->id
  ]);
  app(ScheduleBuilder::class)->build($account);
  return $account;
 }
 public function test_property_cards_are_grouped_by_development_inside_toril():void {
  $this->account($this->alpha,'2','3');$this->account($this->beta,'5','6');
  $this->actingAs($this->owner)->get(route('accounts.index'))->assertOk()
   ->assertSee('Sample Development Alpha')->assertSee('Sample Development Beta')
   ->assertSee('PROPERTY DIRECTORY');
  $this->actingAs($this->owner)->get(route('properties.show',$this->alpha))->assertOk()
   ->assertSee('Buyer One')->assertSee('B2 / L3')->assertDontSee('B5 / L6');
  $this->actingAs($this->cashier)->get(route('properties.show',$this->beta))->assertOk()->assertSee('B5 / L6');
 }
 public function test_new_account_must_select_an_actual_property_in_toril():void {
  $payload=['buyer_id'=>$this->buyer->id,'block_number'=>'2','lot_number'=>'3',
   'street_name'=>'Test Street','barangay'=>'Toril','agreement_date'=>'2026-10-01','contract_amount'=>'250000.00',
   'payment_type'=>'spot_cash','first_due_date'=>'2026-11-01'];
  $this->actingAs($this->owner)->post(route('accounts.store'),$payload)
   ->assertSessionHasErrors('property_project_id');
  $this->actingAs($this->owner)->post(route('accounts.store'),[...$payload,'property_project_id'=>$this->alpha->id,
   'location_id'=>999])->assertRedirect();
  $account=PaymentAccount::latest('id')->firstOrFail();
  $this->assertSame($this->alpha->id,$account->property_project_id);
  $this->assertSame('Toril',$account->location->name);
 }
 public function test_older_unassigned_accounts_are_visible_and_can_be_categorized_without_balance_changes():void {
  $account=$this->account(null);
  app(AccountLedger::class)->record($account,[
   'paid_at'=>'2026-10-01','amount'=>'2500.00','method'=>'Cash',
   'reference_number'=>'TEST-RECEIPT-1','entry_type'=>'regular','idempotency_key'=>(string)Str::uuid(),
  ],$this->cashier->id);
  $before=app(AccountLedger::class)->snapshot($account);
  $this->assertSame(250000,$before['paid_cents']);
  $this->actingAs($this->owner)->get(route('accounts.index'))->assertOk()->assertSee('Needs Property Assignment');
  $this->actingAs($this->owner)->put(route('accounts.assign-property',$account),[
   'property_project_id'=>$this->beta->id,
  ])->assertRedirect();
  $this->assertSame($this->beta->id,$account->fresh()->property_project_id);
  $after=app(AccountLedger::class)->snapshot($account->fresh());
  $this->assertSame($before['outstanding_cents'],$after['outstanding_cents']);
  $this->assertSame($before['paid_cents'],$after['paid_cents']);
  $this->assertDatabaseHas('payment_audit_logs',['payment_account_id'=>$account->id,'action'=>'property_assigned']);
 }
 public function test_configured_property_enforces_plot_and_area_limits():void {
  $this->alpha->update(['property_type'=>'subdivision','block_count'=>2,'lots_per_block'=>2,'total_area'=>'100.00','barangay'=>'Lubogan','district'=>'Toril']);
  $payload=['buyer_id'=>$this->buyer->id,'property_project_id'=>$this->alpha->id,'block_number'=>'1','lot_number'=>'1','lot_area'=>'60.00','street_name'=>'Test Street','agreement_date'=>'2026-10-01','contract_amount'=>'250000.00','payment_type'=>'spot_cash','first_due_date'=>'2026-11-01'];
  $this->actingAs($this->owner)->post(route('accounts.store'),[...$payload,'block_number'=>'3'])->assertSessionHasErrors('block_number');
  $this->post(route('properties.inventory.store',$this->alpha),['block'=>1,'first'=>1,'last'=>1,'area'=>'60','pricing'=>'fixed','rate'=>'250000'])->assertSessionHasNoErrors();
  $this->post(route('accounts.store'),$payload)->assertSessionHasNoErrors();
  $this->post(route('accounts.store'),$payload)->assertSessionHasErrors('lot_number');
  $this->post(route('properties.inventory.store',$this->alpha),['block'=>1,'first'=>2,'last'=>2,'area'=>'60','pricing'=>'fixed','rate'=>'250000'])->assertSessionHasErrors('first');
  $this->post(route('properties.inventory.store',$this->alpha),['block'=>1,'first'=>2,'last'=>2,'area'=>'40','pricing'=>'fixed','rate'=>'250000'])->assertSessionHasNoErrors();
  $this->post(route('accounts.store'),[...$payload,'lot_number'=>'2','lot_area'=>'60'])->assertSessionHasNoErrors();
  $this->assertDatabaseHas('payment_accounts',['property_project_id'=>$this->alpha->id,'lot_number'=>'2','lot_area'=>40]);
 }
 public function test_buyer_sees_only_their_properties_and_cannot_reclassify_accounts():void {
  $this->account($this->alpha);
  $this->actingAs($this->buyerUser)->get(route('accounts.index'))->assertOk()
   ->assertSee('Sample Development Alpha')->assertDontSee('Sample Development Beta');
  $this->actingAs($this->buyerUser)->get(route('properties.show',$this->beta))->assertForbidden();
  $this->actingAs($this->buyerUser)->post(route('properties.store'),['name'=>'Not allowed'])->assertForbidden();
  $this->actingAs($this->cashier)->put(route('accounts.assign-property',PaymentAccount::first()),[
   'property_project_id'=>$this->beta->id])->assertForbidden();
 }
 public function test_owner_can_add_and_edit_property_without_inventing_another_branch():void {
  $this->actingAs($this->owner)->post(route('properties.store'),[
   'name'=>'Sample Development Gamma','location_id'=>12345,'street_name'=>'Test Street','barangay'=>'Toril','property_type'=>'single_lot','lot_count'=>2,'total_area'=>'500','district'=>'Toril',
  ])->assertRedirect();
  $gamma=PropertyProject::where('name','Sample Development Gamma')->firstOrFail();
  $this->assertSame('Toril',$gamma->location->name);
  $this->actingAs($this->owner)->put(route('properties.update',$gamma),[
   'name'=>'Sample Development Gamma - Revised','street_name'=>'Test Street','barangay'=>'Toril','property_type'=>'single_lot','lot_count'=>2,'total_area'=>'500','district'=>'Toril',
  ])->assertRedirect();
  $this->assertSame('Sample Development Gamma - Revised',$gamma->fresh()->name);
 }
}
