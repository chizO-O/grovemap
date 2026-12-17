<?php
namespace App\Services;
use App\Models\PaymentAccount;
use Carbon\CarbonImmutable;
use Illuminate\Validation\ValidationException;

class ScheduleBuilder {
 public function build(PaymentAccount $account):void {
  $total=Money::cents($account->contract_amount);
  $down=Money::cents($account->down_payment ?? '0.00');
  if($total<=0 || $down<0 || $down>=$total)throw ValidationException::withMessages(['contract_amount'=>'Invalid contract or down payment amount.']);
  if($account->payment_type==='spot_cash'){
   $account->schedules()->create(['sequence'=>1,'due_date'=>$account->first_due_date->toDateString(),'amount'=>Money::decimal($total),'kind'=>'spot_cash']);return;
  }
  $months=(int)$account->installment_months;
  if($months<1||$months>600)throw ValidationException::withMessages(['installment_months'=>'Installment duration must be 1–600 months.']);
  if($down>0){
   if(!$account->down_payment_due_date)throw ValidationException::withMessages(['down_payment_due_date'=>'Down payment due date is required.']);
   $account->schedules()->create(['sequence'=>0,'due_date'=>$account->down_payment_due_date->toDateString(),'amount'=>Money::decimal($down),'kind'=>'down_payment']);
  }
  $remaining=$total-$down;$base=intdiv($remaining,$months);$remainder=$remaining%$months;
  $first=CarbonImmutable::parse($account->first_due_date);
  for($i=0;$i<$months;$i++){
   $amount=$base+($i===$months-1?$remainder:0);
   $account->schedules()->create(['sequence'=>$i+1,'due_date'=>$first->addMonthsNoOverflow($i)->toDateString(),'amount'=>Money::decimal($amount),'kind'=>'installment']);
  }
 }
}
