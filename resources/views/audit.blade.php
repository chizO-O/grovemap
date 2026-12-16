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
                        <tr class="audit-row" data-audit-link="{{ route('audit.show',$log) }}">
                            <td>{{ $log->created_at->timezone('Asia/Manila')->format('M d, Y h:i A') }}</td>
                            <td><strong>{{ ucwords(str_replace('_', ' ', $log->action)) }}</strong></td>
                            <td>{{ $log->account?->account_code ?: '—' }}</td>
                            <td>{{ $log->payment_id ?: '—' }}</td>
                            <td>{{ $log->actor?->name ?? '—' }}</td>
                            <td class="muted tiny"><x-audit-summary :log="$log" /> <a class="link" data-audit-open href="{{ route('audit.show',$log) }}">View details</a></td>
                    </tr>@empty<tr>
                        <td colspan="6" class="empty">No recorded changes.</td>
                    </tr>@endforelse
                </tbody>
            </table>
        </div>
        <div class="pagination">{{ $logs->links() }}</div>
    </section>
<dialog id="audit-dialog" aria-labelledby="audit-dialog-title">
    <div class="audit-dialog-heading"><h2 id="audit-dialog-title">Audit details</h2><button type="button" class="btn secondary" data-audit-close autofocus>Close</button></div>
    <div id="audit-dialog-content" aria-live="polite"></div>
</dialog>
@endsection