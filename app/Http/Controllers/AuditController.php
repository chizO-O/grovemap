<?php
namespace App\Http\Controllers;
use App\Models\PaymentAuditLog;
class AuditController extends Controller {
 public function index(){return view('audit',['logs'=>PaymentAuditLog::whereHas('account',fn($q)=>$q->forToril())->with(['actor','account'])->latest()->paginate(30)]);}
}
