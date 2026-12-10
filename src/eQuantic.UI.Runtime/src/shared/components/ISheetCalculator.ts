import { CellRef, SheetDocument, SheetValue } from "../runtime-exports";

export interface ISheetCalculator {
    claims(input: string): boolean;
    evaluate(cell: CellRef, input: string, document: SheetDocument): SheetValue;
    dependents(cell: CellRef): CellRef[];
}

export const ISheetCalculator = undefined;
