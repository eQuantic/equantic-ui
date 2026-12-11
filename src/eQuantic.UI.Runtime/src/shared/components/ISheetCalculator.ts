import { CellRef, SheetCellInput, SheetDocument, SheetEntryReading, SheetRange, SheetShift, SheetValue } from "../runtime-exports";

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
