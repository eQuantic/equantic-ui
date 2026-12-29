import { SizeValue } from "../runtime-exports";
import { SheetController } from "./SheetController";
import { StatusBar } from "./StatusBar";

export function SpreadsheetsUI$statusBar(controller: SheetController, width: SizeValue | null = null, key: string | null = null) {
    return new StatusBar(controller, width, { key: key });
}

