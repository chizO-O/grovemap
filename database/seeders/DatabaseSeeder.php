<?php
namespace Database\Seeders;
use Illuminate\Database\Seeder;
use App\Models\Location;
class DatabaseSeeder extends Seeder {
 public function run():void {
  Location::firstOrCreate(['name'=>'Toril'],['active'=>true]);
 }
}
