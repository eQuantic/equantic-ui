import { $eq, ColorToken, Row, Text, TextRun, TypeStyle, VisualNode } from "../runtime-exports";

export class CodeLineText {
    constructor(row: Row, ink: ColorToken, style: TypeStyle) {
        this._row = null!;
        this._ink = undefined!;
        this._style = undefined!;
        this._runs = [];
        this._text = '';
        this._run = '';
        this._color = undefined!;
        this._drawn = undefined!;
        this._row = row;
        this._ink = ink;
        this._style = style;
        this._color = ink;
        this._drawn = style;
    }

    _row!: Row;
    _ink!: ColorToken;
    _style!: TypeStyle;
    _runs!: TextRun[];
    _text!: string;
    _run!: string;
    _color!: ColorToken;
    _drawn!: TypeStyle;

    write(text: string, color: ColorToken, style: TypeStyle) {
        if (text.length === 0) return;
        if (CodeLineText.turnsTheOrder(text)) {
            this.place(CodeLineText.textOf(text, color, style));
            return;
        }
        if ((!$eq.text.hasNonWhiteSpace(this._run))) this.take(color, style); else if ((!$eq.equals(color, this._color) || !$eq.equals(style, this._drawn)) && !(!$eq.text.hasNonWhiteSpace(text))) {
            this.endRun();
            this.take(color, style);
        }
        this._run += text;
    }

    place(part: VisualNode) {
        this.end();
        this._row.add(part);
    }

    end() {
        if (this._runs.length === 0) {
            if (this._run.length > 0) this._row.add(CodeLineText.textOf(this._run, this._color, this._drawn));
        } else {
            this.endRun();
            this._row.add(new Text(this._text, 'labelSmall', this._ink, 1, null, false, false, null, 0, false, false, this._runs, null, null, { mono: true, styleOverride: this._style }));
            this._runs = [];
        }
        this._text = '';
        this._run = '';
        this.take(this._ink, this._style);
    }

    static textOf(content: string, color: ColorToken, style: TypeStyle) {
        return new Text(content, 'labelSmall', color, 1, null, false, false, null, 0, false, false, null, null, null, { mono: true, styleOverride: style });
    }

    static turnsTheOrder(text: string) {
        for (const letter of text.split('')) {
            if (letter < '֐') continue;
            if (letter <= '\u08FF') return true;
            if (letter === '\u200F' || letter >= '\u202A' && letter <= '\u202E' || letter >= '\u2066' && letter <= '\u2069') return true;
            if (letter === '\uD802' || letter === '\uD803' || letter === '\uD83A' || letter === '\uD83B') return true;
            if (letter >= 'יִ' && letter <= '﷿' || letter >= 'ﹰ' && letter <= '﻾') return true;
        }
        return false;
    }

    take(color: ColorToken, style: TypeStyle) {
        this._color = color;
        this._drawn = style;
    }

    endRun() {
        if (this._run.length === 0) return;
        $eq.collections.listAdd(this._runs, $eq.withPatch(new TextRun(this._run, $eq.equals(this._color, this._ink) ? null : this._color), { weight: this._drawn.weight === this._style.weight ? null : this._drawn.weight, italic: this._drawn.italic }));
        this._text += this._run;
        this._run = '';
    }

    toString(): string {
        return 'eQuantic.UI.Components.CodeLineText';
    }
}

