import { CellRef } from "./CellRef";
import { SheetCellInput } from "./SheetCellInput";
import { SheetDocument } from "./SheetDocument";
import { SheetEntryReading } from "./SheetEntryReading";
import { SheetRange } from "./SheetRange";
import { SheetShift } from "./SheetShift";
import { SheetValue } from "./SheetValue";

export interface ISheetCalculator {
    holder: SheetDocument | null;
    claims(input: string): boolean;
    bind(cell: CellRef, input: string): void;
    evaluate(cell: CellRef, document: SheetDocument): SheetValue;
    dependents(changed: CellRef[]): CellRef[];
    readonly circular: CellRef[];
    shift(shift: SheetShift): SheetCellInput[];
    relocate(input: string, from: CellRef, to: CellRef): string;
    move(source: SheetRange, to: CellRef): SheetCellInput[];
    store(typed: string): SheetEntryReading;
    display(input: string): string;
    readonly assist: any;
}

export const ISheetCalculator = undefined;
