import { closingLike as $eq$closingLike, sameClosure as $eq$sameClosure } from "../../utils/closures";
import { hashCombine as $eq$hash$combine } from "../../utils/hash";
import { sameGeneric as $eq$collections$sameGeneric } from "../../utils/key-equality";
import { recordText as $eq$text$record } from "../../utils/plain-text";
import { twinJson as $eq$json } from "../../utils/twin-json";
import { withPatch as $eq$withPatch } from "../../utils/with-patch";

export class EmittedSlot<TValue> { declare value: TValue; constructor(value: any) {this.value = null!;this.value = value;} equals(o: unknown) { return o instanceof EmittedSlot && $eq$sameClosure(this, o) && $eq$collections$sameGeneric(this.value, o.value); } with(patch: any): EmittedSlot<TValue> { return $eq$withPatch(this, patch); } static $record = true; $clone(): EmittedSlot<TValue> { const $copied: any = $eq$closingLike(Object.create(EmittedSlot.prototype), this); $copied.value = this.value; return $copied; } static $zero($zTValue: any = null): EmittedSlot<any> { const $self: any = Object.create(EmittedSlot.prototype); $self.value = $zTValue; return $self; } getHashCode(): number { return $eq$hash$combine(this.value); } toJSON(): Record<string, unknown> { return $eq$json(this, []); } toString() { return $eq$text$record(this, 'EmittedSlot', ['Value']); } }
