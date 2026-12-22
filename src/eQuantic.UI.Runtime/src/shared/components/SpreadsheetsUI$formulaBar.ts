import { FormulaBar } from "./FormulaBar";
import { SheetController } from "./SheetController";

export function SpreadsheetsUI$formulaBar(controller: SheetController, key: string | null = null) {
    return new FormulaBar(controller, { key: key });
}

