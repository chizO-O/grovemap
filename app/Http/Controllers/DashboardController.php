<?php
namespace App\Http\Controllers;
use App\Models\PaymentAccount;
use App\Models\Payment;
use App\Services\AccountLedger;
use App\Services\Money;
use Illuminate\Http\Request;
class DashboardController extends Controller {
 public function index(Request $request,AccountLedger $ledger){
  $buyerOnly=$request->user()->role==='buyer';
  $accounts=PaymentAccount::forToril()->with(['buyer','location','propertyProject','schedules.allocations.payment','payments'])
   ->when($buyerOnly,fn($q)=>$q->whereHas('buyer',fn($b)=>$b->where('user_id',$request->user()->id)))
   ->latest()->get();
  $rows=$accounts->map(fn($account)=>['account'=>$account,'snapshot'=>$ledger->snapshot($account)]);
  $summary=['total'=>$rows->count(),'fully'=>$rows->where('snapshot.status','Fully Paid')->count(),
   'partial'=>$rows->where('snapshot.status','Partially Paid')->count(),'unpaid'=>$rows->where('snapshot.status','Unpaid')->count(),
   'overdue'=>$rows->where('snapshot.overdue',true)->count(),
   'contract'=>$rows->sum('snapshot.total_cents'),'collected'=>$rows->sum('snapshot.paid_cents'),
   'outstanding'=>$rows->sum('snapshot.outstanding_cents')];
  $monthly=Payment::query()->whereHas('account',fn($q)=>$q->forToril())->where('status','posted')->where('entry_type','regular')
    ->whereBetween('paid_at',[now()->startOfMonth()->toDateString(),now()->endOfMonth()->toDateString()])
    ->when($buyerOnly,fn($q)=>$q->whereHas('account.buyer',fn($b)=>$b->where('user_id',$request->user()->id)))
    ->get()->sum(fn($p)=>Money::cents($p->amount));
  $history=[];
  for($i=5;$i>=0;$i--){
   $month=now()->startOfMonth()->subMonths($i);
   $history[]=['month'=>$month->format('M'), 'amount'=>0,'yearmonth'=>$month->format('Y-m')];
  }
  $collectionQuery=Payment::whereHas('account',fn($q)=>$q->forToril())->where('status','posted')->where('entry_type','regular')->whereDate('paid_at','>=',now()->startOfMonth()->subMonths(5)->toDateString());
  if($buyerOnly)$collectionQuery->whereHas('account.buyer',fn($b)=>$b->where('user_id',$request->user()->id));
  foreach($collectionQuery->get() as $payment){
   foreach($history as &$point)if($point['yearmonth']===$payment->paid_at->format('Y-m')){$point['amount']+=Money::cents($payment->amount);break;}
   unset($point);
  }
  $maxCollection=max(1,...array_column($history,'amount'));
  $today=now()->toDateString();$cutoff=now()->addDays(7)->toDateString();
  $summary['due_soon']=$rows->filter(fn($r)=>$r['snapshot']['next_due'] && $r['snapshot']['next_due']>=$today && $r['snapshot']['next_due']<=$cutoff)->count();
  return view('dashboard.index',compact('rows','summary','monthly','history','maxCollection'));
 }
}
