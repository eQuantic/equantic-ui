import { equals as $eq$equals } from "../../utils/equals";
import { hashCombine as $eq$hash$combine } from "../../utils/hash";
import { recordText as $eq$text$record } from "../../utils/plain-text";
import { withPatch as $eq$withPatch } from "../../utils/with-patch";

export class CodeGoToLine { declare line: number; declare column: number | null; declare columnStarted: boolean; declare columns: number; constructor(line: any = 0, column: any = null, columnStarted: any = false, columns: any = 0) {this.line = line;this.column = column;this.columnStarted = columnStarted;this.columns = columns;} equals(o: unknown) { return o instanceof CodeGoToLine && o.constructor === this.constructor && $eq$equals(this.line, o.line) && $eq$equals(this.column, o.column) && $eq$equals(this.columnStarted, o.columnStarted) && $eq$equals(this.columns, o.columns); } with(patch: any): CodeGoToLine { return $eq$withPatch(this, patch); } static $record = true; getHashCode(): number { return $eq$hash$combine(this.line, this.column, this.columnStarted, this.columns); } toString() { return $eq$text$record(this, 'CodeGoToLine', [['Line', 'int32'], ['Column', 'int32'], 'ColumnStarted', ['Columns', 'int32']]); } }
