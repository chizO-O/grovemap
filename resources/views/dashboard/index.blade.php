@extends('layouts.app')
@section('title','Dashboard')
@section('content')
<div class="page-heading"><div><div class="eyebrow">{{ strtoupper(auth()->user()->role==='buyer'?'MY ACCOUNT OVERVIEW':'PAYMENT MONITORING') }}</div><h1>{{ auth()->user()->role==='buyer'?'My payments':'Financial Overview' }}</h1><p>Live figures from your registered payment accounts.</p></div>
@if(auth()->user()->hasRole('owner','admin'))<a class="btn primary" href="{{ route('buyers.create') }}">+ Register Buyer</a>@endif</div>
<div class="stat-grid">
<div class="stat-card"><div class="stat-label">Registered Accounts <span>▤</span></div><div class="stat-number">{{ number_format($summary['total']) }}</div><div class="stat-foot">Total payment obligations</div></div>
<div class="stat-card"><div class="stat-label">Total Collected <span>↗</span></div><div class="stat-number">{{ \App\Services\Money::peso($summary['collected']) }}</div><div class="stat-foot">Including historical receipts</div></div>
<div class="stat-card"><div class="stat-label">Outstanding Balances <span>◷</span></div><div class="stat-number">{{ \App\Services\Money::peso($summary['outstanding']) }}</div><div class="stat-foot">Remaining contract value</div></div>
<div class="stat-card"><div class="stat-label">Overdue Accounts <span>!</span></div><div class="stat-number">{{ number_format($summary['overdue']) }}</div><div class="stat-foot">Unpaid past due installments</div></div>
</div>
<div class="lower-stats"><div class="mini-stat"><span class="dot green"></span><strong>{{ $summary['fully'] }}</strong> Fully Paid</div><div class="mini-stat"><span class="dot amber"></span><strong>{{ $summary['partial'] }}</strong> Partially Paid</div><div class="mini-stat"><span class="dot slate"></span><strong>{{ $summary['unpaid'] }}</strong> Unpaid</div><div class="mini-stat"><span class="dot teal"></span><strong>{{ \App\Services\Money::peso($monthly) }}</strong> Collected This Month <small>(excludes imports)</small></div></div>
<div class="chart-grid">
<section class="panel pad chart-panel"><div class="chart-header"><div><h2>Monthly collections</h2><p class="muted tiny">Last six months · posted receipts only</p></div><strong>{{ \App\Services\Money::peso($monthly) }}<small> this month</small></strong></div>
<div class="bar-chart">@foreach($history as $h)<div class="bar-column"><div class="bar-value">{{ $h['amount']>0?\App\Services\Money::peso($h['amount']):'' }}</div><div class="bar-fill" style="height:{{ max(3,round($h['amount']*100/$maxCollection)) }}%"></div><span>{{ $h['month'] }}</span></div>@endforeach</div></section>
<section class="panel pad chart-panel"><h2>Payment status breakdown</h2><p class="muted tiny">{{ $summary['total'] }} registered accounts</p>
@foreach([['Fully Paid',$summary['fully'],'green'],['Partially Paid',$summary['partial'],'amber'],['Unpaid',$summary['unpaid'],'slate']] as $stat)<div class="status-chart-row"><div class="status-chart-label"><span class="dot {{ $stat[2] }}"></span>{{ $stat[0] }} <strong>{{ $stat[1] }}</strong></div><div class="status-meter"><div class="{{ $stat[2] }}" style="width:{{ $summary['total']?100*$stat[1]/$summary['total']:0 }}%"></div></div></div>@endforeach
<div class="chart-footnote">{{ $summary['due_soon'] }} accounts have an outstanding due date in the next 7 days.</div>
</section></div>
<section class="panel"><div class="panel-head"><div><h2>Payment account overview</h2><p>Review contracts, balances, and due dates.</p></div><a class="link" href="{{ route('accounts.index') }}">View all accounts →</a></div>
<div class="table-scroll"><table><thead><tr><th>BUYER / ACCOUNT</th><th>PROPERTY</th><th>CONTRACT PRICE</th><th>AMOUNT PAID</th><th>REMAINING</th><th>PROGRESS</th><th>STATUS</th><th>NEXT DUE</th><th></th></tr></thead><tbody>
@forelse($rows->take(12) as $row)@php($a=$row['account'])@php($s=$row['snapshot'])
<tr><td><strong>{{ $a->buyer->full_name }}</strong><div class="muted tiny">{{ $a->account_code }}</div></td><td>{{ $a->propertyProject?->name ?? 'Needs Property Assignment' }}<div class="muted tiny">Block {{ $a->block_number }}, Lot {{ $a->lot_number }}</div></td>
<td class="money">{{ \App\Services\Money::peso($s['total_cents']) }}</td><td class="money">{{ \App\Services\Money::peso($s['paid_cents']) }}</td><td class="money">{{ \App\Services\Money::peso($s['outstanding_cents']) }}</td>
<td><div class="progress"><div style="width:{{ $s['progress'] }}%"></div></div><span class="muted tiny">{{ $s['progress'] }}%</span></td><td><x-status :value="$s['status']" :overdue="$s['overdue']" /></td>
<td>{{ $s['next_due']?\Carbon\Carbon::parse($s['next_due'])->format('M d, Y'):'—' }}</td><td><a class="link" href="{{ route('accounts.show',$a) }}">View →</a></td></tr>
@empty<tr><td colspan="9" class="empty">No payment accounts yet. An administrator can register a buyer and create a payment account.</td></tr>@endforelse</tbody></table></div></section>
@endsection
