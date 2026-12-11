import { SizeValue } from "../runtime-exports";
import { SheetController } from "./SheetController";
import { Spreadsheet } from "./Spreadsheet";

export function SpreadsheetsUI$spreadsheet(controller: SheetController, width?: SizeValue, height?: SizeValue, overscan: number = 3) {
    return new Spreadsheet(controller, { width: width, height: height, overscan: overscan });
}

