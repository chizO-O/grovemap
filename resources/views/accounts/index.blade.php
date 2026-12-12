@extends('layouts.app')
@section('title','Payment Accounts by Property')
@section('content')
<div class="page-heading"><div><div class="eyebrow">TORIL BRANCH / PROPERTY DIRECTORY</div><h1>Payment Accounts by Property</h1><p>Select a subdivision or development to view the buyers, lots, payment balances, and due dates registered under it.</p></div><div class="actions">
@if(auth()->user()->hasRole('owner','admin'))<a class="btn secondary" href="{{ route('properties.create') }}">+ Add Property</a><a class="btn primary" href="{{ route('accounts.create') }}">+ New Payment Account</a>@endif
</div></div>
<div class="branch-context"><span class="branch-context-icon">⌖</span><div><strong>SGRE Marketing · Toril Branch</strong><p>Toril is the location. Each card below represents a distinct property, project, or subdivision within Toril.</p></div></div>
<section class="panel pad property-filters"><form method="GET" action="{{ route('accounts.index') }}" class="filter"><input name="q" value="{{ request('q') }}" placeholder="Search by property / subdivision name" aria-label="Search property"><button class="btn secondary">Search Properties</button>@if(request('q'))<a class="link" href="{{ route('accounts.index') }}">Clear</a>@endif</form></section>
<div class="property-grid">
@forelse($projects as $property)
@php($stats=$overview[$property->id]??['count'=>0,'paid_cents'=>0,'outstanding_cents'=>0,'overdue'=>0])
<a class="property-card" href="{{ route('properties.show',$property) }}" aria-label="View payment accounts in {{ $property->name }}">
<div class="property-card-top"><span class="property-mark">▦</span><span class="property-arrow">↗</span></div>
<div class="property-card-location">TORIL · PROPERTY / DEVELOPMENT</div>
<h2>{{ $property->name }}</h2><p class="property-address">{{ $property->site_address ?: 'Toril, Davao City' }}</p>@if($property->description)<p class="property-description">{{ \Illuminate\Support\Str::limit($property->description,100) }}</p>@endif
<div class="property-metrics"><div><small>REGISTERED ACCOUNTS</small><strong>{{ number_format($stats['count']) }}</strong></div><div><small>OVERDUE</small><strong>{{ number_format($stats['overdue']) }}</strong></div></div>
<div class="property-money"><div><span>Total paid / credited</span><strong>{{ \App\Services\Money::peso($stats['paid_cents']) }}</strong></div><div><span>Remaining balance</span><strong>{{ \App\Services\Money::peso($stats['outstanding_cents']) }}</strong></div></div>
<div class="property-card-foot">View accounts in this property <span>→</span></div></a>
@empty
<div class="panel pad property-empty"><div class="property-mark">▦</div><h2>No properties found</h2><p class="muted">{{ request('q')?'Try another name or clear the search.':'Add the Toril subdivisions or property developments where SGRE buyers have existing payment obligations.' }}</p>@if(auth()->user()->hasRole('owner','admin'))<a class="btn primary" href="{{ route('properties.create') }}">+ Add First Property</a>@endif</div>
@endforelse
@if($unassigned && (!request('q') || str_contains('needs property assignment',strtolower((string)request('q')))))
<a class="property-card property-needs-assignment" href="{{ route('accounts.unassigned') }}"><div class="property-card-top"><span class="property-mark">!</span><span class="property-arrow">↗</span></div><div class="property-card-location">EXISTING RECORDS</div><h2>Needs Property Assignment</h2><p class="property-address">Accounts without a recorded project/subdivision name</p><div class="property-metrics"><div><small>UNASSIGNED ACCOUNTS</small><strong>{{ $unassigned['count'] }}</strong></div><div><small>OVERDUE</small><strong>{{ $unassigned['overdue'] }}</strong></div></div><div class="property-money"><div><span>Remaining balance</span><strong>{{ \App\Services\Money::peso($unassigned['outstanding_cents']) }}</strong></div></div><div class="property-card-foot">View existing accounts <span>→</span></div></a>
@endif
</div>
@endsection
