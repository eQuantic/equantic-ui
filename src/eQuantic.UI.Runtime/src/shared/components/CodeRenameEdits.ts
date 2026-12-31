import { CodeDocumentEdit } from "./CodeDocumentEdit";
import { CodeTextEdit } from "./CodeTextEdit";
import { sameItem as $eq$collections$sameItem } from "../../utils/collections";
import { equals as $eq$equals } from "../../utils/equals";
import { hashCombine as $eq$hash$combine } from "../../utils/hash";
import { held as $eq$held } from "../../utils/marks";
import { collectionText as $eq$text$collection, recordText as $eq$text$record } from "../../utils/plain-text";
import { withPatch as $eq$withPatch } from "../../utils/with-patch";

export class CodeRenameEdits { declare documents: CodeDocumentEdit[]; declare refusal: string | null; constructor(documents: any = null) {this.documents = documents;this.refusal = null;} equals(o: unknown) { return o instanceof CodeRenameEdits && o.constructor === this.constructor && $eq$collections$sameItem(this.documents, o.documents) && $eq$equals(this.refusal, o.refusal); } with(patch: any): CodeRenameEdits { return $eq$withPatch(this, patch); } static $record = true; getHashCode(): number { return $eq$hash$combine(this.documents, this.refusal); } static get $hydration() { return { documents: [CodeDocumentEdit] }; } static here(edits: CodeTextEdit[]) {return new CodeRenameEdits($eq$held([new CodeDocumentEdit(edits)], '<>z__ReadOnlySingleElementList`1[eQuantic.UI.Code.CodeDocumentEdit]'));} static refused(reason: string) {let $n0: CodeRenameEdits; return ($n0 = new CodeRenameEdits($eq$held([], 'eQuantic.UI.Code.CodeDocumentEdit[]')), $n0.refusal = reason, $n0);} toString() { return $eq$text$record(this, 'CodeRenameEdits', [['Documents', $eq$text$collection], 'Refusal']); } }
