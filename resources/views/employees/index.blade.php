@extends('layouts.app')
@section('title', 'Employee Accounts')
@section('content')
<div class="page-heading">
  <div>
    <div class="eyebrow">ACCESS CONTROL · TORIL BRANCH</div>
    <h1>Employee Management</h1>
    <p>Manage authorized Secretary and Cashier accounts for SGRE Marketing's Toril branch.</p>
  </div>
</div>
<section class="panel pad" style="max-width:700px">
  <h2>Add authorized employee</h2>
  <form novalidate method="POST" action="{{ route('employees.store') }}">
    @csrf
    <div class="form-grid"><x-name-fields /></div>
    <label class="field-label">Email *<input type="email" name="email" value="{{ old('email') }}" required></label>
    <label class="field-label">Role *
      <select name="role">
        <option value="cashier" @selected(old('role')==='cashier')>Cashier</option>
        <option value="admin" @selected(old('role')==='admin')>Manager / Secretary</option>
      </select>
    </label>
    <div class="form-actions"><button class="btn primary" type="submit">Create Employee</button></div>
    <p class="muted tiny">The one-time temporary password appears after account creation.</p>
  </form>
</section>
<section class="panel">
  <div class="panel-head"><h2>Authorized employees</h2></div>
  <form novalidate method="GET" action="{{ route('employees.index') }}" class="panel pad form-grid"><label class="field-label">Search<input name="q" value="{{ request('q') }}" placeholder="Name or email"></label><label class="field-label">Role<select name="role"><option value="">All roles</option>@foreach(['owner'=>'Administrator','admin'=>'Manager / Secretary','cashier'=>'Cashier'] as $key=>$label)<option value="{{ $key }}" @selected(request('role')===$key)>{{ $label }}</option>@endforeach</select></label><label class="field-label">Status<select name="status"><option value="">All statuses</option><option value="active" @selected(request('status')==='active')>Active</option><option value="inactive" @selected(request('status')==='inactive')>Inactive</option></select></label><div class="form-actions"><a class="btn secondary" href="{{ route('employees.index') }}">Reset</a><button class="btn primary">Apply filters</button></div></form><div class="table-scroll">
    <table>
      <thead><tr><th>NAME</th><th>EMAIL</th><th>ROLE</th><th>STATUS</th><th>ACTION</th></tr></thead>
      <tbody>
        @foreach($employees as $employee)
          <tr>
            <td><strong>{{ $employee->name }}</strong></td>
            <td>{{ $employee->email }}</td>
            <td>{{ match($employee->role){'owner'=>'Administrator','admin'=>'Manager / Secretary',default=>ucfirst($employee->role)} }}</td>
            <td><span class="pill {{ $employee->is_active ? 'pill-green' : 'pill-red' }}">{{ $employee->is_active ? 'Active' : 'Disabled' }}</span></td>
            <td>
              @if($employee->role !== 'owner' && $employee->id !== auth()->id())
                <form novalidate action="{{ route('employees.status', $employee) }}" method="POST" data-confirm="Change this employee's access?">
                  @csrf
                  @method('PATCH')
                  <button type="submit" class="link">{{ $employee->is_active ? 'Disable' : 'Activate' }}</button>
                </form>
              @endif
              @if(auth()->user()->role==='owner' && $employee->role!=='owner' && $employee->is_active && $employee->must_change_password)<form novalidate method="POST" action="{{ route('users.reissue',$employee) }}" data-confirm="Replace the temporary password? The previous password will no longer work.">@csrf<button class="link">Reissue temporary password</button></form>@endif
            </td>
          </tr>
        @endforeach
      </tbody>
    </table>
  </div>
<div class="pagination">{{ $employees->links() }}</div></section>
@endsection
