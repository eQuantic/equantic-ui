import { $SheetAxisValue } from "../runtime-exports";
import { text as $eq$enums$text } from "../../utils/enums";
import { equals as $eq$equals } from "../../utils/equals";
import { hashCombine as $eq$hash$combine } from "../../utils/hash";
import { enumRestorer as $eq$hydrate$enum } from "../../utils/hydrate-scalars";
import { recordText as $eq$text$record } from "../../utils/plain-text";
import { withPatch as $eq$withPatch } from "../../utils/with-patch";

export class SheetShift { declare axis: $SheetAxisValue; declare at: number; declare delta: number; constructor(axis: any = 'rows', at: any = 0, delta: any = 0) {this.axis = axis;this.at = at;this.delta = delta;} equals(o: unknown) { return o instanceof SheetShift && o.constructor === this.constructor && $eq$equals(this.axis, o.axis) && $eq$equals(this.at, o.at) && $eq$equals(this.delta, o.delta); } with(patch: any): SheetShift { return $eq$withPatch(this, patch); } static $record = true; static $zero(): SheetShift { const $self: any = Object.create(SheetShift.prototype); $self.axis = 'rows'; $self.at = 0; $self.delta = 0; return $self; } getHashCode(): number { return $eq$hash$combine(this.axis, this.at, this.delta); } static get $hydration() { return { axis: $eq$hydrate$enum }; } toString() { return $eq$text$record(this, 'SheetShift', [['Axis', ($v: any) => $eq$enums$text($v, { names: ['Rows', 'Cols'], keys: ['rows', 'cols'], values: [0, 1], flags: false, digits: 2, unsigned: true })], ['At', 'int32'], ['Delta', 'int32']]); } }
