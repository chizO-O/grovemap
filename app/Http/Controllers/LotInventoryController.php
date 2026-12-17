<?php
namespace App\Http\Controllers;
use App\Models\PropertyProject;
use App\Services\Money;
use Illuminate\Http\Request;
use Illuminate\Support\Facades\DB;
use Illuminate\Validation\ValidationException;
class LotInventoryController extends Controller {
 public function index(PropertyProject $property){abort_unless($property->location->name==='Toril',404);$lots=DB::table('property_lots')->where('property_project_id',$property->id)->orderBy('block')->orderBy('plot')->paginate(50);return view('properties.inventory',compact('property','lots'));}
 public function store(Request $request,PropertyProject $property){
  abort_unless($property->location->name==='Toril',404);
  $d=$request->validate(['block'=>'required|integer|min:0','first'=>'required|integer|min:1','last'=>'required|integer|gte:first','area'=>'required|numeric|gt:0|decimal:0,2|max:9999999','pricing'=>'required|in:fixed,sqm','rate'=>'required|numeric|gt:0|decimal:0,2|max:999999999']);
  DB::transaction(function()use($property,$d){$p=PropertyProject::lockForUpdate()->findOrFail($property->id);$single=$p->property_type==='single_lot';$fail=fn($m)=>throw ValidationException::withMessages(['first'=>$m]);if(!$p->property_type||($single?$d['block']!=0:($d['block']<1||$d['block']>$p->block_count))||$d['last']>($single?$p->lot_count:$p->lots_per_block)||$d['last']-$d['first']>999)$fail('Invalid block or plot range (maximum 1,000 per save).');
  $q=DB::table('property_lots')->where('property_project_id',$p->id);$area=Money::cents((string)$d['area']);$rate=Money::cents((string)$d['rate']);$price=$d['pricing']==='fixed'?$rate:(int)round($area*$rate/100);if($price<=0||$price>99999999999999)$fail('Invalid calculated price.');
  $occupied=$p->accounts()->get();$used=0;foreach($occupied as $a){if(($single||(int)$a->block_number===$d['block'])&&(int)$a->lot_number>=$d['first']&&(int)$a->lot_number<=$d['last'])$fail('Occupied lots cannot be reconfigured.');if(!(clone $q)->where('block',$single?0:(int)$a->block_number)->where('plot',(int)$a->lot_number)->exists()){$used+=Money::cents($a->lot_area??'0');}}
  $used+=Money::cents((string)(clone $q)->where(fn($x)=>$x->where('block','!=',$d['block'])->orWhere('plot','<',$d['first'])->orWhere('plot','>',$d['last']))->sum('area'));if($used+$area*($d['last']-$d['first']+1)>Money::cents($p->total_area))$fail('Configured area exceeds property area.');
  for($i=$d['first'];$i<=$d['last'];$i++)DB::table('property_lots')->updateOrInsert(['property_project_id'=>$p->id,'block'=>$d['block'],'plot'=>$i],['area'=>Money::decimal($area),'pricing'=>$d['pricing'],'rate'=>Money::decimal($rate),'price'=>Money::decimal($price),'created_at'=>now(),'updated_at'=>now()]);});return back()->with('success','Lot specifications saved.');
 }
}
