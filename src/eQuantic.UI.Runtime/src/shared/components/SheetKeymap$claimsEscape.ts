import { SheetController } from "./SheetController";

export function SheetKeymap$claimsEscape(sheet: SheetController) {
    return sheet.editing || sheet.addingRanges;
}

