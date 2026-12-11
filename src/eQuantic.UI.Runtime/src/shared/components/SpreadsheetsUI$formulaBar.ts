import { FormulaBar } from "./FormulaBar";
import { SheetController } from "./SheetController";

export function SpreadsheetsUI$formulaBar(controller: SheetController) {
    return new FormulaBar(controller);
}

