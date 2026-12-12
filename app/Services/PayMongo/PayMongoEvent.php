<?php
namespace App\Services\PayMongo;

/**
 * Normalises PayMongo webhook payloads. PayMongo's docs show two envelope shapes, so we accept both:
 *  A) {"event_type":"send.webhook","data":{"type":"checkout_session.payment.paid","livemode":false,"data":{<resource>}}}
 *  B) {"data":{"id":"evt_...","type":"event","attributes":{"type":"checkout_session.payment.paid","livemode":false,"data":{<resource>}}}}
 */
final class PayMongoEvent {
 public function __construct(public readonly string $type,public readonly ?bool $livemode,public readonly array $resource,public readonly ?string $id=null) {}
 public static function fromPayload(array $payload):?self {
  $data=$payload['data'] ?? null;
  if(!is_array($data))return null;
  if(isset($data['type']) && is_string($data['type']) && str_contains($data['type'],'.'))
   return new self($data['type'],self::bool($data['livemode'] ?? null),is_array($data['data'] ?? null)?$data['data']:[],isset($data['id'])?(string)$data['id']:null);
  $attributes=$data['attributes'] ?? null;
  if(is_array($attributes) && isset($attributes['type']) && is_string($attributes['type']))
   return new self($attributes['type'],self::bool($attributes['livemode'] ?? null),is_array($attributes['data'] ?? null)?$attributes['data']:[],isset($data['id'])?(string)$data['id']:null);
  return null;
 }
 private static function bool(mixed $v):?bool {return is_bool($v)?$v:null;}
}
