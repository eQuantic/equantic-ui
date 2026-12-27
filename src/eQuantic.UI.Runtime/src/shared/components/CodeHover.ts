import { CodeRange } from "./CodeRange";
import { equals as $eq$equals } from "../../utils/equals";
import { hashCombine as $eq$hash$combine } from "../../utils/hash";
import { recordText as $eq$text$record } from "../../utils/plain-text";
import { withPatch as $eq$withPatch } from "../../utils/with-patch";

export class CodeHover { declare range: CodeRange; declare text: string; declare signature: string | null; constructor(range: any = CodeRange.$zero(), text: any = null) {this.range = range;this.text = text;this.signature = null;} equals(o: unknown) { return o instanceof CodeHover && o.constructor === this.constructor && $eq$equals(this.range, o.range) && $eq$equals(this.text, o.text) && $eq$equals(this.signature, o.signature); } with(patch: any): CodeHover { return $eq$withPatch(this, patch); } static $record = true; getHashCode(): number { return $eq$hash$combine(this.range, this.text, this.signature); } static get $hydration() { return { range: CodeRange }; } toString() { return $eq$text$record(this, 'CodeHover', ['Range', 'Text', 'Signature']); } }
