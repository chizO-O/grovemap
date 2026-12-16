@extends('layouts.app')
@section('title', 'My Profile')
@section('content')
    <div class="page-heading">
        <div>
            <div class="eyebrow">ACCOUNT SECURITY</div>
            <h1>My profile</h1>
            <p>{{ auth()->user()->name }} · {{ auth()->user()->email }} · {{ match(auth()->user()->role){'owner'=>'Administrator','admin'=>'Manager / Secretary',default=>ucfirst(auth()->user()->role)} }}</p>
        </div>
    </div>
    <section class="panel form-panel">
        <h2>Change password</h2>
        @if(auth()->user()->must_change_password)<p class="alert warning">You must replace your temporary password before accessing GroveMAP.</p>@endif
        <p class="muted">Use a strong password with at least 12 characters, mixed case and a number.</p>
        <form novalidate action="{{ route('profile.password') }}" method="POST">@csrf
            @method('PUT')
            @unless(auth()->user()->must_change_password)<x-password-field name="current_password" label="Current password" autocomplete="current-password" />@endunless
            <x-password-field name="password" label="New password" autocomplete="new-password" :minlength="12" />
            <x-password-field name="password_confirmation" label="Confirm new password" autocomplete="new-password"
                :minlength="12" />
            <div class="form-actions"><button class="btn primary">Change Password</button></div>
        </form>
    </section>
@endsection