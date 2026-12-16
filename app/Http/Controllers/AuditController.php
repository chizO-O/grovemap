<?php
namespace App\Http\Controllers;
use App\Models\PaymentAuditLog;
class AuditController extends Controller {
 public function index(){return view('audit',['logs'=>PaymentAuditLog::whereHas('account',fn($q)=>$q->forToril())->with(['actor','account','payment'])->latest()->paginate(in_array((int)request('per_page'),[10,25,50],true)?(int)request('per_page'):10)->withQueryString()]);}
 public function show(PaymentAuditLog $log){abort_unless($log->account?->location?->name==='Toril',404);$log->load(['actor','account.buyer','payment.cashier','payment.original','payment.reversalRequests.requester','payment.reversalRequests.reviewer']);$review=null;if(in_array($log->action,['reversal_requested','payment_reversed','reversal_rejected'],true)&&$log->payment){$review=$log->payment->reversalRequests->firstWhere('id',$log->details['request_id']??null)??$log->payment->reversalRequests->filter(fn($r)=>$r->created_at->lte($log->created_at))->sortByDesc('id')->first();}return view(request()->query('dialog')==='1'?'audit-detail-content':'audit-detail',compact('log','review'));}
}
