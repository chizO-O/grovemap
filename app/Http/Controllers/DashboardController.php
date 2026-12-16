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
 public function details(Request $request,AccountLedger $ledger){
  $filters=$request->validate(['status'=>'nullable|in:all,fully,partial,unpaid,outstanding,overdue,due_soon','from'=>'nullable|date_format:Y-m-d|after_or_equal:1900-01-01|before_or_equal:2100-12-31','to'=>'nullable|date_format:Y-m-d|after_or_equal:1900-01-01|before_or_equal:2100-12-31','q'=>'nullable|string|max:190']);
  if(!empty($filters['from'])&&!empty($filters['to'])&&$filters['from']>$filters['to'])return back()->withErrors(['to'=>'End date must not precede start date.']);
  $status=$request->routeIs('accounts.overdue')?'overdue':($filters['status']??'all');
  $from=$filters['from']??null;$to=$filters['to']??null;$today=now()->toDateString();$cutoff=now()->addDays(7)->toDateString();
  $query=PaymentAccount::forToril()->with(['buyer','propertyProject','schedules.allocations.payment','payments'])->when($request->user()->role==='buyer',fn($q)=>$q->whereHas('buyer',fn($b)=>$b->where('user_id',$request->user()->id)));
  if(!empty($filters['q'])){$like='%'.$filters['q'].'%';$query->where(fn($q)=>$q->whereRaw('LOWER(account_code) LIKE LOWER(?)',[$like])->orWhereHas('buyer',fn($b)=>$b->whereRaw('LOWER(full_name) LIKE LOWER(?)',[$like])));}
  $rows=$query->orderByDesc('id')->get()->map(function($account)use($ledger,$from,$to,$today){$s=$ledger->snapshot($account);$due=collect($s['installments'])->filter(fn($i)=>$i['due_cents']>0&&$i['entry']->due_date->toDateString()<$today&&(!$from||$i['entry']->due_date->toDateString()>=$from)&&(!$to||$i['entry']->due_date->toDateString()<=$to));return ['account'=>$account,'snapshot'=>$s,'period_due'=>$due->sum('due_cents'),'period_dates'=>$due->map(fn($i)=>$i['entry']->due_date->format('m/d/Y'))->implode(', ')];});
  $rows=$rows->filter(fn($r)=>match($status){'fully'=>$r['snapshot']['status']==='Fully Paid','partial'=>$r['snapshot']['status']==='Partially Paid','unpaid'=>$r['snapshot']['status']==='Unpaid','outstanding'=>$r['snapshot']['outstanding_cents']>0,'overdue'=>$r['period_due']>0,'due_soon'=>$r['snapshot']['next_due']&&$r['snapshot']['next_due']>=$today&&$r['snapshot']['next_due']<=$cutoff,default=>true});
  if($status==='outstanding')$rows=$rows->sortByDesc('snapshot.outstanding_cents');
  $perPage=in_array((int)$request->query('per_page'),[10,25,50],true)?(int)$request->query('per_page'):10;$page=\Illuminate\Pagination\Paginator::resolveCurrentPage();$rows=new \Illuminate\Pagination\LengthAwarePaginator($rows->forPage($page,$perPage)->values(),$rows->count(),$perPage,$page,['path'=>$request->url()]);$rows->withQueryString();
  return view('accounts.details',compact('rows','status'));
 }
}
