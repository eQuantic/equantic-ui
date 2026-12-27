import { SizeValue } from "../runtime-exports";
import { SheetController } from "./SheetController";
import { Spreadsheet } from "./Spreadsheet";

export function SpreadsheetsUI$spreadsheet(controller: SheetController, width: SizeValue = SizeValue.$zero(), height: SizeValue = SizeValue.$zero(), overscan: number = 3, key: string | null = null) {
    return new Spreadsheet(controller, { width: width, height: height, overscan: overscan, key: key });
}

