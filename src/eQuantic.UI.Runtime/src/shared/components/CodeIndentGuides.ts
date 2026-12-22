import { $eq } from "../runtime-exports";
import { CodeDocument } from "./CodeDocument";
import { CodeIndentGuide } from "./CodeIndentGuide";
import { CodeLanguageRules } from "./CodeLanguageRules";
import { CodeLineCells } from "./CodeLineCells";

export class CodeIndentGuides {
    constructor(document: CodeDocument, rules: CodeLanguageRules, first: number, last: number) {
        this._document = null!;
        this._rules = null!;
        this._first = 0;
        this._levels = [];
        this._document = document;
        this._rules = rules;
        this._first = Math.max(first, 0);
        let step = Math.max(rules.indentWidth, 1);
        let above = -1;
        for (let line = this._first - 1 | 0; line >= 0 && above < 0; line = line - 1 | 0) above = CodeIndentGuides.indentOf(document, line, step);
        let next = this._first;
        let below = -1;
        for (let line = this._first; line <= Math.min(last, document.lineCount - 1 | 0); line = line + 1 | 0) {
            if (next <= line) {
                below = -1;
                for (next = line; next < document.lineCount && below < 0; next = next + 1 | 0) below = CodeIndentGuides.indentOf(document, next, step);
            }
            let written = next === (line + 1 | 0) && below >= 0;
            $eq.collections.listAdd(this._levels, written ? CodeIndentGuides.steps(below, step) : CodeIndentGuides.between(above, below, step, rules.blocksEndByIndentation));
            if (written) above = below;
        }
    }

    _document!: CodeDocument;
    _rules!: CodeLanguageRules;
    _first!: number;
    _levels!: number[];

    static indentOf(document: CodeDocument, line: number, tabSize: number) {
        let indent = document.indentOf(line);
        return indent.length === document.line(line).length ? -1 : CodeLineCells.widthOf(indent, tabSize);
    }

    static steps(width: number, step: number) {
        return $eq.num.intDiv((width + step | 0) - 1 | 0, step);
    }

    static between(above: number, below: number, step: number, byIndentation: boolean) {
        if (above < 0 || below < 0) return 0;
        if (above === below || above > below && byIndentation) return CodeIndentGuides.steps(below, step);
        return 1 + $eq.num.intDiv(Math.min(above, below), step) | 0;
    }

    levelOf(line: number) {
        return line >= this._first && (line - this._first | 0) < this._levels.length ? this._levels[line - this._first | 0] : 0;
    }

    around(line: number) {
        let level = this.levelOf(line);
        if (this.levelOf(line + 1 | 0) > level) return this.reaching(level + 1 | 0, line + 1 | 0);
        if (this.levelOf(line - 1 | 0) > level && this.closes(line)) return this.reaching(level + 1 | 0, line - 1 | 0);
        return level === 0 ? null : this.reaching(level, line);
    }

    closes(line: number) {
        let text = this._document.line(line);
        let at = this._document.indentOf(line).length;
        return at < text.length && this._rules.outdentOn.includes(text[at]);
    }

    reaching(level: number, line: number) {
        let first = line;
        while (this.levelOf(first - 1 | 0) >= level) first = first - 1 | 0;
        let last = line;
        while (this.levelOf(last + 1 | 0) >= level) last = last + 1 | 0;
        return new CodeIndentGuide(level, first, last);
    }

    toString(): string {
        return 'eQuantic.UI.Code.CodeIndentGuides';
    }
}

