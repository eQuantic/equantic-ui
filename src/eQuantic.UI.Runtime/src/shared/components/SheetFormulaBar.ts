import { $KeyboardConventionValue, $PointerPhaseValue, Point, Rect, TextReading } from "../runtime-exports";
import { CodeGrid } from "./CodeGrid";
import { FocusNode } from "./FocusNode";
import { SheetController } from "./SheetController";
import { SheetKeymap$handle } from "./SheetKeymap$handle";
import { SheetKeymap$isModifierKey } from "./SheetKeymap$isModifierKey";
import { boundDelegate as $eq$delegates$bound, combineDelegate as $eq$delegates$combine } from "../../utils/delegates";

export class SheetFormulaBar {
    constructor(sheet: SheetController) {
        this._sheet = null!;
        this._pressed = false;
        this.grid = CodeGrid.default;
        this.focusNode = new FocusNode();
        this._sheet = sheet;
        this.focusNode.changed = $eq$delegates$combine(this.focusNode.changed, $eq$delegates$bound(this, this.keyboardMoved));
    }

    _sheet!: SheetController;
    _pressed!: boolean;
    grid!: CodeGrid;
    focusNode!: FocusNode;

    get holdsTheCaret(): boolean {
        return this._sheet.editing && this._sheet.entryView === 'formulaBar';
    }

    get carets(): Rect[] {
        if (!this.holdsTheCaret) return [];
        this._sheet.useView();
        return this._sheet.entry.carets;
    }

    get revealVersion(): number {
        return this._sheet.entry.revealVersion;
    }

    get reading(): TextReading {
        return this._sheet.editing ? this._sheet.entry.reading : new TextReading(this._sheet.document.entered(this._sheet.activeCell), 0, 0);
    }

    take(keepPoint: boolean = false) {
        if (!this._sheet.editing) this._sheet.beginEdit(this._sheet.document.entered(this._sheet.activeCell), 'edit');
        if (!keepPoint || this._sheet.editMode !== 'point') this._sheet.enterEditMode();
        this._sheet.holdEntryIn('formulaBar');
    }

    handleKey(key: string, modifiers: number, convention: $KeyboardConventionValue, clipboard: any, _unmodified: string | null = null) {
        if (!this._sheet.editing && (key === 'Tab' || key === 'Escape')) return false;
        if (SheetKeymap$isModifierKey(key)) return false;
        this.take(true);
        let claimed = SheetKeymap$handle(this._sheet, key, modifiers, convention, clipboard);
        if (!this._sheet.editing) this._sheet.focusNode.requestFocus();
        return claimed;
    }

    claimsEscape(_convention: $KeyboardConventionValue) {
        return this._sheet.editing;
    }

    handleText(text: string) {
        if (text.length === 0) return false;
        this.take();
        return this._sheet.entry.handleText(text);
    }

    setComposition(text: string) {
        if (!this._sheet.editing && text.length === 0) return false;
        this.take();
        return this._sheet.entry.setComposition(text);
    }

    copyText() {
        return this._sheet.editing ? this._sheet.copyText() : '';
    }

    cut() {
        return this._sheet.editing ? this._sheet.cut() : '';
    }

    paste(text: string) {
        if (text.length === 0) return false;
        this.take();
        return this._sheet.paste(text);
    }

    handlePointer(phase: $PointerPhaseValue, position: Point, modifiers: number, clicks: number) {
        {
            const $s = phase;
            if ($s === 'down') {
                this.take();
                this._pressed = true;
                this._sheet.entry.handlePointer(phase, position, modifiers, clicks);
                return true;
            } else if (((($s === 'move' || $s === 'up') || $s === 'cancel') && (this._pressed))) {
                if (phase !== 'move') this._pressed = false;
                if (!this.holdsTheCaret) return false;
                this._sheet.useView();
                return this._sheet.entry.handlePointer(phase, position, modifiers, clicks);
            } else {
                return false;
            }
        }
    }

    keyboardMoved() {
        if (this.focusNode.hasFocus || !this.holdsTheCaret) return;
        this._sheet.entry.keyboardLeft();
    }

    cursorAt(_position: Point) {
        return 'text';
    }

    toString(): string {
        return 'eQuantic.UI.Sheet.SheetFormulaBar';
    }
}

