import { equals as $eq$equals } from "../../utils/equals";
import { hashCombine as $eq$hash$combine } from "../../utils/hash";
import { saturate as $eq$num$saturate } from "../../utils/overflow";
import { recordText as $eq$text$record } from "../../utils/plain-text";
import { withPatch as $eq$withPatch } from "../../utils/with-patch";

export class ValueTicks { declare min: number; declare max: number; declare step: number; constructor(min: any = 0, max: any = 0, step: any = 0) {this.min = min;this.max = max;this.step = step;} equals(o: unknown) { return o instanceof ValueTicks && o.constructor === this.constructor && $eq$equals(this.min, o.min) && $eq$equals(this.max, o.max) && $eq$equals(this.step, o.step); } with(patch: any): ValueTicks { return $eq$withPatch(this, patch); } static $record = true; getHashCode(): number { return $eq$hash$combine(this.min, this.max, this.step); } at(index: number) {return this.min + index * this.step;} get count() {return $eq$num$saturate(Math.floor((this.max - this.min) / this.step + 0.5)) + 1 | 0;} get span() {return this.max - this.min;} toString() { return $eq$text$record(this, 'ValueTicks', ['Min', 'Max', 'Step', ['Count', 'int32'], 'Span']); } }
