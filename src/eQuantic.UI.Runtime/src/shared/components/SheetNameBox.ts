import { $KeyboardConventionValue, $PointerPhaseValue, Point, Rect, TextReading } from "../runtime-exports";
import { CodeDocument } from "./CodeDocument";
import { CodeEditorController } from "./CodeEditorController";
import { CodeGrid } from "./CodeGrid";
import { CodePosition } from "./CodePosition";
import { CodeRange } from "./CodeRange";
import { FocusNode } from "./FocusNode";
import { SheetController } from "./SheetController";
import { SheetEntryLanguage } from "./SheetEntryLanguage";
import { boundDelegate as $eq$delegates$bound, combineDelegate as $eq$delegates$combine } from "../../utils/delegates";

export class SheetNameBox {
    constructor(sheet: SheetController) {
        this._sheet = null!;
        this._box = (() => { let $n0: CodeEditorController; return ($n0 = new CodeEditorController('', new SheetEntryLanguage()), $n0.singleLine = true, $n0); })();
        this._placed = 0;
        this._focusingPress = false;
        this._justFocused = false;
        this.typing = false;
        this.invalid = false;
        this._sheet = sheet;
        this.focusNode.changed = $eq$delegates$combine(this.focusNode.changed, $eq$delegates$bound(this, this.keyboardMoved));
    }

    _sheet!: SheetController;
    _box!: CodeEditorController;
    _placed!: number;
    _focusingPress!: boolean;
    _justFocused!: boolean;
    typing!: boolean;
    invalid!: boolean;

    get grid(): CodeGrid {
        return this._box.grid;
    }

    set grid(value: CodeGrid) {
        this._box.grid = value;
    }

    get entry(): CodeEditorController {
        return this._box;
    }

    get isPlaced(): boolean {
        return this._placed > 0;
    }

    get carets(): Rect[] {
        return this.typing ? this._box.carets : [];
    }

    get revealVersion(): number {
        return this._box.revealVersion;
    }

    get focusNode(): FocusNode {
        return this._box.focusNode;
    }

    get reading(): TextReading {
        return this.typing ? this._box.reading : new TextReading(this._sheet.activeCell.toA1(), 0, 0);
    }

    placed() {
        return (($old) => (this._placed = $old + 1 | 0, $old))(this._placed);
    }

    removed() {
        return this._placed = Math.max(0, this._placed - 1 | 0);
    }

    handleKey(key: string, modifiers: number, convention: $KeyboardConventionValue, clipboard: any, unmodified: string | null = null) {
        if (!this.typing) return false;
        this._justFocused = false;
        switch (key) {
            case 'Enter':
                if (this._sheet.goTo(this._box.document.text)) {
                    this.invalid = false;
                    this.typing = false;
                } else this.invalid = true;
                return true;
            case 'Escape':
                this.invalid = false;
                this.typing = false;
                this._sheet.focusNode.requestFocus();
                return true;
            case 'Tab':
                return false;
        }
        let claimed = this._box.handleKey(key, modifiers, convention, clipboard, unmodified);
        if (claimed) this.invalid = false;
        return claimed;
    }

    claimsEscape(_convention: $KeyboardConventionValue) {
        return this.typing;
    }

    handleText(text: string) {
        if (!this.typing || text.length === 0) return false;
        this._justFocused = false;
        this.invalid = false;
        return this._box.handleText(text);
    }

    setComposition(text: string) {
        return this.typing && this._box.setComposition(text);
    }

    copyText() {
        return this.typing ? this._box.document.textIn(this._box.selection) : '';
    }

    cut() {
        return this.typing && !this._box.selection.isEmpty ? this._box.cut() : '';
    }

    paste(text: string) {
        return this.typing && this._box.paste(text);
    }

    handlePointer(phase: $PointerPhaseValue, position: Point, modifiers: number, clicks: number) {
        if (!this.typing) return false;
        if (phase === 'down' && this._justFocused) {
            this._justFocused = false;
            this._focusingPress = true;
            return true;
        }
        if (this._focusingPress) {
            if ((phase === 'up' || phase === 'cancel')) this._focusingPress = false;
            return phase !== 'hover';
        }
        return this._box.handlePointer(phase, position, modifiers, clicks);
    }

    keyboardMoved() {
        let focused = this.focusNode.hasFocus;
        if (focused === this.typing) return;
        this.typing = focused;
        this.invalid = false;
        if (!focused) return;
        this._box.document = CodeDocument.fromText(this._sheet.activeCell.toA1());
        this._box.selection = new CodeRange(CodePosition.start, this._box.document.end);
        this.invalid = false;
        this._justFocused = true;
    }

    cursorAt(_position: Point) {
        return 'text';
    }

    toString(): string {
        return 'eQuantic.UI.Sheet.SheetNameBox';
    }
}

