import { CodeEdit } from "./CodeEdit";
import { CodeRange } from "./CodeRange";
import { sameItem as $eq$collections$sameItem } from "../../utils/collections";
import { hashCombine as $eq$hash$combine } from "../../utils/hash";
import { collectionText as $eq$text$collection, recordText as $eq$text$record } from "../../utils/plain-text";
import { withPatch as $eq$withPatch } from "../../utils/with-patch";

export class CodeStep { declare edits: CodeEdit[]; declare before: CodeRange[]; declare after: CodeRange[]; constructor(edits: any = null, before: any = null, after: any = null) {this.edits = edits;this.before = before;this.after = after;} equals(o: unknown) { return o instanceof CodeStep && o.constructor === this.constructor && $eq$collections$sameItem(this.edits, o.edits) && $eq$collections$sameItem(this.before, o.before) && $eq$collections$sameItem(this.after, o.after); } with(patch: any): CodeStep { return $eq$withPatch(this, patch); } static $record = true; getHashCode(): number { return $eq$hash$combine(this.edits, this.before, this.after); } static get $hydration() { return { edits: [CodeEdit], before: [CodeRange], after: [CodeRange] }; } toString() { return $eq$text$record(this, 'CodeStep', [['Edits', $eq$text$collection], ['Before', $eq$text$collection], ['After', $eq$text$collection]]); } }
