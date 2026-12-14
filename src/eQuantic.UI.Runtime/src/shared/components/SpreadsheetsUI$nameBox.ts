import { NameBox } from "./NameBox";
import { SheetController } from "./SheetController";

export function SpreadsheetsUI$nameBox(controller: SheetController) {
    return new NameBox(controller);
}

