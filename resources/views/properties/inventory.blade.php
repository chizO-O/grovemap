@extends('layouts.app')
@section('title','Lot inventory')
@section('content')
<a class="btn secondary" href="{{ route('properties.show',$property) }}">Back</a>
<h1>{{ $property->name }} — Lot inventory</h1>
<section class="panel pad"><h2>Inventory overview</h2><p>Total lots: {{ number_format($capacity) }} · Available: {{ number_format($available) }} · Occupied: {{ number_format($occupied->count()) }} · Unconfigured: {{ number_format($unconfigured) }}</p></section>
<section class="panel pad">
<h2>{{ $single ? 'Property lots' : 'Blocks' }}</h2>
<div style="display:grid;grid-template-columns:repeat(auto-fit,minmax(min(100%,220px),1fr));gap:16px">
@foreach($cards as $card)
<a href="{{ route('properties.inventory',[$property,'block'=>$card['number'],'block_page'=>$blockPage,'configure'=>1]) }}" data-block-card class="panel pad" style="margin:0;{{ $selected===$card['number']?'outline:2px solid #16866a;':'' }}" @if($selected===$card['number']) aria-current="true" @endif>
<strong>{{ $single?'All lots':'Block '.$card['number'] }}</strong><p>{{ number_format($perBlock) }} total lots</p>
<div style="display:flex;height:8px;border-radius:8px;overflow:hidden;background:#d1d5db;margin-bottom:12px">
<span style="background:#16866a;width:{{ $perBlock?min(100,100*$card['available']/$perBlock):0 }}%"></span><span style="background:#dc7777;width:{{ $perBlock?min(100,100*$card['occupied']/$perBlock):0 }}%"></span></div>
<div style="color:#146b56">Available: {{ $card['available'] }}</div><div style="color:#a33b3b">Occupied: {{ $card['occupied'] }}</div><div class="muted">Unconfigured: {{ $card['unconfigured'] }}</div>
</a>
@endforeach
</div>
@if($blocks>24)<p>Block page {{ $blockPage }} of {{ ceil($blocks/24) }} @if($blockPage>1)<a class="btn secondary" href="{{ route('properties.inventory',[$property,'block_page'=>$blockPage-1,'block'=>($blockPage-2)*24+1]) }}">Previous</a>@endif @if($blockPage*24<$blocks)<a class="btn secondary" href="{{ route('properties.inventory',[$property,'block_page'=>$blockPage+1,'block'=>$blockPage*24+1]) }}">Next</a>@endif</p>@endif
</section>
<style>
#lot-configuration { scroll-margin-top: 90px; }
#lot-configuration.guide-highlight { animation: lot-guide 1.4s ease-out; }
@keyframes lot-guide { 0%,35% { box-shadow: 0 0 0 3px #16866a; } 100% { box-shadow: 0 0 0 0 transparent; } }
@media (prefers-reduced-motion: reduce) { #lot-configuration.guide-highlight { animation: none; outline: 2px solid #16866a; } }
</style>
<section class="panel pad" id="lot-configuration" tabindex="-1"><h2 id="lot-config-heading">{{ $single ? 'Configure lot specifications' : 'Configure lots — Block '.old('block',$selected) }}</h2>
<form method="POST" novalidate action="{{ route('properties.inventory.store',$property) }}" id="lot-config">@csrf
<label class="field-label">Configuration mode<select name="mode" id="lot-mode"><option value="individual" @selected(old('mode','individual')==='individual')>Configure individual lot</option><option value="bulk" @selected(old('mode')==='bulk')>Configure multiple lots (bulk)</option></select></label>
<div class="form-grid">
@if($single)<input type="hidden" name="block" value="0">@else
<label class="field-label">Block number<select name="block">@for($i=1;$i<=$blocks;$i++)<option value="{{ $i }}" @selected((int)old('block',$selected)===$i)>Block {{ $i }}</option>@endfor</select></label>@endif
<label class="field-label"><span id="first-label">Lot number</span><input name="first" id="first-lot" inputmode="numeric" value="{{ old('first',1) }}"></label>
<label class="field-label" id="last-field">To lot number<input name="last" id="last-lot" inputmode="numeric" value="{{ old('last',1) }}"></label>
<label class="field-label">Area per lot (sqm)<input name="area" value="{{ old('area') }}" data-money></label>
<label class="field-label">Pricing method<select name="pricing"><option value="fixed" @selected(old('pricing','fixed')==='fixed')>Fixed selling price</option><option value="sqm" @selected(old('pricing')==='sqm')>Price per square meter</option></select></label>
<label class="field-label">Price / rate (₱)<input name="rate" value="{{ old('rate') }}" data-money></label></div>
<p id="lot-count" aria-live="polite"></p><p class="muted">Occupied lots cannot be reconfigured. Saving replaces specifications for selected unoccupied lots.</p>
<button class="btn primary">Save lot specifications</button></form></section>
<section class="panel pad"><h2>{{ $single?'Configured lots':'Block '.$selected.' — Configured lots' }}</h2><div class="table-scroll"><table><thead><tr><th>Lot</th><th>Area (sqm)</th><th>Price</th><th>Status</th></tr></thead><tbody>@forelse($lots as $lot)<tr><td>{{ $lot->plot }}</td><td>{{ number_format($lot->area,2) }}</td><td>₱{{ number_format($lot->price,2) }}</td><td>{{ $occupied->contains($lot->block.':'.$lot->plot) ? 'Occupied' : 'Available' }}</td></tr>@empty<tr><td colspan="4">No configured lots in this selection.</td></tr>@endforelse</tbody></table></div>{{ $lots->links() }}</section>
<script>
(()=>{const mode=document.getElementById('lot-mode'),first=document.getElementById('first-lot'),last=document.getElementById('last-lot'),field=document.getElementById('last-field'),label=document.getElementById('first-label'),count=document.getElementById('lot-count');const update=()=>{const bulk=mode.value==='bulk';field.style.display=bulk?'':'none';last.disabled=!bulk;label.textContent=bulk?'From lot number':'Lot number';const a=Number(first.value),b=bulk?Number(last.value):a;count.textContent=Number.isInteger(a)&&Number.isInteger(b)&&a>=1&&b>=a&&b<={{ (int)$perBlock }}&&b-a<1000?`${b-a+1} lot(s) will be configured.`:'Enter a valid lot range (maximum 1,000 per save).';};[mode,first,last].forEach(el=>el.addEventListener('input',update));update();})();
(()=>{
 const panel=document.getElementById('lot-configuration'), block=document.querySelector('#lot-config select[name="block"]'), heading=document.getElementById('lot-config-heading');
 const reduced=window.matchMedia('(prefers-reduced-motion: reduce)').matches;
 function guide(){panel.focus({preventScroll:true});panel.scrollIntoView({behavior:reduced?'instant':'smooth',block:'start'});panel.classList.remove('guide-highlight');void panel.offsetWidth;panel.classList.add('guide-highlight');}
 if(block) block.addEventListener('change',()=>{heading.textContent='Configure lots — Block '+block.value;});
 document.querySelectorAll('[data-block-card][aria-current="true"]').forEach(card=>card.addEventListener('click',event=>{if(event.ctrlKey||event.metaKey||event.shiftKey||event.altKey)return;event.preventDefault();if(block){block.value={{ (int)$selected }};block.dispatchEvent(new Event('change'));}guide();}));
 const url=new URL(window.location.href);
 if(url.searchParams.get('configure')==='1'){url.searchParams.delete('configure');history.replaceState(history.state,'',url);requestAnimationFrame(()=>requestAnimationFrame(guide));}
})();
</script>
@endsection
