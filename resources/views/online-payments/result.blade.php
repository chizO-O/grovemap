@extends('layouts.app')
@section('title','Payment Status')
@section('content')
@if($attempt->status==='pending')<script>setTimeout(function(){location.reload()},5000);</script>@endif
<div class="page-heading"><div><div class="eyebrow">{{ $attempt->reference_number }}</div><h1>
@if($attempt->status==='paid')Payment received
@elseif($attempt->status==='needs_review')Payment received, under review
@elseif($attempt->status==='failed')Payment could not be started
@elseif($attempt->status==='expired')Payment link expired
@elseif($cancelled)Payment not completed
@else Confirming your payment…
@endif</h1><p>{{ $attempt->account->account_code }} · {{ $attempt->account->buyer->full_name }}</p></div></div>
<section class="panel pad">
<div class="summary-balance"><span>Amount</span><strong>{{ \App\Services\Money::peso(\App\Services\Money::cents($attempt->amount)) }}</strong></div>
@if($attempt->status==='paid')<div class="alert success">✓ Thank you. Your payment was confirmed and has been applied to your account{{ $attempt->method?' via '.$attempt->method:'' }}.</div>
@elseif($attempt->status==='needs_review')<div class="alert warning">Xendit confirmed your payment, but it could not be applied automatically. Our staff has been flagged to review it. You do not need to pay again.@if(auth()->user()->hasRole('owner','admin','cashier'))<br><strong>Reason:</strong> {{ $attempt->review_reason }}@endif</div>
@elseif($attempt->status==='failed')<div class="alert error">We could not start this payment. Nothing was charged. Please try again.</div>
@elseif($attempt->status==='expired')<div class="alert warning">This payment page expired before payment was completed. Nothing was charged. You can start a new payment.</div>
@elseif($cancelled)<div class="alert warning">You left the payment page before finishing. Nothing was charged. If you did complete a payment in another tab, this page will update shortly.</div>
@else<div class="alert warning">We are waiting for Xendit to confirm your payment. This page refreshes by itself every few seconds. It can take a moment after you pay.</div>@endif
<div class="form-actions"><a class="btn secondary" href="{{ route('accounts.show',$attempt->account) }}">Back to my account</a>@if(in_array($attempt->status,['failed','expired']) || $cancelled)@if(auth()->user()->role==='buyer')<a class="btn primary" href="{{ route('online-payments.create',$attempt->account) }}">Try again</a>@endif @endif</div></section>@endsection
