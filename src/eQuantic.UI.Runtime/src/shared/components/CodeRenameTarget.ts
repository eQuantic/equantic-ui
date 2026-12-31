import { CodePosition } from "./CodePosition";
import { CodeRange } from "./CodeRange";
import { equals as $eq$equals } from "../../utils/equals";
import { hashCombine as $eq$hash$combine } from "../../utils/hash";
import { recordText as $eq$text$record } from "../../utils/plain-text";
import { withPatch as $eq$withPatch } from "../../utils/with-patch";

export class CodeRenameTarget { declare range: CodeRange; declare name: string | null; declare refusal: string | null; constructor(range: any = CodeRange.$zero()) {this.range = range;this.name = null;this.refusal = null;} equals(o: unknown) { return o instanceof CodeRenameTarget && o.constructor === this.constructor && $eq$equals(this.range, o.range) && $eq$equals(this.name, o.name) && $eq$equals(this.refusal, o.refusal); } with(patch: any): CodeRenameTarget { return $eq$withPatch(this, patch); } static $record = true; getHashCode(): number { return $eq$hash$combine(this.range, this.name, this.refusal); } static get $hydration() { return { range: CodeRange }; } static refused(reason: string) {let $n0: CodeRenameTarget; return ($n0 = new CodeRenameTarget(new CodeRange(CodePosition.start)), $n0.refusal = reason, $n0);} toString() { return $eq$text$record(this, 'CodeRenameTarget', ['Range', 'Name', 'Refusal']); } }
