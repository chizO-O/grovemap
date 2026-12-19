<?php
namespace App\Http\Controllers;
use App\Models\PropertyProject;
use App\Services\Money;
use Illuminate\Http\Request;
use Illuminate\Support\Facades\DB;
use Illuminate\Validation\ValidationException;
class LotInventoryController extends Controller {
 public function index(Request $request, PropertyProject $property){
  abort_unless($property->location->name==='Toril',404);
  $single=$property->property_type==='single_lot';
  $blocks=$single?1:(int)$property->block_count;
  $perBlock=$single?(int)$property->lot_count:(int)$property->lots_per_block;
  $capacity=$blocks*$perBlock;
  $occupied=$property->accounts()->get()->map(fn($a)=>($single?0:(int)$a->block_number).':'.(int)$a->lot_number)->unique();
  $configured=DB::table('property_lots')->where('property_project_id',$property->id)->get(['block','plot']);
  $availableLots=$configured->reject(fn($l)=>$occupied->contains($l->block.':'.$l->plot));
  $available=$availableLots->count(); $unconfigured=max(0,$capacity-$occupied->count()-$available);
  $availableByBlock=$availableLots->countBy('block');
  $occupiedByBlock=$occupied->countBy(fn($key)=>(int)explode(':',$key)[0]);
  $blockPage=max(1,min((int)$request->query('block_page',1),max(1,(int)ceil($blocks/24))));
  $start=($blockPage-1)*24+1; $end=min($blocks,$start+23);
  $cards=[]; for($i=$start;$i<=$end;$i++){ $n=$single?0:$i; $a=$availableByBlock->get($n,0); $o=$occupiedByBlock->get($n,0); $cards[]=['number'=>$n,'available'=>$a,'occupied'=>$o,'unconfigured'=>max(0,$perBlock-$a-$o)]; }
  $selected=$single?0:max(1,min(max(1,$blocks),(int)$request->query('block',old('block',1))));
  $lots=DB::table('property_lots')->where('property_project_id',$property->id)->where('block',$selected)->orderBy('plot')->paginate(50)->withQueryString();
  return view('properties.inventory',compact('property','lots','occupied','available','capacity','unconfigured','single','blocks','perBlock','cards','blockPage','selected'));
 }
 public function store(Request $request,PropertyProject $property){
  abort_unless($property->location->name==='Toril',404);
  if($request->input('mode')==='individual') $request->merge(['last'=>$request->input('first')]);
  $d=$request->validate(['block'=>'required|integer|min:0','first'=>'required|integer|min:1','last'=>'required|integer|gte:first','area'=>'required|numeric|gt:0|decimal:0,2|max:9999999','pricing'=>'required|in:fixed,sqm','rate'=>'required|numeric|gt:0|decimal:0,2|max:999999999']);
  DB::transaction(function()use($property,$d){$p=PropertyProject::lockForUpdate()->findOrFail($property->id);$single=$p->property_type==='single_lot';$fail=fn($m)=>throw ValidationException::withMessages(['first'=>$m]);if(!$p->property_type||($single?$d['block']!=0:($d['block']<1||$d['block']>$p->block_count))||$d['last']>($single?$p->lot_count:$p->lots_per_block)||$d['last']-$d['first']>999)$fail('Invalid block or plot range (maximum 1,000 per save).');
  $q=DB::table('property_lots')->where('property_project_id',$p->id);$area=Money::cents((string)$d['area']);$rate=Money::cents((string)$d['rate']);$price=$d['pricing']==='fixed'?$rate:(int)round($area*$rate/100);if($price<=0||$price>99999999999999)$fail('Invalid calculated price.');
  $occupied=$p->accounts()->get();$used=0;foreach($occupied as $a){if(($single||(int)$a->block_number===(int)$d['block'])&&(int)$a->lot_number>=$d['first']&&(int)$a->lot_number<=$d['last'])$fail('Occupied lots cannot be reconfigured.');if(!(clone $q)->where('block',$single?0:(int)$a->block_number)->where('plot',(int)$a->lot_number)->exists()){$used+=Money::cents($a->lot_area??'0');}}
  $used+=Money::cents((string)(clone $q)->where(fn($x)=>$x->where('block','!=',$d['block'])->orWhere('plot','<',$d['first'])->orWhere('plot','>',$d['last']))->sum('area'));if($used+$area*($d['last']-$d['first']+1)>Money::cents($p->total_area))$fail('Configured area exceeds property area.');
  for($i=$d['first'];$i<=$d['last'];$i++)DB::table('property_lots')->updateOrInsert(['property_project_id'=>$p->id,'block'=>$d['block'],'plot'=>$i],['area'=>Money::decimal($area),'pricing'=>$d['pricing'],'rate'=>Money::decimal($rate),'price'=>Money::decimal($price),'created_at'=>now(),'updated_at'=>now()]);});return back()->with('success','Lot specifications saved.');
 }
}
