import { $CodeTokenKindValue, $eq } from "../runtime-exports";
import { CodeDocument } from "./CodeDocument";
import { CodeLanguageRules } from "./CodeLanguageRules";
import { CodeState } from "./CodeState";
import { CodeToken } from "./CodeToken";
import { CodeTokenLayer$add } from "./CodeTokenLayer$add";

export class CssLanguage {
    static $interfaces = ['eQuantic.UI.Code.ICodeLanguage'];

    constructor() {
        this.rules = (() => { let $n0: CodeLanguageRules; return ($n0 = new CodeLanguageRules(), $n0.blockComment = ['/*', '*/'], $n0.indentWidth = 2, $n0); })();
    }

    rules!: CodeLanguageRules;
    static atStart: number = 0;
    static inSelector: number = 1;
    static inProperty: number = 2;
    static inValue: number = 3;
    static inPrelude: number = 4;
    static commented: number = 8;
    static blockUnit: number = 16;

    get name(): string {
        return 'CSS';
    }

    tokenize(line: string, state: CodeState, into: CodeToken[]) {
        let blocks = Math.trunc(state.value / CssLanguage.blockUnit);
        let at = state.value % CssLanguage.commented;
        let commented = state.value % CssLanguage.blockUnit >= CssLanguage.commented;
        let bracketed = false;
        let i = 0;
        while (i < line.length) {
            if (commented) {
                let close = $eq.text.indexOf(line, '*/', i, 'ordinal');
                let end = close < 0 ? line.length : close + 2 | 0;
                CssLanguage.add(into, i, end - i | 0, 'comment');
                commented = close < 0;
                i = end;
                continue;
            }
            let c = line[i];
            if ($eq.text.isWhiteSpace(c)) {
                i = i + 1 | 0;
                continue;
            }
            if (c === '/' && CssLanguage.is(line, i + 1 | 0, '*')) {
                CssLanguage.add(into, i, 2, 'comment');
                commented = true;
                i = i + 2 | 0;
                continue;
            }
            if (c === '"' || c === '\'') {
                let end = CssLanguage.stringEnd(line, i);
                CssLanguage.add(into, i, end - i | 0, 'string');
                i = end;
                continue;
            }
            if (((c === '{' || c === '}') || c === ';')) {
                CssLanguage.add(into, i, 1, 'punctuation');
                if (c === '{') blocks = blocks + 1 | 0; else if (c === '}' && blocks > 0) blocks = blocks - 1 | 0;
                at = CssLanguage.atStart;
                bracketed = false;
                i = i + 1 | 0;
                continue;
            }
            if (at === CssLanguage.atStart) at = c === '@' ? CssLanguage.inPrelude : blocks > 0 && CssLanguage.declares(line, i) ? CssLanguage.inProperty : CssLanguage.inSelector;
            let word = CssLanguage.wordEnd(line, i);
            if (at === CssLanguage.inSelector) {
                if (c === '[' || c === ']') bracketed = c === '[';
                let name = c === ':' && CssLanguage.is(line, i + 1 | 0, ':') ? i + 2 | 0 : i + 1 | 0;
                let marked = ((c === '.' || c === '#') || c === ':') ? CssLanguage.wordEnd(line, name) : i;
                if (marked > name) {
                    CssLanguage.add(into, i, marked - i | 0, c === '.' ? 'type' : c === '#' ? 'constant' : 'function');
                    i = marked;
                } else if (/^[0-9]$/.test(c)) i = CssLanguage.number(line, i, into); else if (word > i) {
                    CssLanguage.add(into, i, word - i | 0, bracketed ? 'property' : 'keyword');
                    i = word;
                } else i = CssLanguage.mark(i, c, into);
                continue;
            }
            if (at === CssLanguage.inProperty) {
                if (word > i) CssLanguage.add(into, i, word - i | 0, 'property'); else word = CssLanguage.mark(i, c, into);
                if (c === ':') at = CssLanguage.inValue;
                i = word;
                continue;
            }
            if ((c === '@' || c === '!') && CssLanguage.wordEnd(line, i + 1 | 0) > (i + 1 | 0)) {
                let named = CssLanguage.wordEnd(line, i + 1 | 0);
                CssLanguage.add(into, i, named - i | 0, 'keyword');
                i = named;
                continue;
            }
            if (CssLanguage.startsNumber(line, i)) {
                i = CssLanguage.number(line, i, into);
                continue;
            }
            if (c === '#' && CssLanguage.wordEnd(line, i + 1 | 0) > (i + 1 | 0)) {
                let color = CssLanguage.wordEnd(line, i + 1 | 0);
                CssLanguage.add(into, i, color - i | 0, 'number');
                i = color;
                continue;
            }
            if (word === i || c === '-' && word === (i + 1 | 0)) {
                i = CssLanguage.mark(i, c, into);
                continue;
            }
            let text = line.slice(i, word);
            if (CssLanguage.is(line, word, '(')) {
                CssLanguage.add(into, i, word - i | 0, 'function');
                CssLanguage.add(into, word, 1, 'punctuation');
                i = word + 1 | 0;
                if (!$eq.text.instanceEquals(text, 'url', 'ordinalIgnoreCase') || i >= line.length || (($0) => ($0 === '"' || $0 === '\''))(line[i])) continue;
                let close = $eq.text.indexOfChar(line, ')', i);
                if (close < 0) close = line.length;
                CssLanguage.add(into, i, close - i | 0, 'string');
                i = close;
                continue;
            }
            let next = word;
            while (next < line.length && $eq.text.isWhiteSpace(line[next])) next = next + 1 | 0;
            CssLanguage.add(into, i, word - i | 0, $eq.text.startsWith(text, '--', 'ordinal') || at === CssLanguage.inPrelude && CssLanguage.is(line, next, ':') ? 'property' : at === CssLanguage.inValue ? 'constant' : (((((text === 'and' || text === 'not') || text === 'only') || text === 'or') || text === 'from') || text === 'to') ? 'keyword' : 'plain');
            i = word;
        }
        let goesOn = (at === CssLanguage.inValue || at === CssLanguage.inPrelude) ? at : CssLanguage.atStart;
        return CodeState.fromInt((goesOn + (commented ? CssLanguage.commented : 0) | 0) + Math.imul(blocks, CssLanguage.blockUnit) | 0);
    }

    static declares(line: string, index: number) {
        if (!(/^\p{L}$/u.test(line[index])) && line[index] !== '-') return false;
        let i = index;
        let last = line[index];
        for (; i < line.length; i = i + 1 | 0) {
            let c = line[i];
            if (c === '{') return false;
            if ((c === ';' || c === '}')) return true;
            if ((c === '"' || c === '\'')) i = CssLanguage.stringEnd(line, i) - 1 | 0;
            if (!$eq.text.isWhiteSpace(c)) last = c;
        }
        if (last !== ',') return true;
        let colon = CssLanguage.wordEnd(line, index);
        return (colon + 1 | 0) < line.length && line[colon] === ':' && $eq.text.isWhiteSpace(line[colon + 1 | 0]);
    }

    static mark(index: number, c: string, into: CodeToken[]) {
        CssLanguage.add(into, index, 1, (((((c === '(' || c === ')') || c === '[') || c === ']') || c === ',') || c === ':') ? 'punctuation' : 'operator');
        return index + 1 | 0;
    }

    static is(line: string, index: number, c: string) {
        return index < line.length && line[index] === c;
    }

    static startsNumber(line: string, index: number) {
        if ((($0) => ($0 === '-' || $0 === '+'))(line[index])) index = index + 1 | 0;
        if (CssLanguage.is(line, index, '.')) index = index + 1 | 0;
        return index < line.length && /^[0-9]$/.test(line[index]);
    }

    static number(line: string, index: number, into: CodeToken[]) {
        let end = index + 1 | 0;
        while (end < line.length && (/^[0-9A-Za-z]$/.test(line[end]) || line[end] === '.')) end = end + 1 | 0;
        if (CssLanguage.is(line, end, '%')) end = end + 1 | 0;
        CssLanguage.add(into, index, end - index | 0, 'number');
        return end;
    }

    static wordEnd(line: string, index: number) {
        while (index < line.length && (CodeDocument.isWordChar(line[index]) || (($0) => ($0 === '-' || $0 === '\\'))(line[index]))) index = index + (line[index] === '\\' && (index + 1 | 0) < line.length ? 2 : 1) | 0;
        return index;
    }

    static stringEnd(line: string, index: number) {
        for (let i = index + 1 | 0; i < line.length; i = i + 1 | 0) {
            if (line[i] === '\\') i = i + 1 | 0; else if (line[i] === line[index]) return i + 1 | 0;
        }
        return line.length;
    }

    static add(into: CodeToken[], start: number, length: number, kind: $CodeTokenKindValue) {
        return CodeTokenLayer$add(into, start, length, kind);
    }

    get keywords(): string[] {
        return [];
    }

    get folds(): any {
        return null;
    }

    opensBlock(before: string, _state: CodeState) {
        let text = $eq.text.trimEnd(before);
        return text.length > 0 && this.rules.indentAfter.includes(text[text.length - 1]);
    }

    closesBlock(after: string) {
        return after.length > 0 && this.rules.outdentOn.includes(after[0]);
    }

    endsBlock(_before: string, _state: CodeState) {
        return false;
    }

    blocksOf(_line: string, _closing: string) {
        return 0;
    }

    continues(_before: string) {
        return '';
    }

    toString(): string {
        return 'eQuantic.UI.Code.CssLanguage';
    }
}

