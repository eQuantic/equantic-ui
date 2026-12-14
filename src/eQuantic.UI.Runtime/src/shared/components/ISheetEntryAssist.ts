import { CodePosition } from "./CodePosition";
import { CodeRange } from "./CodeRange";
import { SheetReferenceMark } from "./SheetReferenceMark";

export interface ISheetEntryAssist {
    readonly completion: any;
    readonly signatures: any;
    references(text: string): SheetReferenceMark[];
    referenceSlot(text: string, caret: CodePosition): CodeRange | null;
    callStart(text: string, caret: CodePosition): CodePosition | null;
    cycleAnchor(text: string, selection: CodeRange): [string, CodeRange];
}

export const ISheetEntryAssist = undefined;
