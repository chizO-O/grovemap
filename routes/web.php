<?php
use Illuminate\Support\Facades\Route;
use App\Http\Controllers\{AuthController, DashboardController, BuyerController, PaymentAccountController, PaymentController, ReversalController, EmployeeController, ReportController, ProfileController, AuditController, PropertyProjectController, OnlinePaymentController};

Route::redirect('/', '/dashboard');
Route::middleware('guest')->group(function () {
    Route::get('/login', [AuthController::class, 'show'])->name('login');
    Route::post('/login', [AuthController::class, 'login'])->middleware('throttle:5,1')->name('login.attempt'); });

// Xendit calls this server-to-server: no session, no CSRF (see bootstrap/app.php). Security = callback token + API re-check.
Route::post('/webhooks/xendit', [OnlinePaymentController::class, 'webhook'])->middleware('throttle:300,1')->name('webhooks.xendit');
Route::middleware(['auth', \App\Http\Middleware\RequirePasswordChange::class])->group(function () {
    Route::get('/logout', fn()=>redirect()->route('dashboard'));
    Route::post('/logout', [AuthController::class, 'logout'])->name('logout');
    Route::get('/profile', [ProfileController::class, 'edit'])->middleware('role:owner,admin,cashier,buyer')->name('profile.edit');
    Route::put('/profile/password', [ProfileController::class, 'changePassword'])->middleware('role:owner,admin,cashier,buyer')->name('profile.password');
    Route::get('/dashboard', [DashboardController::class, 'index'])->middleware('role:owner,admin,cashier,buyer')->name('dashboard');
    Route::get('/accounts', [PaymentAccountController::class, 'index'])->middleware('role:owner,admin,cashier,buyer')->name('accounts.index');
    Route::get('/accounts/unassigned', [PropertyProjectController::class, 'unassigned'])->middleware('role:owner,admin,cashier,buyer')->name('accounts.unassigned');
    Route::get('/properties/{property}/accounts', [PropertyProjectController::class, 'show'])->middleware('role:owner,admin,cashier,buyer')->name('properties.show');
    Route::get('/accounts/create', [PaymentAccountController::class, 'create'])->middleware('role:owner,admin')->name('accounts.create');
    Route::get('/accounts/details', [DashboardController::class, 'details'])->middleware('role:owner,admin,cashier,buyer')->name('accounts.details');
    Route::get('/overdue-accounts', [DashboardController::class, 'details'])->middleware('role:owner,admin,cashier,buyer')->name('accounts.overdue');
    Route::get('/accounts/{account}', [PaymentAccountController::class, 'show'])->middleware('role:owner,admin,cashier,buyer')->name('accounts.show');
    Route::get('/payments', [PaymentController::class, 'index'])->middleware('role:owner,admin,cashier,buyer')->name('payments.index');
    Route::get('/accounts/{account}/print', [ReportController::class, 'printAccount'])->middleware('role:owner,admin,cashier,buyer')->name('accounts.print');

    Route::middleware('role:admin,owner')->group(function () {
        Route::get('/buyers', [BuyerController::class, 'index'])->name('buyers.index');
        Route::get('/buyers/create', [BuyerController::class, 'create'])->name('buyers.create');
        Route::get('/buyers/{buyer}/identity', [BuyerController::class, 'identityFile'])->name('buyers.identity');
        Route::get('/buyers/{buyer}', [BuyerController::class, 'show'])->name('buyers.show');
        Route::get('/employees', [EmployeeController::class, 'index'])->name('employees.index');
        Route::post('/employees', [EmployeeController::class, 'store'])->name('employees.store');
        Route::patch('/employees/{employee}/status', [EmployeeController::class, 'status'])->name('employees.status');
    });
    Route::middleware('role:owner,admin')->group(function () {
        Route::get('/properties/{property}/inventory', [\App\Http\Controllers\LotInventoryController::class,'index'])->name('properties.inventory');
        Route::post('/properties/{property}/inventory', [\App\Http\Controllers\LotInventoryController::class,'store'])->name('properties.inventory.store');
        Route::get('/properties/create', [PropertyProjectController::class, 'create'])->name('properties.create');
        Route::post('/properties', [PropertyProjectController::class, 'store'])->name('properties.store');
        Route::get('/properties/{property}/edit', [PropertyProjectController::class, 'edit'])->name('properties.edit');
        Route::put('/properties/{property}', [PropertyProjectController::class, 'update'])->name('properties.update');
        Route::put('/accounts/{account}/property', [PropertyProjectController::class, 'assign'])->name('accounts.assign-property');
        Route::post('/buyers', [BuyerController::class, 'store'])->name('buyers.store');
        Route::post('/buyers/{buyer}/enable-login', [BuyerController::class, 'enableLogin'])->name('buyers.enable-login');
        Route::get('/buyers/{buyer}/edit', [BuyerController::class, 'edit'])->name('buyers.edit');
        Route::put('/buyers/{buyer}', [BuyerController::class, 'update'])->name('buyers.update');
        Route::post('/accounts', [PaymentAccountController::class, 'store'])->name('accounts.store');
    });
    Route::middleware('role:cashier,owner')->group(function () {
        Route::get('/accounts/{account}/payments/create', [PaymentController::class, 'create'])->name('payments.create');
        Route::post('/accounts/{account}/payments', [PaymentController::class, 'store'])->name('payments.store');
        Route::get('/reversals', [ReversalController::class, 'index'])->name('reversals.index');
        Route::get('/payments/{payment}/correct', [PaymentController::class, 'correct'])->name('payments.correct');
        Route::post('/payments/{payment}/correct', [PaymentController::class, 'storeCorrection'])->name('payments.correct.store');
        Route::get('/payments/{payment}/reversal-requests', [ReversalController::class, 'create'])->name('reversals.create');
        Route::post('/payments/{payment}/reversal-requests', [ReversalController::class, 'request'])->name('reversals.request');
    });
    Route::middleware('role:owner,admin,cashier')->group(function () {
        Route::get('/reports', [ReportController::class, 'index'])->name('reports.index');
        Route::get('/reports/accounts.csv', [ReportController::class, 'export'])->name('reports.export');
        Route::get('/reports/collections.csv', [ReportController::class, 'exportCollections'])->name('reports.collections');
    });
    Route::middleware('role:buyer')->group(function () {
        Route::get('/accounts/{account}/pay-online', [OnlinePaymentController::class, 'create'])->name('online-payments.create');
        Route::post('/accounts/{account}/pay-online', [OnlinePaymentController::class, 'store'])->middleware('throttle:10,1')->name('online-payments.store');
    });
    Route::get('/online-payments/result/{reference}', [OnlinePaymentController::class, 'result'])->middleware('role:owner,admin,cashier,buyer')->name('online-payments.result');
    Route::get('/online-payments', [OnlinePaymentController::class, 'index'])->middleware('role:owner,admin,cashier')->name('online-payments.index');
    Route::middleware('role:owner')->group(function () {
        Route::get('/audit-history', [AuditController::class, 'index'])->name('audit.index');
        Route::get('/audit-history/{log}', [AuditController::class, 'show'])->name('audit.show');
        Route::post('/users/{user}/temporary-password', [EmployeeController::class, 'reissue'])->middleware('throttle:5,1')->name('users.reissue');
        
        Route::post('/reversals/{reversal}/review', [ReversalController::class, 'review'])->name('reversals.review');
    });
});
