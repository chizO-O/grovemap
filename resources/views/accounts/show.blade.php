@extends('layouts.app')
@section('title', 'Payment Account Details')
@section('content')
<a class="btn secondary small" href="{{ $account->property_project_id ? route('properties.show',$account->property_project_id) : route('accounts.index') }}">← Back to payment accounts</a>
    <div class="page-heading">
        <div>
            <div class="eyebrow">{{ $account->account_code }}@if($account->contract_reference) ·
            {{ $account->contract_reference }}@endif</div>
            <h1>{{ $account->buyer->full_name }}</h1>
            <p>{{ $account->propertyProject?->name ?? 'Needs Property Assignment' }} · Block {{ $account->block_number }} ·
                Lot {{ $account->lot_number }}</p>
        </div>
        <div class="actions"><a class="btn secondary" href="{{ route('accounts.print', $account) }}" target="_blank">Print
                Statement</a>@if(auth()->user()->role === 'buyer' && $snapshot['outstanding_cents'] > 0)<a class="btn primary"
                href="{{ route('online-payments.create', $account) }}">Pay Online</a>@endif
            @if(auth()->user()->hasRole('cashier', 'owner') && $snapshot['outstanding_cents'] > 0)<a class="btn primary"
                href="{{ route('payments.create', $account) }}">+
            Record Payment</a>@endif</div>
    </div>
    <div class="stat-grid three">
        <div class="stat-card">
            <div class="stat-label">Agreed Contract</div>
            <div class="stat-number">{{ \App\Services\Money::peso($snapshot['total_cents']) }}</div>
        </div>
        <div class="stat-card">
            <div class="stat-label">Total Payments</div>
            <div class="stat-number">{{ \App\Services\Money::peso($snapshot['paid_cents']) }}</div>
        </div>
        <div class="stat-card">
            <div class="stat-label">Outstanding Balance</div>
            <div class="stat-number">{{ \App\Services\Money::peso($snapshot['outstanding_cents']) }}</div>
        </div>
    </div>
    <div class="detail-grid">
        <section class="panel pad">
            <h2>Account & property details</h2>
            <dl class="details">
                <dt>Account status</dt>
                <dd><x-status :value="$snapshot['status']" :overdue="$snapshot['overdue']" /></dd>
                <dt>Paid progress</dt>
                <dd>
                    <div class="progress">
                        <div style="width:{{ $snapshot['progress'] }}%"></div>
                    </div>{{ $snapshot['progress'] }}%
                </dd>
                <dt>Payment type</dt>
                <dd>{{ $account->payment_type === 'spot_cash' ? 'Spot Cash' : 'Monthly Installment' }}</dd>
                @if($account->payment_type==='installment')
                <dt>Payment tenure</dt><dd>{{ number_format($account->installment_months) }} months</dd>
                <dt>Monthly installment</dt><dd>₱{{ number_format((float)($account->schedules->firstWhere('kind','installment')?->amount ?? 0),2) }}</dd>
                @endif
                @if($account->down_payment>0)<dt>Agreed down payment</dt><dd>₱{{ number_format((float)$account->down_payment,2) }}</dd>@endif
                <dt>Property / Subdivision</dt>
                <dd>{{ $account->propertyProject?->name ?? 'Needs Property Assignment' }}</dd>
                <dt>Lot</dt>
                <dd>Block {{ $account->block_number }} · Lot {{ $account->lot_number }}</dd>
                <dt>Phase</dt>
                <dd>{{ $account->phase ?: '—' }}</dd>
                <dt>Lot area</dt>
                <dd>{{ $account->lot_area ? $account->lot_area . ' sqm' : '—' }}</dd>
                <dt>Agreement signed</dt>
                <dd>{{ $account->agreement_date->format('M d, Y') }}</dd>
                <dt>Company document no.</dt>
                <dd>{{ $account->contract_reference ?: 'Not provided (optional)' }}</dd>
                <dt>Overdue amount</dt>
                <dd>{{ \App\Services\Money::peso($snapshot['overdue_cents']) }}</dd>
            </dl>
        </section>
        <section class="panel pad">
            <h2>Buyer contact & account notes</h2>
            <dl class="details">
                <dt>Name</dt>
                <dd>{{ $account->buyer->full_name }}</dd>
                <dt>Email</dt>
                <dd>{{ $account->buyer->email ?: '—' }}</dd>
                <dt>Phone</dt>
                <dd>{{ $account->buyer->phone ?: '—' }}</dd>
                <dt>Address</dt>
                <dd>{{ $account->buyer->address ?: '—' }}</dd>
                <dt>Property description</dt>
                <dd>{{ $account->property_description ?: '—' }}</dd>
                <dt>Notes</dt>
                <dd>{{ $account->notes ?: '—' }}</dd>
            </dl>
        </section>
    </div>
    @if(auth()->user()->hasRole('owner', 'admin'))
        <section class="panel pad" style="margin-bottom:20px">
            <h2>{{ $account->property_project_id ? 'Correct Property Categorization' : 'Assign This Account to a Property' }}</h2>
            <p class="muted tiny">Only the property association is updated. Amounts, due dates, receipts, and payment history
                stay unchanged; the reassignment is logged.</p>
            <form novalidate method="POST" action="{{ route('accounts.assign-property', $account) }}" class="filter">@csrf
                @method('PUT')<select required name="property_project_id" aria-label="Choose the correct Toril property">
                    <option value="">Select the property</option>@foreach($projects as $project)
                        <option value="{{ $project->id }}" @selected($account->property_project_id === $project->id)>
                    {{ $project->name }}</option>@endforeach
                </select><button class="btn secondary">Save Property Assignment</button></form>
        </section>
    @endif
    <section class="panel">
        <div class="panel-head">
            <div>
                <h2>Installment obligations</h2>
                <p>Paid allocations are applied to the earliest unpaid obligation.</p>
            </div>
        </div>
        <div class="table-scroll">
            <table>
                <thead>
                    <tr>
                        <th>NO.</th>
                        <th>TYPE</th>
                        <th>DUE DATE</th>
                        <th>EXPECTED</th>
                        <th>SETTLED</th>
                        <th>UNPAID</th>
                        <th>STATE</th>@if(auth()->user()->hasRole('cashier','owner'))<th>ACTION</th>@endif
                    </tr>
                </thead>
                <tbody>
                    @foreach($snapshot['installments'] as $row)
                        <tr>
                            <td>{{ $row['entry']->sequence }}</td>
                            <td>{{ ucwords(str_replace('_', ' ', $row['entry']->kind)) }}</td>
                            <td>{{ $row['entry']->due_date->format('M d, Y') }}</td>
                            <td class="money">{{ \App\Services\Money::peso(\App\Services\Money::cents($row['entry']->amount)) }}
                            </td>
                            <td class="money">{{ \App\Services\Money::peso($row['paid_cents']) }}</td>
                            <td class="money">{{ \App\Services\Money::peso($row['due_cents']) }}</td>
                            <td><x-status :value="$row['state']" /></td>
                            @if(auth()->user()->hasRole('cashier','owner'))<td><div class="actions">@foreach($row['entry']->allocations->filter(fn($a)=>$a->payment?->status==='posted') as $allocation)@php($receipt=$allocation->payment) @if($receipt->reversalRequests->contains('status','pending'))<span class="pill pill-amber">Pending reversal approval · {{ $receipt->reference_number }}</span>@else<a class="btn secondary small" href="{{ route('reversals.create',$receipt) }}">Reversal · {{ $receipt->reference_number }}</a>@endif @endforeach @if($row['paid_cents']===0)<span class="muted">No payment to reverse</span>@endif</div></td>@endif
                    </tr>@endforeach
                </tbody>
            </table>
        </div>
    </section>
    <section class="panel">
        <div class="panel-head">
            <div>
                <h2>Chronological payment history</h2>
                <p>Financial entries are not silently edited or deleted.</p>
            </div>
        </div>
        <div class="table-scroll">
            <table>
                <thead>
                    <tr>
                        <th>PAYMENT DATE</th>
                        <th>AMOUNT</th>
                        <th>REFERENCE</th>
                        <th>METHOD</th>
                        <th>TYPE</th>
                        <th>CASHIER / ENCODER</th>
                        <th>STATUS</th>
                        <th></th>
                    </tr>
                </thead>
                <tbody>@forelse($payments as $payment)
                    <tr>
                        <td>{{ $payment->paid_at->format('M d, Y') }}</td>
                        <td class="money">{{ \App\Services\Money::peso(\App\Services\Money::cents($payment->amount)) }}</td>
                        <td>{{ $payment->reference_number }}<div class="muted tiny">{{ $payment->transaction_number }}</div>@if($payment->original)<div>Replaces {{ $payment->original->reference_number }}</div>@endif</td>
                        <td>{{ $payment->method }}</td>
                        <td>{{ ucwords(str_replace('_', ' ', $payment->entry_type)) }}</td>
                        <td>{{ $payment->source === 'online' ? 'Online (Xendit)' : $payment->cashier->name }}</td>
                        <td><span
                                class="pill {{ $payment->reversalRequests->contains('status','pending') ? 'pill-amber' : ($payment->status === 'posted' ? 'pill-green' : 'pill-red') }}">{{ $payment->reversalRequests->contains('status','pending')?'Pending reversal approval':ucfirst($payment->status) }}</span>
                        </td>
                        <td>@if(auth()->user()->hasRole('cashier','owner'))
@if($payment->reversalRequests->contains('status','pending'))<span class="pill pill-amber">Pending reversal approval</span>
@elseif($payment->status==='posted')<a class="btn secondary small" href="{{ route('reversals.create',$payment) }}">Reversal</a>
@elseif($payment->replacement)<span>Corrected by {{ $payment->replacement->transaction_number }}</span>
@elseif($payment->source!=='online' && $payment->reversalRequests->contains('status','approved'))<a class="btn primary small" href="{{ route('payments.correct',$payment) }}">Record corrected payment</a>@endif
@endif</td>
                    </tr>
                @empty<tr>
                        <td colspan="8" class="empty">No payments have been recorded.</td>
                    </tr>@endforelse
                </tbody>
            </table>
        </div>
</section>@endsection