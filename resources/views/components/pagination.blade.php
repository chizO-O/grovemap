<nav class="gm-pagination" aria-label="Pagination">
<span>Showing {{ $paginator->firstItem() ?? 0 }} to {{ $paginator->lastItem() ?? 0 }} of {{ $paginator->total() }}</span>
<form novalidate method="GET" action="{{ request()->url() }}">
@foreach(request()->except(['page','per_page']) as $key=>$value)@if(is_scalar($value))<input type="hidden" name="{{ $key }}" value="{{ $value }}">@endif @endforeach
<label>Per page <select name="per_page">@foreach([10,25,50] as $size)<option @selected($paginator->perPage()===$size)>{{ $size }}</option>@endforeach</select></label><button class="btn secondary small">Apply</button></form>
@if($paginator->previousPageUrl())<a class="btn secondary small" href="{{ $paginator->previousPageUrl() }}" rel="prev">Previous</a>@endif
<span>Page {{ $paginator->currentPage() }} of {{ $paginator->lastPage() }}</span>
@if($paginator->nextPageUrl())<a class="btn secondary small" href="{{ $paginator->nextPageUrl() }}" rel="next">Next</a>@endif
</nav>
