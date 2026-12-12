<?php
namespace App\Services;
use InvalidArgumentException;
/** Exact cent-based arithmetic. Never use binary floats for ledger balances. */
final class Money {
 public static function cents(string|int $value):int {
  $value=trim((string)$value);
  if(!preg_match('/^-?\d+(?:\.\d{1,2})?$/D',$value))throw new InvalidArgumentException('Invalid monetary amount.');
  $negative=str_starts_with($value,'-');$raw=ltrim($value,'-');
  [$whole,$decimal]=array_pad(explode('.',$raw),2,'0');
  $cents=((int)$whole*100)+(int)str_pad($decimal,2,'0');
  return $negative?-$cents:$cents;
 }
 public static function decimal(int $cents):string {
  $sign=$cents<0?'-':'';$amount=abs($cents);
  return $sign.intdiv($amount,100).'.'.str_pad((string)($amount%100),2,'0',STR_PAD_LEFT);
 }
 public static function peso(int $cents):string {return ($cents<0?'-':'').'₱'.number_format(intdiv(abs($cents),100),0,'.',',').'.'.str_pad((string)(abs($cents)%100),2,'0',STR_PAD_LEFT);}
}
