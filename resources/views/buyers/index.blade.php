@extends('layouts.app')
@section('title','Buyer Management')
@section('content')<div class="page-heading"><div><div class="eyebrow">CUSTOMER RECORDS</div><h1>Buyer Management</h1><p>Buyers are registered after their external property agreements.</p></div><a class="btn primary" href="{{ route('buyers.create') }}">+ Register Buyer</a></div>
<section class="panel"><div class="panel-head"><h2>Registered buyers</h2><form novalidate class="filter" method="GET"><input name="q" value="{{ request('q') }}" placeholder="Search name, ID, phone"><button class="btn secondary">Search</button></form></div>
<div class="table-scroll"><table><thead><tr><th>BUYER</th><th>BUYER ID</th><th>CONTACT</th><th>PAYMENT ACCOUNTS</th><th>REGISTERED</th><th></th></tr></thead><tbody>
@forelse($buyers as $buyer)<tr><td><strong>{{ $buyer->full_name }}</strong></td><td>{{ $buyer->buyer_code }}</td><td>{{ $buyer->email ?: '—' }}<div class="muted tiny">{{ $buyer->phone ?: '—' }}</div></td><td>{{ $buyer->accounts_count }}</td><td>{{ $buyer->registered_at->format('M d, Y') }}</td><td><a class="link" href="{{ route('buyers.show',$buyer) }}">View →</a></td></tr>
@empty<tr><td class="empty" colspan="6">No buyers found.</td></tr>@endforelse</tbody></table></div><div class="pagination">{{ $buyers->links() }}</div></section>@endsection
