@extends('layouts.app')
@section('title', 'Online Payments')
@section('content')
    <div class="page-heading">
        <div>
            <div class="eyebrow">XENDIT</div>
            <h1>Online payments</h1>
            <p>Every online checkout started by a buyer and what happened to it.</p>
        </div>
    </div>
    @if($review > 0)
        <div class="alert warning"><strong>{{ $review }} payment(s) need review.</strong> Xendit collected the money but the
            ledger could not post it automatically (see the reason column). Refund it in the Xendit dashboard or post it
    manually.</div>@endif
    <section class="panel">
        <div class="table-scroll">
            <table>
                <thead>
                    <tr>
                        <th>STARTED</th>
                        <th>BUYER</th>
                        <th>ACCOUNT</th>
                        <th>AMOUNT</th>
                        <th>METHOD</th>
                        <th>REFERENCE</th>
                        <th>STATUS</th>
                        <th>NOTE</th>
                    </tr>
                </thead>
                <tbody>
                    @forelse($attempts as $a)
                        <tr>
                            <td>{{ $a->created_at->format('M d, Y g:i A') }}</td>
                            <td>{{ $a->account->buyer->full_name }}</td>
                            <td><a class="link"
                                    href="{{ route('accounts.show', $a->account) }}">{{ $a->account->account_code }}</a>
                                <div class="muted tiny">{{ $a->account->propertyProject?->name ?? 'Needs Property Assignment' }}
                                </div>
                            </td>
                            <td class="money">{{ \App\Services\Money::peso(\App\Services\Money::cents($a->amount)) }}</td>
                            <td>{{ $a->method ?? '—' }}</td>
                            <td>{{ $a->reference_number }}@if($a->gateway_payment_id)
                            <div class="muted tiny">{{ $a->gateway_payment_id }}</div>@endif
                            </td>
                            <td><span
                                    class="pill {{ ['paid' => 'pill-green', 'pending' => 'pill-amber', 'needs_review' => 'pill-red', 'failed' => 'pill-gray', 'expired' => 'pill-gray'][$a->status] ?? 'pill-gray' }}">{{ ucwords(str_replace('_', ' ', $a->status)) }}</span>
                            </td>
                            <td class="tiny">{{ $a->review_reason ?? '' }}</td>
                        </tr>
                    @empty<tr>
                        <td colspan="8" class="empty">No online payments yet.</td>
                    </tr>@endforelse
                </tbody>
            </table>
        </div>
        <div class="pagination">{{ $attempts->links() }}</div>
</section>@endsection