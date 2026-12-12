<?php
// Standalone smoke test: php scripts/check-money.php (no Composer dependency).
require dirname(__DIR__).'/app/Services/Money.php';
use App\Services\Money;
if (Money::cents('500000.00') !== 50000000) throw new RuntimeException('Cents incorrect');
if (Money::cents('0.01') !== 1) throw new RuntimeException('One cent incorrect');
if (Money::decimal(10001) !== '100.01') throw new RuntimeException('Decimal incorrect');
if (Money::peso(50000000) !== '₱500,000.00') throw new RuntimeException('Formatting incorrect');
$thrown=false;
try { Money::cents('1.001'); } catch (InvalidArgumentException $e) { $thrown=true; }
if (!$thrown) throw new RuntimeException('Invalid cents were accepted');
echo "Money smoke checks passed.\n";
