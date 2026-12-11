import { SheetController } from "../runtime-exports";

export function SheetKeymap$claimsEscape(sheet: SheetController) {
    return sheet.editing || sheet.addingRanges;
}

