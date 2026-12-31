import { $CodeActionKindValue } from "../runtime-exports";
import { CodeDocumentEdit } from "./CodeDocumentEdit";
import { sameItem as $eq$collections$sameItem } from "../../utils/collections";
import { text as $eq$enums$text } from "../../utils/enums";
import { equals as $eq$equals } from "../../utils/equals";
import { hashCombine as $eq$hash$combine } from "../../utils/hash";
import { enumRestorer as $eq$hydrate$enum } from "../../utils/hydrate-scalars";
import { sameKey as $eq$collections$sameKey } from "../../utils/key-equality";
import { held as $eq$held } from "../../utils/marks";
import { collectionText as $eq$text$collection, recordText as $eq$text$record } from "../../utils/plain-text";
import { withPatch as $eq$withPatch } from "../../utils/with-patch";

export class CodeAction { declare title: string; declare kind: $CodeActionKindValue; declare isPreferred: boolean; declare disabledReason: string | null; declare edits: CodeDocumentEdit[]; declare run: (() => void) | null; declare data: any; constructor(title: any = null) {this.title = title;this.kind = 'other';this.isPreferred = false;this.disabledReason = null;this.edits = $eq$held([], 'eQuantic.UI.Code.CodeDocumentEdit[]');this.run = null;this.data = null;} equals(o: unknown) { return o instanceof CodeAction && o.constructor === this.constructor && $eq$equals(this.title, o.title) && $eq$equals(this.kind, o.kind) && $eq$equals(this.isPreferred, o.isPreferred) && $eq$equals(this.disabledReason, o.disabledReason) && $eq$collections$sameItem(this.edits, o.edits) && $eq$equals(this.run, o.run) && $eq$collections$sameKey(this.data, o.data); } with(patch: any): CodeAction { return $eq$withPatch(this, patch); } static $record = true; getHashCode(): number { return $eq$hash$combine(this.title, this.kind, this.isPreferred, this.disabledReason, this.edits, this.run, this.data); } static get $hydration() { return { kind: $eq$hydrate$enum, edits: [CodeDocumentEdit] }; } toString() { return $eq$text$record(this, 'CodeAction', ['Title', ['Kind', ($v: any) => $eq$enums$text($v, { names: ['QuickFix', 'Extract', 'Inline', 'Rewrite', 'Move', 'Surround', 'Source', 'Other'], keys: ['quickFix', 'extract', 'inline', 'rewrite', 'move', 'surround', 'source', 'other'], values: [0, 1, 2, 3, 4, 5, 6, 7], flags: false, digits: 2, unsigned: true })], 'IsPreferred', 'DisabledReason', ['Edits', $eq$text$collection], ['Run', ($v: any) => $v == null ? '' : 'System.Action'], 'Data']); } }
