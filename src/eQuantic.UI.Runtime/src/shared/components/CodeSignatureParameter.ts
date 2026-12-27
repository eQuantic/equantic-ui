import { equals as $eq$equals } from "../../utils/equals";
import { hashCombine as $eq$hash$combine } from "../../utils/hash";
import { recordText as $eq$text$record } from "../../utils/plain-text";
import { withPatch as $eq$withPatch } from "../../utils/with-patch";

export class CodeSignatureParameter { declare label: string; declare documentation: string | null; declare start: number | null; constructor(label: any = null) {this.label = label;this.documentation = null;this.start = null;} equals(o: unknown) { return o instanceof CodeSignatureParameter && o.constructor === this.constructor && $eq$equals(this.label, o.label) && $eq$equals(this.documentation, o.documentation) && $eq$equals(this.start, o.start); } with(patch: any): CodeSignatureParameter { return $eq$withPatch(this, patch); } static $record = true; getHashCode(): number { return $eq$hash$combine(this.label, this.documentation, this.start); } toString() { return $eq$text$record(this, 'CodeSignatureParameter', ['Label', 'Documentation', ['Start', 'int32']]); } }
