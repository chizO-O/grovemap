<div class="toast-stack" aria-live="polite" aria-atomic="false">
@foreach(['success','error','warning','info'] as $type)
@if(session($type))<div class="toast {{ $type }}" role="{{ $type==='error'?'alert':'status' }}"><span>{{ session($type) }}</span><button type="button" aria-label="Dismiss notification">×</button></div>@endif
@endforeach
@foreach($errors->all() as $error)<div class="toast error" role="alert"><span>{{ $error }}</span><button type="button" aria-label="Dismiss error">×</button></div>@endforeach
</div>
@if(session('new_login'))<div class="alert warning"><strong>Store this information securely — it will not appear again:</strong><div>{{ session('new_login') }}</div></div>@endif

@if($errors->any())<script type="application/json" id="gm-validation-errors">{!! json_encode($errors->toArray(), JSON_HEX_TAG|JSON_HEX_AMP|JSON_HEX_APOS|JSON_HEX_QUOT) !!}</script>@endif
