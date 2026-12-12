<!doctype html>
<html lang="en"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1">
<meta name="csrf-token" content="{{ csrf_token() }}"><title>@yield('title','Dashboard') | GroveMAP</title>
<link rel="stylesheet" href="{{ asset('assets/grovemap.css') }}">
@if(file_exists(public_path('build/manifest.json')) || file_exists(public_path('hot'))) @vite(['resources/css/app.css','resources/js/app.js']) @endif
<script src="{{ asset('assets/password-visibility.js') }}" defer></script>
</head><body class="app-body">
<div class="shell">
<aside class="sidebar"><div class="brand"><div class="brand-mark">✦</div><div><strong>Grove<span>MAP</span></strong><small>SGRE · Toril Branch</small></div></div>
<div class="nav-title">WORKSPACE</div><nav class="navigation">
<a class="nav-link {{ request()->routeIs('dashboard')?'selected':'' }}" href="{{ route('dashboard') }}"><span>▦</span> Dashboard</a>
@if(auth()->user()->hasRole('admin','owner'))
<a class="nav-link {{ request()->routeIs('buyers.*')?'selected':'' }}" href="{{ route('buyers.index') }}"><span>♙</span> Buyer Management</a>
@endif
<a class="nav-link {{ request()->routeIs('accounts.*','properties.*')?'selected':'' }}" href="{{ route('accounts.index') }}"><span>▤</span> {{ auth()->user()->role==='buyer'?'My Payment Accounts':'Payment Accounts' }}</a>
<a class="nav-link {{ request()->routeIs('payments.index')?'selected':'' }}" href="{{ route('payments.index') }}"><span>↗</span> Payment History</a>
@if(auth()->user()->hasRole('owner','admin','cashier'))
<a class="nav-link {{ request()->routeIs('online-payments.*')?'selected':'' }}" href="{{ route('online-payments.index') }}"><span>◈</span> Online Payments</a>
<a class="nav-link {{ request()->routeIs('reports.*')?'selected':'' }}" href="{{ route('reports.index') }}"><span>▥</span> Reports & Collections</a>
@endif
@if(auth()->user()->hasRole('owner','admin'))<a class="nav-link {{ request()->routeIs('employees.*')?'selected':'' }}" href="{{ route('employees.index') }}"><span>♧</span> Employee Accounts</a>@endif
@if(auth()->user()->hasRole('owner'))<a class="nav-link {{ request()->routeIs('audit.*')?'selected':'' }}" href="{{ route('audit.index') }}"><span>☷</span> Audit History</a><a class="nav-link {{ request()->routeIs('reversals.*')?'selected':'' }}" href="{{ route('reversals.index') }}"><span>⇄</span> Reversal Approvals</a>@endif
<a class="nav-link {{ request()->routeIs('profile.*')?'selected':'' }}" href="{{ route('profile.edit') }}"><span>⚙</span> My Profile</a></nav><div class="sidebar-bottom"><div class="side-help"> <strong>Payment monitoring</strong><p>Property sales and purchase agreements are handled outside GroveMAP.</p></div></div></aside>
<div class="main-area"><header class="topbar"><div class="breadcrumb">SGRE Marketing — Toril <span>/</span> @yield('title','Dashboard')</div>
<div class="top-user"><div class="user-avatar">{{ strtoupper(substr(auth()->user()->name,0,1)) }}</div><div class="user-label"><strong>{{ auth()->user()->name }}</strong><small>{{ ucfirst(auth()->user()->role==='admin'?'Secretary / Admin':auth()->user()->role) }}</small></div>
<form action="{{ route('logout') }}" method="POST">@csrf<button class="logout-btn" title="Log out">↪</button></form></div></header>
<main class="content"><div class="content-wrap">
@if(session('success'))<div class="alert success">✓ {{ session('success') }}</div>@endif
@if(session('new_login'))<div class="alert warning"><strong>Store this information securely — it will not appear again:</strong><div>{{ session('new_login') }}</div></div>@endif
@if($errors->any())<div class="alert error"><strong>Please correct:</strong><ul>@foreach($errors->all() as $error)<li>{{ $error }}</li>@endforeach</ul></div>@endif
@yield('content')
</div></main><footer class="footer">© {{ date('Y') }} GroveMAP · SGRE Marketing — Toril Branch · Payment & Installment Monitoring</footer></div>
</div><script>document.querySelectorAll('form[data-confirm]').forEach(f=>f.addEventListener('submit',e=>{if(!confirm(f.dataset.confirm))e.preventDefault()}));</script>
</body></html>
