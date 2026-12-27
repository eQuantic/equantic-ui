import { CodeRange } from "./CodeRange";
import { equals as $eq$equals } from "../../utils/equals";
import { hashCombine as $eq$hash$combine } from "../../utils/hash";
import { recordText as $eq$text$record } from "../../utils/plain-text";
import { withPatch as $eq$withPatch } from "../../utils/with-patch";

export class CodeInnerChange { declare original: CodeRange; declare modified: CodeRange; constructor(original: any = CodeRange.$zero(), modified: any = CodeRange.$zero()) {this.original = original;this.modified = modified;} equals(o: unknown) { return o instanceof CodeInnerChange && o.constructor === this.constructor && $eq$equals(this.original, o.original) && $eq$equals(this.modified, o.modified); } with(patch: any): CodeInnerChange { return $eq$withPatch(this, patch); } static $record = true; static $zero(): CodeInnerChange { const $self: any = Object.create(CodeInnerChange.prototype); $self.original = CodeRange.$zero(); $self.modified = CodeRange.$zero(); return $self; } getHashCode(): number { return $eq$hash$combine(this.original, this.modified); } static get $hydration() { return { original: CodeRange, modified: CodeRange }; } toString() { return $eq$text$record(this, 'CodeInnerChange', ['Original', 'Modified']); } }
