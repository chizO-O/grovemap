@props(['log'])
@php($d=$log->details??[])
@switch($log->action)
@case('payment_recorded') Recorded {{ isset($d['amount'])?\App\Services\Money::peso(\App\Services\Money::cents($d['amount'])):'a payment' }} using receipt {{ $d['reference']??'—' }}. @if(!empty($d['replaces_payment_id'])) Corrected an earlier receipt. @endif @break
@case('reversal_requested') Requested a payment reversal. Reason: {{ $d['reason']??'Not recorded' }}. @break
@case('payment_reversed') Approved and reversed the payment. Reason: {{ $d['reason']??'Not recorded' }}. @break
@case('reversal_rejected') Rejected the reversal request. @break
@case('account_created') Created a payment account. @if(isset($d['contract_amount'])) Contract amount: {{ \App\Services\Money::peso(\App\Services\Money::cents($d['contract_amount'])) }}. @endif @break
@default {{ ucwords(str_replace('_',' ',$log->action)) }}. @break
@endswitch
