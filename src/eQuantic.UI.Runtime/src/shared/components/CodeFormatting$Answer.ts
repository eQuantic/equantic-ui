import { $eq$collections$sameItem, $eq$equals, $eq$hash$combine, $eq$text$record, $eq$withPatch } from "../../semantics/core";
import { CodePosition } from "./CodePosition";
import { CodeTextEdit } from "./CodeTextEdit";

export class CodeFormatting$Answer { declare edits: CodeTextEdit[]; declare reach: CodePosition; constructor(edits: any = null, reach: any = CodePosition.$zero()) {this.edits = edits;this.reach = reach;} equals(o: unknown) { return o instanceof CodeFormatting$Answer && o.constructor === this.constructor && $eq$collections$sameItem(this.edits, o.edits) && $eq$equals(this.reach, o.reach); } with(patch: any): CodeFormatting$Answer { return $eq$withPatch(this, patch); } static $record = true; getHashCode(): number { return $eq$hash$combine(this.edits, this.reach); } static get $hydration() { return { edits: [CodeTextEdit], reach: CodePosition }; } toString() { return $eq$text$record(this, 'Answer', ['Edits', 'Reach']); } }
