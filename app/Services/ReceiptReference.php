<?php
namespace App\Services;

final class ReceiptReference {
 public static function normalize(string $reference): string {
  $value = strtoupper(trim($reference));
  return ltrim($value, '0') ?: ($value === '' ? '' : '0');
 }
}
