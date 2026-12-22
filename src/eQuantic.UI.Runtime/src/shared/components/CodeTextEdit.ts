import { $eq } from "../runtime-exports";
import { CodeDocument } from "./CodeDocument";
import { CodePosition } from "./CodePosition";
import { CodeRange } from "./CodeRange";

export class CodeTextEdit { declare range: CodeRange; declare text: string; constructor(range: any = CodeRange.$zero(), text: any = null) {this.range = range;this.text = text;} equals(o: unknown) { return o instanceof CodeTextEdit && o.constructor === this.constructor && $eq.equals(this.range, o.range) && $eq.equals(this.text, o.text); } with(patch: any): CodeTextEdit { return $eq.withPatch(this, patch); } static $record = true; static $zero(): CodeTextEdit { const $self: any = Object.create(CodeTextEdit.prototype); $self.range = CodeRange.$zero(); $self.text = null; return $self; } getHashCode(): number { return $eq.hash.combine(this.range, this.text); } static get $hydration() { return { range: CodeRange }; } static inOrder(edits: CodeTextEdit[], document: CodeDocument) {let order: number[] = [];for (let i = 0; i < $eq.collections.count(edits); i = i + 1 | 0) $eq.collections.listAdd(order, i);$eq.collections.listSortBy(order, (a: number, b: number) => {
        let start = $eq.collections.item(edits, a).range.start.compareTo($eq.collections.item(edits, b).range.start);
        if (start !== 0) return start;
        let end = $eq.collections.item(edits, a).range.end.compareTo($eq.collections.item(edits, b).range.end);
        return end !== 0 ? end : Math.sign(a - b);
    }, 'System.Comparison`1[System.Int32]');let ordered: CodeTextEdit[] = [];for (const index of $eq.collections.listWalk(order)) {let range = $eq.collections.item(edits, index).range;if (!$eq.equals(document.clamp(range.start), range.start) || !$eq.equals(document.clamp(range.end), range.end)) return null;if (ordered.length > 0 && CodePosition.opLessThan(range.start, ordered[ordered.length - 1].range.end)) return null;$eq.collections.listAdd(ordered, $eq.collections.item(edits, index));}return ordered;} toString() { return $eq.text.record(this, 'CodeTextEdit', ['Range', 'Text']); } }
