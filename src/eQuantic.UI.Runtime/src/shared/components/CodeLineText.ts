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
        this._row = row;
        this._ink = ink;
        this._style = style;
        this._color = ink;
    }

    _row!: Row;
    _ink!: ColorToken;
    _style!: TypeStyle;
    _runs!: TextRun[];
    _text!: string;
    _run!: string;
    _color!: ColorToken;

    write(text: string, color: ColorToken) {
        if (text.length === 0) return;
        if ((!$eq.text.hasNonWhiteSpace(this._run))) this._color = color; else if (!$eq.equals(color, this._color) && !(!$eq.text.hasNonWhiteSpace(text))) {
            this.endRun();
            this._color = color;
        }
        this._run += text;
    }

    place(part: VisualNode) {
        this.end();
        this._row.add(part);
    }

    end() {
        if (this._runs.length === 0) {
            if (this._run.length > 0) this._row.add(CodeLineText.textOf(this._run, this._color, this._style));
        } else {
            this.endRun();
            this._row.add(new Text(this._text, 'labelSmall', this._ink, 1, null, false, false, null, 0, false, false, this._runs, null, null, { mono: true, styleOverride: this._style }));
            this._runs = [];
        }
        this._text = '';
        this._run = '';
        this._color = this._ink;
    }

    static textOf(content: string, color: ColorToken, style: TypeStyle) {
        return new Text(content, 'labelSmall', color, 1, null, false, false, null, 0, false, false, null, null, null, { mono: true, styleOverride: style });
    }

    endRun() {
        if (this._run.length === 0) return;
        $eq.collections.listAdd(this._runs, new TextRun(this._run, $eq.equals(this._color, this._ink) ? null : this._color));
        this._text += this._run;
        this._run = '';
    }

    toString(): string {
        return 'eQuantic.UI.Components.CodeLineText';
    }
}

