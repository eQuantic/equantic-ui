import { SheetController } from "./SheetController";
import { StatusBar } from "./StatusBar";

export function SpreadsheetsUI$statusBar(controller: SheetController, key: string | null = null) {
    return new StatusBar(controller, { key: key });
}

