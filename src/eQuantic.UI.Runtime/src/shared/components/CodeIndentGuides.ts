import { $eq } from "../runtime-exports";
import { CodeDocument } from "./CodeDocument";
import { CodeIndentGuide } from "./CodeIndentGuide";
import { CodeLanguageRules } from "./CodeLanguageRules";
import { CodeLineCells } from "./CodeLineCells";

export class CodeIndentGuides {
    constructor(document: CodeDocument, rules: CodeLanguageRules) {
        this._rules = null!;
        this._step = 0;
        this._levels = $eq.collections.dictionary<number, number>();
        this._asked = -1;
        this._level = 0;
        this._from = 0;
        this._to = 0;
        this._starts = false;
        this._ends = false;
        this.document = null!;
        this.document = document;
        this._rules = rules;
        this._step = Math.max(rules.indentWidth, 1);
    }

    _rules!: CodeLanguageRules;
    _step!: number;
    _levels!: any;
    _asked!: number;
    _level!: number;
    _from!: number;
    _to!: number;
    _starts!: boolean;
    _ends!: boolean;
    document!: CodeDocument;

    levelOf(line: number) {
        if (line < 0 || line >= this.document.lineCount) return 0;
        let known: any; 
        if ((($0) => ($0.has(line) ? ((known = $0.get(line)), true) : ((known = 0), false)))(this._levels)) return known;
        let width = this.indentOf(line);
        if (width >= 0) {
            let own = this.steps(width);
            $eq.mapSet(this._levels, line, own);
            return own;
        }
        let first = line;
        while (first > 0 && this.indentOf(first - 1 | 0) < 0) first = first - 1 | 0;
        let last = line;
        while (last < (this.document.lineCount - 1 | 0) && this.indentOf(last + 1 | 0) < 0) last = last + 1 | 0;
        let level = this.between(first > 0 ? this.indentOf(first - 1 | 0) : -1, last < (this.document.lineCount - 1 | 0) ? this.indentOf(last + 1 | 0) : -1);
        for (let empty = first; empty <= last; empty = empty + 1 | 0) $eq.mapSet(this._levels, empty, level);
        return level;
    }

    around(line: number, first: number, last: number) {
        if (line !== this._asked) this.ask(line);
        if (this._level === 0) return null;
        while (!this._starts && this._from > first) {
            if (this.levelOf(this._from - 1 | 0) >= this._level) this._from = this._from - 1 | 0; else this._starts = true;
        }
        while (!this._ends && this._to < last) {
            if (this.levelOf(this._to + 1 | 0) >= this._level) this._to = this._to + 1 | 0; else this._ends = true;
        }
        let from = Math.max(this._from, first);
        let to = Math.min(this._to, last);
        return from > to ? null : new CodeIndentGuide(this._level, from, to);
    }

    ask(line: number) {
        this._asked = line;
        this._starts = false;
        this._ends = false;
        this._level = this.levelOf(line);
        let passed = line;
        if (this.levelOf(line + 1 | 0) > this._level) {
            this._level = this._level + 1 | 0;
            passed = line + 1 | 0;
        } else if (this.levelOf(line - 1 | 0) > this._level && this.closes(line)) {
            this._level = this._level + 1 | 0;
            passed = line - 1 | 0;
        }
        this._from = passed;
        this._to = passed;
    }

    indentOf(line: number) {
        let indent = this.document.indentOf(line);
        return indent.length === this.document.line(line).length ? -1 : CodeLineCells.widthOf(indent, this._step);
    }

    steps(width: number) {
        return $eq.num.intDiv((width + this._step | 0) - 1 | 0, this._step);
    }

    between(above: number, below: number) {
        if (above < 0 || below < 0) return 0;
        if (above === below || above > below && this._rules.blocksEndByIndentation) return this.steps(below);
        return 1 + $eq.num.intDiv(Math.min(above, below), this._step) | 0;
    }

    closes(line: number) {
        if (line >= this.document.lineCount) return false;
        let text = this.document.line(line);
        let at = this.document.indentOf(line).length;
        return at < text.length && this._rules.outdentOn.includes(text[at]);
    }

    toString(): string {
        return 'eQuantic.UI.Code.CodeIndentGuides';
    }
}

