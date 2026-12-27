import { equals as $eq$equals } from "../../utils/equals";
import { hashCombine as $eq$hash$combine } from "../../utils/hash";
import { recordText as $eq$text$record } from "../../utils/plain-text";
import { withPatch as $eq$withPatch } from "../../utils/with-patch";
import { CodeRange } from "./CodeRange";
import { SheetRange } from "./SheetRange";

export class SheetReferenceMark { declare span: CodeRange; declare range: SheetRange; declare tint: number; constructor(span: any = CodeRange.$zero(), range: any = SheetRange.$zero(), tint: any = 0) {this.span = span;this.range = range;this.tint = tint;} equals(o: unknown) { return o instanceof SheetReferenceMark && o.constructor === this.constructor && $eq$equals(this.span, o.span) && $eq$equals(this.range, o.range) && $eq$equals(this.tint, o.tint); } with(patch: any): SheetReferenceMark { return $eq$withPatch(this, patch); } static $record = true; static $zero(): SheetReferenceMark { const $self: any = Object.create(SheetReferenceMark.prototype); $self.span = CodeRange.$zero(); $self.range = SheetRange.$zero(); $self.tint = 0; return $self; } getHashCode(): number { return $eq$hash$combine(this.span, this.range, this.tint); } static get $hydration() { return { span: CodeRange, range: SheetRange }; } toString() { return $eq$text$record(this, 'SheetReferenceMark', ['Span', 'Range', ['Tint', 'int32']]); } }
