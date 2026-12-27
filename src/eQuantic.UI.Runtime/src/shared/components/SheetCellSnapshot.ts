import { CellRef } from "./CellRef";
import { SheetValue } from "./SheetValue";
import { equals as $eq$equals } from "../../utils/equals";
import { hashCombine as $eq$hash$combine } from "../../utils/hash";
import { recordText as $eq$text$record } from "../../utils/plain-text";
import { withPatch as $eq$withPatch } from "../../utils/with-patch";

export class SheetCellSnapshot { declare cell: CellRef; declare input: string; declare value: SheetValue; constructor(cell: any = CellRef.$zero(), input: any = null, value: any = SheetValue.$zero()) {this.cell = cell;this.input = input;this.value = value;} equals(o: unknown) { return o instanceof SheetCellSnapshot && o.constructor === this.constructor && $eq$equals(this.cell, o.cell) && $eq$equals(this.input, o.input) && $eq$equals(this.value, o.value); } with(patch: any): SheetCellSnapshot { return $eq$withPatch(this, patch); } static $record = true; static $zero(): SheetCellSnapshot { const $self: any = Object.create(SheetCellSnapshot.prototype); $self.cell = CellRef.$zero(); $self.input = null; $self.value = SheetValue.$zero(); return $self; } getHashCode(): number { return $eq$hash$combine(this.cell, this.input, this.value); } static get $hydration() { return { cell: CellRef, value: SheetValue }; } toString() { return $eq$text$record(this, 'SheetCellSnapshot', ['Cell', 'Input', 'Value']); } }
