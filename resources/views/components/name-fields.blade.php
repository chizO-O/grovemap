@props(['person'=>null])
@foreach(['first_name'=>'Given name','last_name'=>'Last name','middle_initial'=>'Middle initial'] as $key=>$label)
<label class="field-label">{{ $label }}{{ $key==='middle_initial'?' (optional)':' *' }}<input name="{{ $key }}" value="{{ old($key,$person?->{$key}) }}" @if($key==='middle_initial') maxlength="1" @endif>@error($key)<span class="field-error">{{ $message }}</span>@enderror</label>
@endforeach
<label class="field-label">Suffix (optional)<select name="suffix"><option value="">None</option>@foreach(['Jr.','Sr.','II','III','IV','V'] as $suffix)<option @selected(old('suffix',$person?->suffix)===$suffix)>{{ $suffix }}</option>@endforeach</select>@error('suffix')<span class="field-error">{{ $message }}</span>@enderror</label>
