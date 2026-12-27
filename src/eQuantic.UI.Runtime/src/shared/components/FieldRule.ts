import { equals as $eq$equals } from "../../utils/equals";
import { hashCombine as $eq$hash$combine } from "../../utils/hash";
import { recordText as $eq$text$record } from "../../utils/plain-text";
import { withPatch as $eq$withPatch } from "../../utils/with-patch";

export class FieldRule { declare message: string; declare holds: (value: string) => boolean; constructor(message: any = null, holds: any = null) {this.message = message;this.holds = holds;} equals(o: unknown) { return o instanceof FieldRule && o.constructor === this.constructor && $eq$equals(this.message, o.message) && $eq$equals(this.holds, o.holds); } with(patch: any): FieldRule { return $eq$withPatch(this, patch); } static $record = true; getHashCode(): number { return $eq$hash$combine(this.message, this.holds); } toString() { return $eq$text$record(this, 'FieldRule', ['Message', ['Holds', ($v: any) => $v == null ? '' : 'System.Func`2[System.String,System.Boolean]']]); } }
