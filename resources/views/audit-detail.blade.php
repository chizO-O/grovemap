@extends('layouts.app')
@section('title','Audit Details')
@section('content')
<div class="page-heading"><div><h1>{{ ucwords(str_replace('_',' ',$log->action)) }}</h1><p><x-audit-summary :log="$log" /></p></div><a class="btn secondary" href="{{ route('audit.index') }}">Back to audit history</a></div>
@include('audit-detail-content')
@endsection
