import { SheetController } from "./SheetController";
import { StatusBar } from "./StatusBar";

export function SpreadsheetsUI$statusBar(controller: SheetController) {
    return new StatusBar(controller);
}

