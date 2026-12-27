import { equals as $eq$equals } from "../../utils/equals";
import { hashCombine as $eq$hash$combine } from "../../utils/hash";
import { recordText as $eq$text$record } from "../../utils/plain-text";
import { withPatch as $eq$withPatch } from "../../utils/with-patch";

export class CodeFold { declare startLine: number; declare endLine: number; declare placeholder: string | null; constructor(startLine: any = 0, endLine: any = 0) {this.startLine = startLine;this.endLine = endLine;this.placeholder = null;} equals(o: unknown) { return o instanceof CodeFold && o.constructor === this.constructor && $eq$equals(this.startLine, o.startLine) && $eq$equals(this.endLine, o.endLine) && $eq$equals(this.placeholder, o.placeholder); } with(patch: any): CodeFold { return $eq$withPatch(this, patch); } static $record = true; getHashCode(): number { return $eq$hash$combine(this.startLine, this.endLine, this.placeholder); } toString() { return $eq$text$record(this, 'CodeFold', [['StartLine', 'int32'], ['EndLine', 'int32'], 'Placeholder']); } }
