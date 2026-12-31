import { $eq } from "../runtime-exports";
import { CodeTextEdit } from "./CodeTextEdit";

export class CodeDocumentEdit { declare edits: CodeTextEdit[]; declare document: string | null; constructor(edits: any = null) {this.edits = edits;this.document = null;} equals(o: unknown) { return o instanceof CodeDocumentEdit && o.constructor === this.constructor && $eq.collections.sameItem(this.edits, o.edits) && $eq.equals(this.document, o.document); } with(patch: any): CodeDocumentEdit { return $eq.withPatch(this, patch); } static $record = true; getHashCode(): number { return $eq.hash.combine(this.edits, this.document); } static get $hydration() { return { edits: [CodeTextEdit] }; } toString() { return $eq.text.record(this, 'CodeDocumentEdit', [['Edits', $eq.text.collection], 'Document']); } }
