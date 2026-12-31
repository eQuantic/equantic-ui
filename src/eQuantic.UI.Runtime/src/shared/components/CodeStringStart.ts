import { equals as $eq$equals } from "../../utils/equals";
import { hashCombine as $eq$hash$combine } from "../../utils/hash";
import { recordText as $eq$text$record } from "../../utils/plain-text";
import { withPatch as $eq$withPatch } from "../../utils/with-patch";

export class CodeStringStart { declare textStart: number; declare state: number; constructor(textStart: any = 0, state: any = 0) {this.textStart = textStart;this.state = state;} equals(o: unknown) { return o instanceof CodeStringStart && o.constructor === this.constructor && $eq$equals(this.textStart, o.textStart) && $eq$equals(this.state, o.state); } with(patch: any): CodeStringStart { return $eq$withPatch(this, patch); } static $record = true; static $zero(): CodeStringStart { const $self: any = Object.create(CodeStringStart.prototype); $self.textStart = 0; $self.state = 0; return $self; } getHashCode(): number { return $eq$hash$combine(this.textStart, this.state); } toString() { return $eq$text$record(this, 'CodeStringStart', [['TextStart', 'int32'], ['State', 'int32']]); } }
