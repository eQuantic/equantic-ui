import { equals as $eq$equals } from "../../utils/equals";
import { format as $eq$text$format } from "../../utils/format";
import { hashCombine as $eq$hash$combine } from "../../utils/hash";
import { recordText as $eq$text$record } from "../../utils/plain-text";
import { withPatch as $eq$withPatch } from "../../utils/with-patch";

export class ValueAxis { declare title: string | null; declare min: number | null; declare max: number | null; declare format: string; declare ticks: number; constructor(title: any = null, min: any = null, max: any = null, format: any = 'N0', ticks: any = 5) {this.title = title;this.min = min;this.max = max;this.format = format;this.ticks = ticks;} equals(o: unknown) { return o instanceof ValueAxis && o.constructor === this.constructor && $eq$equals(this.title, o.title) && $eq$equals(this.min, o.min) && $eq$equals(this.max, o.max) && $eq$equals(this.format, o.format) && $eq$equals(this.ticks, o.ticks); } with(patch: any): ValueAxis { return $eq$withPatch(this, patch); } static $record = true; getHashCode(): number { return $eq$hash$combine(this.title, this.min, this.max, this.format, this.ticks); } label(value: number) {return $eq$text$format(value, this.format, undefined, undefined, 'double');} toString() { return $eq$text$record(this, 'ValueAxis', ['Title', 'Min', 'Max', 'Format', ['Ticks', 'int32']]); } }
