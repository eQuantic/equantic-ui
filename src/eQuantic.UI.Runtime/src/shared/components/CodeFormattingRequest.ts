import { CodeDocument } from "./CodeDocument";
import { CodeRange } from "./CodeRange";
import { sameItem as $eq$collections$sameItem } from "../../utils/collections";
import { equals as $eq$equals } from "../../utils/equals";
import { hashCombine as $eq$hash$combine } from "../../utils/hash";
import { recordText as $eq$text$record } from "../../utils/plain-text";
import { withPatch as $eq$withPatch } from "../../utils/with-patch";

export class CodeFormattingRequest { declare document: CodeDocument; declare range: CodeRange | null; declare indentWidth: number; declare insertSpaces: boolean; constructor(document: any = null, range: any = null, indentWidth: any = 0, insertSpaces: any = false) {this.document = document;this.range = range;this.indentWidth = indentWidth;this.insertSpaces = insertSpaces;} equals(o: unknown) { return o instanceof CodeFormattingRequest && o.constructor === this.constructor && $eq$collections$sameItem(this.document, o.document) && $eq$equals(this.range, o.range) && $eq$equals(this.indentWidth, o.indentWidth) && $eq$equals(this.insertSpaces, o.insertSpaces); } with(patch: any): CodeFormattingRequest { return $eq$withPatch(this, patch); } static $record = true; getHashCode(): number { return $eq$hash$combine(this.document, this.range, this.indentWidth, this.insertSpaces); } static get $hydration() { return { range: CodeRange }; } toString() { return $eq$text$record(this, 'CodeFormattingRequest', ['Document', 'Range', ['IndentWidth', 'int32'], 'InsertSpaces']); } }
