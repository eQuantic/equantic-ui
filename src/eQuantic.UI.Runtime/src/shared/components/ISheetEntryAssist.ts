import { CellRef } from "./CellRef";
import { CodeRange } from "./CodeRange";
import { SheetReferenceMark } from "./SheetReferenceMark";

export interface ISheetEntryAssist {
    readonly language: any;
    readonly completion: any;
    readonly signatures: any;
    references(text: string, cell: CellRef): SheetReferenceMark[];
    referenceSlot(text: string, offset: number): CodeRange | null;
    cycleAnchor(text: string, offset: number): [string, number];
}

export const ISheetEntryAssist = undefined;
