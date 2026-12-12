<?php
namespace App\Http\Controllers;
use App\Models\PaymentAccount;
use App\Models\PropertyProject;
use App\Models\Payment;
use App\Services\AccountLedger;
use App\Services\Money;
use Illuminate\Http\Request;
use Symfony\Component\HttpFoundation\StreamedResponse;
class ReportController extends Controller
{
    private function baseQuery(Request $request)
    {
        $q = PaymentAccount::forToril()->with(['buyer', 'location', 'propertyProject', 'schedules.allocations.payment', 'payments']);
        if ($request->filled('buyer_id'))
            $q->where('buyer_id', $request->buyer_id);
        if ($request->filled('property_project_id'))
            $q->where('property_project_id', $request->property_project_id);
        if ($request->filled('payment_type'))
            $q->where('payment_type', $request->payment_type);
        return $q;
    }
    private function filtered(Request $request, AccountLedger $ledger)
    {
        $rows = $this->baseQuery($request)->get()->map(fn($a) => ['account' => $a, 'snapshot' => $ledger->snapshot($a)]);
        if ($request->filled('status'))
            $rows = $rows->where('snapshot.status', $request->status);
        if ($request->boolean('overdue'))
            $rows = $rows->where('snapshot.overdue', true);
        return $rows;
    }
    public function index(Request $request, AccountLedger $ledger)
    {
        $rows = $this->filtered($request, $ledger);
        $from = $request->input('from', now()->startOfMonth()->toDateString());
        $to = $request->input('to', today()->toDateString());
        $request->merge(['from' => $from, 'to' => $to]);
        $request->validate(['from' => 'required|date', 'to' => 'required|date|after_or_equal:from']);
        $transactions = Payment::with(['account.buyer', 'account.propertyProject', 'cashier'])->where('status', 'posted')->where('entry_type', 'regular')->whereBetween('paid_at', [$from, $to])
            ->whereHas('account', function ($q) use ($request) {
                $q->forToril();
                if ($request->filled('buyer_id'))
                    $q->where('buyer_id', $request->buyer_id);
                if ($request->filled('property_project_id'))
                    $q->where('property_project_id', $request->property_project_id);
                if ($request->filled('payment_type'))
                    $q->where('payment_type', $request->payment_type); })
            ->orderByDesc('paid_at')->get();
        $collections = $transactions->sum(fn($p) => Money::cents($p->amount));
        return view('reports.index', ['rows' => $rows, 'transactions' => $transactions, 'collections' => $collections, 'from' => $from, 'to' => $to, 'projects' => PropertyProject::forToril()->orderBy('name')->get()]);
    }
    public function export(Request $request, AccountLedger $ledger): StreamedResponse
    {
        $rows = $this->filtered($request, $ledger);
        return response()->streamDownload(function () use ($rows) {
            $out = fopen('php://output', 'w');
            fputcsv($out, ['Account', 'Buyer', 'Branch', 'Property / Development', 'Block', 'Lot', 'Contract', 'Paid', 'Outstanding', 'Completion', 'Overdue', 'Next Due']);
            foreach ($rows as $row) {
                $a = $row['account'];
                $s = $row['snapshot'];
                fputcsv($out, array_map([self::class, 'safeCsvCell'], [$a->account_code, $a->buyer->full_name, $a->location->name, $a->propertyProject?->name ?? 'Needs Property Assignment', $a->block_number, $a->lot_number, Money::decimal($s['total_cents']), Money::decimal($s['paid_cents']), Money::decimal($s['outstanding_cents']), $s['status'], $s['overdue'] ? 'Yes' : 'No', $s['next_due']]));
            }
            fclose($out);
        }, 'grovemap-accounts-' . today()->format('Ymd') . '.csv', ['Content-Type' => 'text/csv; charset=UTF-8']);
    }
    public function exportCollections(Request $request): StreamedResponse
    {
        $params = $request->validate(['from' => 'required|date', 'to' => 'required|date|after_or_equal:from']);
        $rows = Payment::with(['account.buyer', 'account.propertyProject', 'cashier'])->where('status', 'posted')->where('entry_type', 'regular')->whereBetween('paid_at', [$params['from'], $params['to']])
            ->whereHas('account', function ($q) use ($request) {
                $q->forToril();
                if ($request->filled('buyer_id'))
                    $q->where('buyer_id', $request->buyer_id);
                if ($request->filled('property_project_id'))
                    $q->where('property_project_id', $request->property_project_id);
                if ($request->filled('payment_type'))
                    $q->where('payment_type', $request->payment_type); })
            ->orderBy('paid_at')->get();
        return response()->streamDownload(function () use ($rows) {
            $out = fopen('php://output', 'w');
            fputcsv($out, ['Paid Date', 'Receipt', 'Buyer', 'Account', 'Property / Development', 'Method', 'Amount', 'Cashier']);
            foreach ($rows as $p)
                fputcsv($out, array_map([self::class, 'safeCsvCell'], [$p->paid_at->format('Y-m-d'), $p->reference_number, $p->account->buyer->full_name, $p->account->account_code, $p->account->propertyProject?->name ?? 'Needs Property Assignment', $p->method, $p->amount, $p->source === 'online' ? 'Online (Xendit)' : $p->cashier->name]));
            fclose($out); }, 'grovemap-collections.csv', ['Content-Type' => 'text/csv; charset=UTF-8']);
    }
    private static function safeCsvCell(mixed $cell): string
    {
        $value = (string) ($cell ?? '');
        return preg_match('/^[=+@\-\t\r]/u', ltrim($value)) ? "'" . $value : $value;
    }
    public function printAccount(Request $request, PaymentAccount $account, AccountLedger $ledger)
    {
        abort_unless($account->location->name === 'Toril', 404);
        if ($request->user()->role === 'buyer')
            abort_unless($account->buyer()->where('user_id', $request->user()->id)->exists(), 403);
        $account->load(['buyer', 'location', 'propertyProject', 'payments.cashier', 'schedules.allocations.payment']);
        $snapshot = $ledger->snapshot($account);
        return view('reports.statement', compact('account', 'snapshot'));
    }
}
