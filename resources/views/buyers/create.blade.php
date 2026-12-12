@extends('layouts.app')
@section('title',isset($buyer)?'Edit Buyer':'Register Buyer')
@section('content')<div class="page-heading"><div><div class="eyebrow">BUYER REGISTRATION</div><h1>{{ isset($buyer)?'Update buyer':'Register a buyer' }}</h1><p>Save buyer identity and contact details. Their purchased lot is linked in a separate payment account.</p></div></div>
<section class="panel form-panel"><form method="POST" action="{{ isset($buyer)?route('buyers.update',$buyer):route('buyers.store') }}">@csrf
@isset($buyer)
  @method('PUT')
@endisset
<div class="form-grid"><label class="field-label">Complete name *<input required name="full_name" value="{{ old('full_name',$buyer->full_name??'') }}" placeholder="Full legal name"></label><label class="field-label">Email address<input type="email" name="email" value="{{ old('email',$buyer->email??'') }}" placeholder="buyer@example.com"></label><label class="field-label">Contact number<input name="phone" value="{{ old('phone',$buyer->phone??'') }}" placeholder="09... "></label><label class="field-label">Permanent address<input name="address" value="{{ old('address',$buyer->address??'') }}"></label></div>
<label class="field-label">Remarks<textarea name="notes" rows="3">{{ old('notes',$buyer->notes??'') }}</textarea></label>
@unless(isset($buyer))<label class="remember"><input type="checkbox" name="create_login" value="1" {{ old('create_login')?'checked':'' }}> Create a secure buyer login now (requires a unique email)</label><p class="muted tiny">The system generates a temporary password and displays it once after registration.</p>@endunless
<div class="form-actions"><a class="btn secondary" href="{{ route('buyers.index') }}">Cancel</a><button class="btn primary">{{ isset($buyer)?'Save Changes':'Register Buyer' }}</button></div></form></section>@endsection
