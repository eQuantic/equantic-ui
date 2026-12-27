import { CodeRange } from "./CodeRange";
import { equals as $eq$equals } from "../../utils/equals";
import { hashCombine as $eq$hash$combine } from "../../utils/hash";
import { recordText as $eq$text$record } from "../../utils/plain-text";
import { withPatch as $eq$withPatch } from "../../utils/with-patch";

export class CodeRewrite { declare range: CodeRange; declare text: string; constructor(range: any = CodeRange.$zero(), text: any = null) {this.range = range;this.text = text;} equals(o: unknown) { return o instanceof CodeRewrite && o.constructor === this.constructor && $eq$equals(this.range, o.range) && $eq$equals(this.text, o.text); } with(patch: any): CodeRewrite { return $eq$withPatch(this, patch); } static $record = true; static $zero(): CodeRewrite { const $self: any = Object.create(CodeRewrite.prototype); $self.range = CodeRange.$zero(); $self.text = null; return $self; } getHashCode(): number { return $eq$hash$combine(this.range, this.text); } static get $hydration() { return { range: CodeRange }; } toString() { return $eq$text$record(this, 'CodeRewrite', ['Range', 'Text']); } }
