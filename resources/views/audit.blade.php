@extends('layouts.app')
@section('title', 'Audit History')
@section('content')
    <div class="page-heading">
        <div>
            <div class="eyebrow">FINANCIAL ACCOUNTABILITY</div>
            <h1>Payment audit history</h1>
            <p>Every payment posting, correction request and review is recorded for accountability.</p>
        </div>
    </div>
    <section class="panel">
        <div class="table-scroll">
            <table>
                <thead>
                    <tr>
                        <th>TIME (MANILA)</th>
                        <th>ACTION</th>
                        <th>ACCOUNT</th>
                        <th>PAYMENT</th>
                        <th>EMPLOYEE</th>
                        <th>DETAILS</th>
                    </tr>
                </thead>
                <tbody>
                    @forelse($logs as $log)
                        <tr>
                            <td>{{ $log->created_at->timezone('Asia/Manila')->format('M d, Y h:i A') }}</td>
                            <td><strong>{{ ucwords(str_replace('_', ' ', $log->action)) }}</strong></td>
                            <td>{{ $log->account?->account_code ?: '—' }}</td>
                            <td>{{ $log->payment_id ?: '—' }}</td>
                            <td>{{ $log->actor->name }}</td>
                            <td class="muted tiny">{{ json_encode($log->details, JSON_UNESCAPED_UNICODE) }}</td>
                    </tr>@empty<tr>
                        <td colspan="6" class="empty">No recorded changes.</td>
                    </tr>@endforelse
                </tbody>
            </table>
        </div>
        <div class="pagination">{{ $logs->links() }}</div>
    </section>
@endsection