import { equals as $eq$equals } from "../../utils/equals";
import { hashCombine as $eq$hash$combine } from "../../utils/hash";
import { recordText as $eq$text$record } from "../../utils/plain-text";
import { withPatch as $eq$withPatch } from "../../utils/with-patch";
import { CellRef } from "./CellRef";

export class SheetCellInput { declare cell: CellRef; declare input: string; constructor(cell: any = CellRef.$zero(), input: any = null) {this.cell = cell;this.input = input;} equals(o: unknown) { return o instanceof SheetCellInput && o.constructor === this.constructor && $eq$equals(this.cell, o.cell) && $eq$equals(this.input, o.input); } with(patch: any): SheetCellInput { return $eq$withPatch(this, patch); } static $record = true; static $zero(): SheetCellInput { const $self: any = Object.create(SheetCellInput.prototype); $self.cell = CellRef.$zero(); $self.input = null; return $self; } getHashCode(): number { return $eq$hash$combine(this.cell, this.input); } static get $hydration() { return { cell: CellRef }; } toString() { return $eq$text$record(this, 'SheetCellInput', ['Cell', 'Input']); } }
