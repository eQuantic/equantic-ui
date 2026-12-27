import { $KeyboardConventionValue } from "../runtime-exports";
import { SheetController } from "./SheetController";
import { SheetKeymap$arrow } from "./SheetKeymap$arrow";
import { SheetKeymap$isCycleAnchor } from "./SheetKeymap$isCycleAnchor";
import { SheetKeymap$isUndoChord } from "./SheetKeymap$isUndoChord";
import { SheetKeymap$listCommand } from "./SheetKeymap$listCommand";

export function SheetKeymap$handleEntry(sheet: SheetController, key: string, modifiers: number, convention: $KeyboardConventionValue) {
    let shift = (modifiers & 1) !== 0;
    let plain = (modifiers & (~1 & 0xFF)) === 0;
    let listed: any; 
    if ((($0) => (() => { let $p5127_0: any; return ($0 != null && ($p5127_0 ?? ($p5127_0 = [$0.isOpen]))[0] === true && $0.isDrawn === true); })())(sheet.entry.completion) && modifiers === 0 && (listed = SheetKeymap$listCommand(key)) != null) {
        sheet.entry.execute(listed);
        return true;
    }
    if (SheetKeymap$isCycleAnchor(key, modifiers, convention) && sheet.cycleAnchor()) return true;
    {
        const $s = key;
        if (($s === 'Enter' && (modifiers === 2))) {
            sheet.breakLine();
            return true;
        } else if (($s === 'Enter' && (modifiers === 4))) {
            sheet.fillSelectionWithEntry();
            return true;
        } else if (($s === 'Enter' && (plain))) {
            sheet.commitEdit();
            if (!sheet.editing) sheet.step(shift ? -1 : 1, 0);
            return true;
        } else if (($s === 'Tab' && (plain))) {
            sheet.commitEdit();
            if (!sheet.editing) sheet.step(0, shift ? -1 : 1);
            return true;
        } else if ($s === 'Escape') {
            sheet.cancelEdit();
            return true;
        } else if (($s === 'F2' && (modifiers === 0))) {
            sheet.toggleEditMode();
            return true;
        }
    }
    let [dRow, dCol] = SheetKeymap$arrow(key);
    let pointing = (modifiers & (~(1 | 4) & 0xFF)) === 0;
    if (pointing && (dRow !== 0 || dCol !== 0) && sheet.pointByKey(dRow, dCol, shift, (modifiers & 4) !== 0)) return true;
    if (sheet.editMode === 'enter' && plain && (dRow !== 0 || dCol !== 0)) {
        sheet.commitEdit();
        if (!sheet.editing) sheet.move(dRow, dCol, 'cell', shift);
        return true;
    }
    let claimed = sheet.entryKey(key, modifiers, convention);
    return claimed || SheetKeymap$isUndoChord(key, modifiers);
}

