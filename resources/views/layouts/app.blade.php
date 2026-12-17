<!doctype html>
<html lang="en"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1">
<meta name="csrf-token" content="{{ csrf_token() }}"><title>@yield('title','Dashboard') | GroveMAP</title>
@if(file_exists(public_path('build/manifest.json')) || file_exists(public_path('hot'))) @vite(['resources/css/app.css']) @endif
<link rel="stylesheet" href="{{ asset('assets/grovemap.css').'?v=6' }}">
<script src="{{ asset('assets/password-visibility.js') }}" defer></script>
<script src="{{ asset('assets/grovemap-ui.js').'?v=6' }}" defer></script>
</head><body class="app-body">
<div class="shell">
<button class="drawer-backdrop" hidden aria-label="Close navigation"></button><aside class="sidebar" id="site-navigation"><div class="brand"><div class="brand-mark">✦</div><div><strong>Grove<span>MAP</span></strong><small>SGRE · Toril Branch</small></div></div>
<div class="nav-title">OVERVIEW</div><nav class="navigation">
<a class="nav-link {{ request()->routeIs('dashboard')?'selected':'' }}" href="{{ route('dashboard') }}"><span>▦</span> Dashboard</a>
<div class="nav-title">ACCOUNTS</div>
@if(auth()->user()->hasRole('admin','owner'))
<a class="nav-link {{ request()->routeIs('buyers.*')?'selected':'' }}" href="{{ route('buyers.index') }}"><span>♙</span> Buyer Management</a>
@endif
<a class="nav-link {{ request()->routeIs('accounts.*','properties.*')?'selected':'' }}" href="{{ route('accounts.index') }}"><span>▤</span> {{ auth()->user()->role==='buyer'?'My Payment Accounts':'Payment Accounts' }}</a>
<a class="nav-link {{ request()->routeIs('accounts.overdue')?'selected':'' }}" href="{{ route('accounts.overdue') }}"><span>!</span> Overdue Accounts</a><div class="nav-title">PAYMENTS</div><a class="nav-link {{ request()->routeIs('payments.index')?'selected':'' }}" href="{{ route('payments.index') }}"><span>↗</span> Payment History</a>
@if(auth()->user()->hasRole('owner','admin','cashier'))
<a class="nav-link {{ request()->routeIs('online-payments.*')?'selected':'' }}" href="{{ route('online-payments.index') }}"><span>◈</span> Online Payments</a>
<a class="nav-link {{ request()->routeIs('reports.*')?'selected':'' }}" href="{{ route('reports.index') }}"><span>▥</span> Reports & Collections</a>
@endif
@if(auth()->user()->hasRole('cashier'))<a class="nav-link {{ request()->routeIs('reversals.*')?'selected':'' }}" href="{{ route('reversals.index') }}">⇄ My Reversal Requests</a>@endif<div class="nav-title">ADMINISTRATION</div>@if(auth()->user()->hasRole('owner','admin'))<a class="nav-link {{ request()->routeIs('employees.*')?'selected':'' }}" href="{{ route('employees.index') }}"><span>♧</span> Employee Accounts</a>@endif
@if(auth()->user()->hasRole('owner'))<a class="nav-link {{ request()->routeIs('audit.*')?'selected':'' }}" href="{{ route('audit.index') }}"><span>☷</span> Audit History</a><a class="nav-link {{ request()->routeIs('reversals.*')?'selected':'' }}" href="{{ route('reversals.index') }}"><span>⇄</span> Reversal Approvals</a>@endif
<a class="nav-link {{ request()->routeIs('profile.*')?'selected':'' }}" href="{{ route('profile.edit') }}"><span>⚙</span> My Profile</a></nav><div class="sidebar-bottom"><div class="side-help"> <strong>Payment monitoring</strong><p>Property sales and purchase agreements are handled outside GroveMAP.</p></div></div></aside>
<div class="main-area"><header class="topbar"><button class="drawer-toggle" aria-label="Open navigation" aria-controls="site-navigation" aria-expanded="false">☰</button><strong class="mobile-brand">GroveMAP</strong><div class="breadcrumb">SGRE Marketing — Toril <span>/</span> @yield('title','Dashboard')</div>
<div class="top-user"><div class="user-avatar">{{ strtoupper(substr(auth()->user()->name,0,1)) }}</div><div class="user-label"><strong>{{ auth()->user()->name }}</strong><small>{{ match(auth()->user()->role){'owner'=>'Administrator','admin'=>'Manager / Secretary',default=>ucfirst(auth()->user()->role)} }}</small></div>
<form novalidate action="{{ route('logout') }}" method="POST" data-confirm="Sign out of GroveMAP?">@csrf<button type="submit" class="logout-btn" title="Log out">↪</button></form></div></header>
<main class="content"><div class="content-wrap">
@include('components.toasts')
@yield('content')
</div></main><footer class="footer">© {{ date('Y') }} GroveMAP · SGRE Marketing — Toril Branch · Payment & Installment Monitoring</footer></div>
</div>@include('components.confirm-dialog')
</body></html>
