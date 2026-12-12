<?php
namespace Tests\Unit;
use App\Services\Money;
use PHPUnit\Framework\TestCase;

class MoneyTest extends TestCase {
 public function test_amounts_convert_exactly_to_cents():void {
  $this->assertSame(50000000,Money::cents('500000.00'));
  $this->assertSame(3333,Money::cents('33.33'));
  $this->assertSame('0.03',Money::decimal(3));
  $this->assertSame('-2.05',Money::decimal(-205));
 }
 public function test_extra_fractional_digits_are_rejected():void {
  $this->expectException(\InvalidArgumentException::class);
  Money::cents('20.001');
 }
}
