<?php
namespace App\Http\Controllers;
use App\Models\Location;
use Illuminate\Http\Request;
class LocationController extends Controller {
 public function store(Request $request){$data=$request->validate(['name'=>'required|string|max:100|unique:locations,name']);Location::create($data);return back()->with('success','New property location added.');}
}
