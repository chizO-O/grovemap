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
  <form method="POST" action="{{ route('employees.store') }}">
    @csrf
    <label class="field-label">Full name *<input name="name" required></label>
    <label class="field-label">Email *<input type="email" name="email" required></label>
    <label class="field-label">Role *
      <select name="role">
        <option value="cashier">Cashier</option>
        <option value="admin">Secretary / Admin</option>
      </select>
    </label>
    <div class="form-actions"><button class="btn primary" type="submit">Create Employee</button></div>
    <p class="muted tiny">The one-time temporary password appears after account creation.</p>
  </form>
</section>
<section class="panel">
  <div class="panel-head"><h2>Authorized employees</h2></div>
  <div class="table-scroll">
    <table>
      <thead><tr><th>NAME</th><th>EMAIL</th><th>ROLE</th><th>STATUS</th><th>ACTION</th></tr></thead>
      <tbody>
        @foreach($employees as $employee)
          <tr>
            <td><strong>{{ $employee->name }}</strong></td>
            <td>{{ $employee->email }}</td>
            <td>{{ $employee->role === 'admin' ? 'Secretary / Admin' : ucfirst($employee->role) }}</td>
            <td><span class="pill {{ $employee->is_active ? 'pill-green' : 'pill-red' }}">{{ $employee->is_active ? 'Active' : 'Disabled' }}</span></td>
            <td>
              @if($employee->role !== 'owner' && $employee->id !== auth()->id())
                <form action="{{ route('employees.status', $employee) }}" method="POST" data-confirm="Change this employee's access?">
                  @csrf
                  @method('PATCH')
                  <button type="submit" class="link">{{ $employee->is_active ? 'Disable' : 'Activate' }}</button>
                </form>
              @endif
            </td>
          </tr>
        @endforeach
      </tbody>
    </table>
  </div>
</section>
@endsection
