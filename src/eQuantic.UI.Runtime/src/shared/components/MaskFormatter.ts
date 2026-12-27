import { $InsertKeyModeValue, $TextCommandValue, TextEdit, TextEditingValue } from "../runtime-exports";
import { dateTimeFormatInfo as $eq$text$dateTimeFormat, numberFormatInfo as $eq$text$numberFormat } from "../../utils/format-culture";
import { MaskEditor } from "./MaskEditor";
import { MaskedText } from "./MaskedText";
import { MaskEngine } from "./MaskEngine";
import { MaskHistory } from "./MaskHistory";

export class MaskFormatter {
    constructor(mask: string, asciiOnly: boolean = false, insertKeyMode: $InsertKeyModeValue = 'default') {
        this._history = new MaskHistory();
        this._overwriteToggled = false;
        this._literals = null;
        this._literalsSymbols = null;
        this.mask = null!;
        this.asciiOnly = false;
        this.insertKeyMode = 'default';
        this.mask = mask;
        this.asciiOnly = asciiOnly;
        this.insertKeyMode = insertKeyMode;
        this.newEngine();
    }

    _history!: MaskHistory;
    _overwriteToggled!: boolean;
    _literals!: MaskEngine | null;
    _literalsSymbols!: string | null;
    mask!: string;
    asciiOnly!: boolean;
    insertKeyMode!: $InsertKeyModeValue;

    get isOverwriteMode(): boolean {
        return this.insertKeyMode === 'overwrite' || this.insertKeyMode === 'default' && this._overwriteToggled;
    }

    get prose(): boolean {
        return false;
    }

    get overwriting(): boolean {
        return this.isOverwriteMode;
    }

    read(text: string) {
        let editor = new MaskEditor(this.newEngine());
        editor.setText(text);
        return MaskFormatter.values(editor.engine);
    }

    fit(value: string) {
        return this.read(value).text;
    }

    isLiteral(_text: string, index: number) {
        let symbols = MaskFormatter.symbols();
        if (this._literals == null || this._literalsSymbols !== symbols) {
            this._literals = this.newEngine();
            this._literalsSymbols = symbols;
        }
        return this._literals.isLiteralPosition(index);
    }

    static symbols() {
        let number = $eq$text$numberFormat(false);
        let date = $eq$text$dateTimeFormat(false);
        return number.numberDecimalSeparator + '\n' + number.numberGroupSeparator + '\n' + date.timeSeparator + '\n' + date.dateSeparator + '\n' + number.currencySymbol;
    }

    format(current: TextEditingValue, edit: TextEdit) {
        this._history.meet(current);
        if (edit.kind === 'typed' && edit.text.length === 0 && edit.start === edit.end) {
            this._history.record(current, current, edit.kind);
            return current;
        }
        let editor = new MaskEditor(this.load(current.text));
        {
            const $s = edit.kind;
            if (($s === 'typed' && (edit.text.length > 0))) {
                MaskFormatter.select(editor, edit.start, edit.end - edit.start | 0);
                for (const ch of edit.text.split('')) editor.type(ch, this.isOverwriteMode);
            } else if ($s === 'typed' || $s === 'pasted') {
                MaskFormatter.select(editor, edit.start, edit.end - edit.start | 0);
                editor.paste(edit.text);
            } else if ($s === 'deletedBackward') {
                MaskFormatter.selectDeleted(editor, current, edit, false);
                editor.delete(false);
            } else {
                MaskFormatter.selectDeleted(editor, current, edit, true);
                editor.delete(true);
            }
        }
        let text = MaskFormatter.drawn(editor.engine);
        let start = Math.min(editor.selectionStart, text.length);
        let end = Math.min(editor.selectionStart + editor.selectionLength | 0, text.length);
        let answer = text === current.text && start === current.selectionStart && end === current.selectionEnd ? current : new TextEditingValue(text, start, end);
        this._history.record(current, answer, edit.kind);
        return answer;
    }

    command(current: TextEditingValue, command: $TextCommandValue) {
        switch (command) {
            case 'undo':
                return this._history.undo(current) ?? current;
            case 'redo':
                return this._history.redo(current) ?? current;
            case 'toggleOverwrite':
                if (this.insertKeyMode === 'default') this._overwriteToggled = !this._overwriteToggled;
                this._history.break();
                return current;
            default:
                return null;
        }
    }

    static selectDeleted(editor: MaskEditor, current: TextEditingValue, edit: TextEdit, forward: boolean) {
        let length = edit.end - edit.start | 0;
        let atCaret = length === 0 || length === 1 && current.selectionStart === current.selectionEnd;
        if (!atCaret) MaskFormatter.select(editor, edit.start, length); else MaskFormatter.select(editor, length === 1 && !forward ? edit.end : edit.start, 0);
    }

    static select(editor: MaskEditor, start: number, length: number) {
        editor.selectionStart = start;
        editor.selectionLength = length;
    }

    load(text: string) {
        let engine = this.newEngine();
        for (let position = 0; position < text.length && position < engine.length; position = position + 1 | 0) {
            if (engine.isEditPosition(position)) engine.replace(text[position], position, { v: undefined! as any }, { v: undefined! as any });
        }
        return engine;
    }

    static drawn(engine: MaskEngine) {
        let last = engine.lastAssignedPosition;
        return last === -1 ? '' : engine.toStringRange(true, false, true, 0, last + 1 | 0);
    }

    static values(engine: MaskEngine) {
        return new MaskedText(engine.toStringWith(false, false), MaskFormatter.drawn(engine), engine.maskCompleted, engine.maskFull);
    }

    newEngine() {
        return new MaskEngine(this.mask, undefined, undefined, undefined, this.asciiOnly);
    }

    toString(): string {
        return 'eQuantic.UI.Masking.MaskFormatter';
    }
}

