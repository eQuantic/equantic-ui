import { CellRef, CodeRange, SheetReferenceMark } from "../runtime-exports";

export interface ISheetEntryAssist {
    readonly language: any;
    readonly completion: any;
    readonly signatures: any;
    references(text: string, cell: CellRef): SheetReferenceMark[];
    referenceSlot(text: string, offset: number): CodeRange | null;
    cycleAnchor(text: string, offset: number): [string, number];
    display(input: string): string;
    store(typed: string): string;
}

export const ISheetEntryAssist = undefined;
