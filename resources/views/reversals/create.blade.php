@extends('layouts.app')
@section('title','Request Reversal')
@section('content')
<a class="btn secondary small" href="{{ route('payments.index') }}">← Back</a>

<div class="page-heading"><div><h1>Request payment reversal</h1><p>The entire receipt will be reversed only after Administrator approval.</p></div></div>
<section class="panel form-panel"><dl class="details"><dt>Buyer</dt><dd>{{ $payment->account->buyer->full_name }}</dd><dt>Account</dt><dd>{{ $payment->account->account_code }}</dd><dt>Receipt</dt><dd>{{ $payment->reference_number }}</dd><dt>Amount</dt><dd>{{ \App\Services\Money::peso(\App\Services\Money::cents($payment->amount)) }}</dd><dt>Receipt date</dt><dd>{{ $payment->paid_at->format('M d, Y') }}</dd></dl><form class="review-form" novalidate method="POST" action="{{ route('reversals.request',$payment) }}" data-confirm="Submit this reversal for Administrator approval?">@csrf<label class="field-label">Reason category<select name="reason_category" required><option value="">Select a reason</option>@foreach($reasons as $reason)<option @selected(old('reason_category')===$reason)>{{ $reason }}</option>@endforeach</select></label><label class="field-label">Explain the reason<textarea name="reason" rows="4" required>{{ old('reason') }}</textarea></label><div class="form-actions"><a class="btn secondary" href="{{ route('accounts.show',$payment->account) }}">Cancel</a><button class="btn primary">Request reversal</button></div></form></section>
@endsection
