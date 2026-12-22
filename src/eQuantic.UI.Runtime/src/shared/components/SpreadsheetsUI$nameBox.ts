import { NameBox } from "./NameBox";
import { SheetController } from "./SheetController";

export function SpreadsheetsUI$nameBox(controller: SheetController, key: string | null = null) {
    return new NameBox(controller, { key: key });
}

