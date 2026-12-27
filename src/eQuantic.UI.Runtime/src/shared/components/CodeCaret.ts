import { CodeRange } from "./CodeRange";
import { equals as $eq$equals } from "../../utils/equals";
import { hashCombine as $eq$hash$combine } from "../../utils/hash";
import { singleRestorer as $eq$hydrate$single } from "../../utils/hydrate-scalars";
import { recordText as $eq$text$record } from "../../utils/plain-text";
import { withPatch as $eq$withPatch } from "../../utils/with-patch";

export class CodeCaret { declare selection: CodeRange; declare advance: number; constructor(selection: any = CodeRange.$zero(), advance: any = 0) {this.selection = selection;this.advance = advance;} equals(o: unknown) { return o instanceof CodeCaret && o.constructor === this.constructor && $eq$equals(this.selection, o.selection) && $eq$equals(this.advance, o.advance); } with(patch: any): CodeCaret { return $eq$withPatch(this, patch); } static $record = true; static $zero(): CodeCaret { const $self: any = Object.create(CodeCaret.prototype); $self.selection = CodeRange.$zero(); $self.advance = 0; return $self; } getHashCode(): number { return $eq$hash$combine(this.selection, this.advance); } static get $hydration() { return { selection: CodeRange, advance: $eq$hydrate$single }; } toString() { return $eq$text$record(this, 'CodeCaret', ['Selection', ['Advance', 'single']]); } }
