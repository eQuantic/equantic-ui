import { CodePosition } from "./CodePosition";
import { CodeRange } from "./CodeRange";
import { clamp as $eq$num$clamp } from "../../utils/clamp";
import { count as $eq$collections$count } from "../../utils/collections";
import { equals as $eq$equals } from "../../utils/equals";
import { typeInitialization as $eq$exceptions$typeInitialization } from "../../utils/exceptions";
import { insertRange as $eq$collections$insertRange, getRange as $eq$collections$listGetRange, removeRange as $eq$collections$listRemoveRange } from "../../utils/list";
import { listAdd as $eq$collections$listAdd, listSet as $eq$collections$listSet } from "../../utils/list-version";
import { stringBuilder as $eq$text$stringBuilder } from "../../utils/string-builder";
import { join as $eq$text$join } from "../../utils/string-statics";
import { isWhiteSpace as $eq$text$isWhiteSpace } from "../../utils/white-space";
import { withPatch as $eq$withPatch } from "../../utils/with-patch";

export class CodeDocument {
    constructor(lines: string[]) {
        this._lines = null!;
        this._lines = lines;
    }

    _lines!: string[];

    get lines(): string[] {
        return this._lines;
    }

    get lineCount(): number {
        return this._lines.length;
    }

    get text(): string {
        return $eq$text$join('\n', this._lines);
    }

    get length(): number {
        let total = 0;
        for (let i = 0; i < this._lines.length; i = i + 1 | 0) total = total + (this._lines[i].length + 1 | 0) | 0;
        return total - 1 | 0;
    }

    get end(): CodePosition {
        return new CodePosition(this._lines.length - 1 | 0, (($0) => $0[$0.length - 1])(this._lines).length);
    }

    static $slots: any = null;
    static $failure: any = null;

    static $init(): any {
        if (CodeDocument.$slots === null) {
            if (CodeDocument.$failure !== null) throw CodeDocument.$failure;
            let $slots: any = CodeDocument.$slots = {};
            try {
                $slots.empty = null;
                $slots.empty = new CodeDocument(['']);
            } catch ($error) {
                CodeDocument.$slots = null;
                throw CodeDocument.$failure = $eq$exceptions$typeInitialization('eQuantic.UI.Code.CodeDocument', $error);
            }
        }
        return CodeDocument.$slots;
    }

    static get empty(): CodeDocument {
        return CodeDocument.$init().empty;
    }

    static set empty(value: CodeDocument) {
        CodeDocument.$init().empty = value;
    }

    static fromLines(lines: string[]) {
        return new CodeDocument($eq$collections$count(lines) === 0 ? [''] : lines.slice());
    }

    static fromText(text: string) {
        let lines: string[] = [];
        let from = 0;
        for (let at = CodeDocument.breakIn(text, from); at < text.length; at = CodeDocument.breakIn(text, from)) {
            $eq$collections$listAdd(lines, text.slice(from, at));
            from = CodeDocument.pastBreak(text, at);
        }
        $eq$collections$listAdd(lines, text.slice(from));
        return new CodeDocument(lines);
    }

    static breakIn(text: string, from: number) {
        while (from < text.length && text[from] !== '\n' && text[from] !== '\r') from = from + 1 | 0;
        return from;
    }

    static pastBreak(text: string, at: number) {
        return text[at] === '\r' && (at + 1 | 0) < text.length && text[at + 1 | 0] === '\n' ? at + 2 | 0 : at + 1 | 0;
    }

    line(index: number) {
        return index >= 0 && index < this._lines.length ? this._lines[index] : '';
    }

    clamp(position: CodePosition) {
        let line = $eq$num$clamp(position.line, 0, this._lines.length - 1 | 0, 'int32');
        let column = $eq$num$clamp(position.column, 0, this._lines[line].length, 'int32');
        return new CodePosition(line, column);
    }

    offsetOf(position: CodePosition) {
        let clamped = this.clamp(position);
        let offset = 0;
        for (let i = 0; i < clamped.line; i = i + 1 | 0) offset = offset + (this._lines[i].length + 1 | 0) | 0;
        return offset + clamped.column | 0;
    }

    positionOf(offset: number) {
        if (offset <= 0) return CodePosition.start;
        let remaining = offset;
        for (let line = 0; line < this._lines.length; line = line + 1 | 0) {
            let length = this._lines[line].length;
            if (remaining <= length) return new CodePosition(line, remaining);
            remaining = remaining - (length + 1 | 0) | 0;
        }
        return this.end;
    }

    textIn(range: CodeRange) {
        let start = this.clamp(range.start);
        let end = this.clamp(range.end);
        if ($eq$equals(start, end)) return '';
        if (start.line === end.line) return this._lines[start.line].slice(start.column, end.column);
        let text = $eq$text$stringBuilder();
        text.append(this._lines[start.line].slice(start.column));
        for (let line = start.line + 1 | 0; line < end.line; line = line + 1 | 0) {
            text.append('\n');
            text.append(this._lines[line]);
        }
        text.append('\n');
        text.append(this._lines[end.line].slice(0, end.column));
        return text.toString();
    }

    replace(range: CodeRange, text: string, caret: { v: CodePosition }) {
        let start = this.clamp(range.start);
        let end = this.clamp(range.end);
        let inserted = CodeDocument.fromText(text)._lines;
        let last = inserted[inserted.length - 1 | 0];
        caret.v = inserted.length === 1 ? new CodePosition(start.line, start.column + last.length | 0) : new CodePosition((start.line + inserted.length | 0) - 1 | 0, last.length);
        $eq$collections$listSet(inserted, inserted.length - 1 | 0, last + this._lines[end.line].slice(end.column));
        $eq$collections$listSet(inserted, 0, this._lines[start.line].slice(0, start.column) + inserted[0]);
        let lines = $eq$collections$listGetRange(this._lines, 0, this._lines.length);
        $eq$collections$listSet(lines, start.line, inserted[0]);
        if (end.line > start.line) $eq$collections$listRemoveRange(lines, start.line + 1 | 0, end.line - start.line | 0);
        if (inserted.length > 1) $eq$collections$insertRange(lines, start.line + 1 | 0, $eq$collections$listGetRange(inserted, 1, inserted.length - 1 | 0));
        return new CodeDocument(lines);
    }

    lineStart(position: CodePosition) {
        let here = this.clamp(position);
        let line = this._lines[here.line];
        let indent = 0;
        while (indent < line.length && (line[indent] === ' ' || line[indent] === '\t')) indent = indent + 1 | 0;
        return $eq$withPatch(here, { column: here.column === indent ? 0 : indent });
    }

    lineEnd(position: CodePosition) {
        let here = this.clamp(position);
        return $eq$withPatch(here, { column: this._lines[here.line].length });
    }

    wordStart(position: CodePosition) {
        let line = this.line(position.line);
        let column = position.column;
        while (column > 0 && CodeDocument.isWordChar(line[column - 1 | 0])) column = column - 1 | 0;
        return new CodePosition(position.line, column);
    }

    wordAt(position: CodePosition) {
        let here = this.clamp(position);
        let line = this._lines[here.line];
        if (line.length === 0) return new CodeRange(here);
        let index = Math.min(here.column, line.length - 1 | 0);
        if (!CodeDocument.isWordChar(line[index])) {
            if (here.column > 0 && CodeDocument.isWordChar(line[here.column - 1 | 0])) index = here.column - 1 | 0; else {
                let symbolStart = index;
                while (symbolStart > 0 && !CodeDocument.isWordChar(line[symbolStart - 1 | 0]) && !$eq$text$isWhiteSpace(line[symbolStart - 1 | 0])) symbolStart = symbolStart - 1 | 0;
                let symbolEnd = index;
                while (symbolEnd < line.length && !CodeDocument.isWordChar(line[symbolEnd]) && !$eq$text$isWhiteSpace(line[symbolEnd])) symbolEnd = symbolEnd + 1 | 0;
                return new CodeRange($eq$withPatch(here, { column: symbolStart }), $eq$withPatch(here, { column: symbolEnd }));
            }
        }
        let start = index;
        while (start > 0 && CodeDocument.isWordChar(line[start - 1 | 0])) start = start - 1 | 0;
        let end = index;
        while (end < line.length && CodeDocument.isWordChar(line[end])) end = end + 1 | 0;
        return new CodeRange($eq$withPatch(here, { column: start }), $eq$withPatch(here, { column: end }));
    }

    nameAt(position: CodePosition) {
        let word = this.wordAt(position);
        return !word.isEmpty && CodeDocument.isWordChar(this._lines[word.start.line][word.start.column]) ? word : null;
    }

    indentOf(line: number) {
        let text = this.line(line);
        let indent = 0;
        while (indent < text.length && (text[indent] === ' ' || text[indent] === '\t')) indent = indent + 1 | 0;
        return text.slice(0, indent);
    }

    static isWordChar(c: string) {
        return (/^[\p{L}\p{Nd}]$/u.test(c)) || c === '_';
    }

    cutsWord(range: CodeRange) {
        return this.insideWord(range.start) || this.insideWord(range.end);
    }

    insideWord(position: CodePosition) {
        let line = this._lines[position.line];
        return position.column > 0 && position.column < line.length && CodeDocument.isWordChar(line[position.column - 1 | 0]) && CodeDocument.isWordChar(line[position.column]);
    }

    toString(): string {
        return 'eQuantic.UI.Code.CodeDocument';
    }
}

