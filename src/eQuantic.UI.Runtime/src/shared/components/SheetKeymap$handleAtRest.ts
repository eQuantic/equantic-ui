import { $KeyboardConventionValue, $SheetMotionValue } from "../runtime-exports";
import { SheetController } from "./SheetController";
import { SheetKeymap$isGoTo } from "./SheetKeymap$isGoTo";

export function SheetKeymap$handleAtRest(sheet: SheetController, key: string, modifiers: number, convention: $KeyboardConventionValue, command: boolean, shift: boolean) {
    if (SheetKeymap$isGoTo(key, modifiers, convention)) {
        if (!sheet.nameBox.isPlaced) return false;
        sheet.nameBox.focusNode.requestFocus();
        return true;
    }
    let control = convention === 'apple' ? 8 : 4;
    if (modifiers === control) {
        {
            const $s = key;
            if (($s === ' ' || $s === 'Space')) {
                sheet.selectActiveColumns();
                return true;
            } else if ($s === 'Backspace') {
                sheet.showActiveCell();
                return true;
            } else if ($s === '.') {
                sheet.nextCorner();
                return true;
            }
        }
    }
    let motion: $SheetMotionValue = command ? 'dataEdge' : 'cell';
    {
        const $s = key;
        if ((($s === ' ' || $s === 'Space') && (modifiers === 1))) {
            sheet.selectActiveRows();
            return true;
        } else if (($s === 'PageUp' && ((modifiers & 2) !== 0 && !command))) {
            return sheet.movePageAcross(-1, shift);
        } else if (($s === 'PageDown' && ((modifiers & 2) !== 0 && !command))) {
            return sheet.movePageAcross(1, shift);
        } else if ($s === 'F2') {
            sheet.beginEdit(sheet.document.entered(sheet.activeCell), 'edit');
            return true;
        } else if ($s === 'ArrowUp') {
            sheet.move(-1, 0, motion, shift);
            return true;
        } else if ($s === 'ArrowDown') {
            sheet.move(1, 0, motion, shift);
            return true;
        } else if ($s === 'ArrowLeft') {
            sheet.move(0, -1, motion, shift);
            return true;
        } else if ($s === 'ArrowRight') {
            sheet.move(0, 1, motion, shift);
            return true;
        } else if ($s === 'Tab') {
            if (sheet.tabReleased) return false;
            sheet.step(0, shift ? -1 : 1);
            return true;
        } else if ($s === 'Enter') {
            sheet.step(shift ? -1 : 1, 0);
            return true;
        } else if ($s === 'Home') {
            sheet.move(0, -1, command ? 'sheetBoundary' : 'rowBoundary', shift);
            return true;
        } else if ($s === 'End') {
            sheet.move(0, 1, command ? 'sheetBoundary' : 'rowBoundary', shift);
            return true;
        } else if (($s === 'PageUp' && (!command))) {
            return sheet.movePage(-1, shift);
        } else if (($s === 'PageDown' && (!command))) {
            return sheet.movePage(1, shift);
        } else if (($s === 'Backspace' && (modifiers === 0))) {
            sheet.beginEdit('', 'enter');
            return true;
        } else if ($s === 'Delete') {
            sheet.clearSelection();
            return true;
        } else if ($s === 'Escape') {
            if (sheet.addingRanges) {
                sheet.addingRanges = false;
                return true;
            }
            sheet.endCopy();
            sheet.tabReleased = true;
            return false;
        } else if (($s === 'F8' && (modifiers === 1))) {
            sheet.addingRanges = !sheet.addingRanges;
            return true;
        }
    }
    if (command && key.length === 1) {
        switch (key) {
            case 'a':
            case 'A':
                sheet.selectRegionThenSheet();
                return true;
            case 'z':
            case 'Z':
                if (shift) sheet.redo(); else sheet.undo();
                return true;
            case 'y':
            case 'Y':
                sheet.redo();
                return true;
            case 'd':
            case 'D':
                sheet.fillDown();
                return true;
            case 'r':
            case 'R':
                sheet.fillRight();
                return true;
        }
    }
    return false;
}

