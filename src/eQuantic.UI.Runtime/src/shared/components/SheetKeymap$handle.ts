import { $KeyboardConventionValue } from "../runtime-exports";
import { SheetController } from "./SheetController";
import { SheetKeymap$handleAtRest } from "./SheetKeymap$handleAtRest";
import { SheetKeymap$handleEntry } from "./SheetKeymap$handleEntry";
import { SheetKeymap$isDateOrTime } from "./SheetKeymap$isDateOrTime";
import { SheetKeymap$isModifierKey } from "./SheetKeymap$isModifierKey";
import { toLower as $eq$text$toLower } from "../../utils/casing";

export function SheetKeymap$handle(sheet: SheetController, key: string, modifiers: number, convention: $KeyboardConventionValue, clipboard: any = null) {
    if (SheetKeymap$isModifierKey(key)) return false;
    if (key !== 'Tab' && key !== 'Escape') sheet.tabReleased = false;
    let command = (modifiers & 4) !== 0;
    let shift = (modifiers & 1) !== 0;
    if (command && !(clipboard == null) && key.length === 1 && (modifiers & 2) === 0) {
        {
            let copied: any; let cut: any;
            switch ($eq$text$toLower(key[0], true)) {
                case 'c':
                    if ((($0) => (($0 != null && $0.length > 0) && (copied = $0, true)))(sheet.copyText())) clipboard.write(copied);
                    return true;
                case 'x':
                    if ((($0) => !((($0 != null && $0.length > 0) && (cut = $0, true))))(sheet.copyText())) return true;
                    clipboard.write(cut);
                    sheet.cut();
                    return true;
                case 'v':
                    sheet.pasteFromAsync(clipboard);
                    return true;
            }
        }
    }
    let time: any; 
    if (SheetKeymap$isDateOrTime(key, modifiers, convention, { get v() { return time; }, set v($v) { time = $v; } })) {
        sheet.typeNow(time);
        return true;
    }
    return sheet.editing ? SheetKeymap$handleEntry(sheet, key, modifiers, convention) : SheetKeymap$handleAtRest(sheet, key, modifiers, convention, command, shift);
}

