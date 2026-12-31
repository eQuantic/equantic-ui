import { $CodeTokenKindValue, $eq } from "../runtime-exports";
import { CodeDocument } from "./CodeDocument";
import { CodeLanguageRules } from "./CodeLanguageRules";
import { CodeState } from "./CodeState";
import { CodeToken } from "./CodeToken";
import { CodeTokenLayer$add } from "./CodeTokenLayer$add";

export abstract class MarkupLanguage {
    static $interfaces = ['eQuantic.UI.Code.ICodeLanguage'];

    constructor() {
        this.rules = (() => { let $n0: CodeLanguageRules; return ($n0 = new CodeLanguageRules(), $n0.blockComment = ['<!--', '-->'], $n0.brackets = $eq.held([['<', '>'], ['(', ')'], ['[', ']']], '<>z__ReadOnlyArray`1[System.ValueTuple`2[System.Char,System.Char]]'), $n0.coloredBrackets = $eq.held([], 'System.ValueTuple`2[System.Char,System.Char][]'), $n0.indentAfter = $eq.held([], 'System.Char[]'), $n0.outdentOn = $eq.held([], 'System.Char[]'), $n0.indentWidth = 2, $n0); })();
    }

    rules!: CodeLanguageRules;
    static stateText: number = 0;
    static stateComment: number = 1;
    static stateTag: number = 2;
    static stateDoubleQuoted: number = 3;
    static stateSingleQuoted: number = 4;
    static stateSection: number = 5;
    static elementUnit: number = 8;
    abstract name: string;

    get hasBareAttributes(): boolean {
        return false;
    }

    isVoid(_name: string) {
        return false;
    }

    elementOf(_name: string) {
        return 0;
    }

    elementAfter(element: number, _attribute: string, _value: string) {
        return element;
    }

    languageOf(_element: number) {
        return null;
    }

    nameOf(_element: number) {
        return '';
    }

    tokenize(line: string, state: CodeState, into: CodeToken[]) {
        let at = state.value % MarkupLanguage.elementUnit;
        let element = Math.trunc(state.value / MarkupLanguage.elementUnit);
        let held = state.inside;
        let inner = state.inner ?? CodeState.start;
        let attribute = '';
        let valued = false;
        let i = 0;
        while (i < line.length) {
            if (!(held == null)) {
                let close = MarkupLanguage.closingTag(line, i, this.nameOf(element));
                let end = close < 0 ? line.length : close;
                let tokens: CodeToken[] = [];
                inner = held.tokenize(line.slice(i, end), inner, tokens);
                for (const token of $eq.collections.listWalk(tokens)) $eq.collections.listAdd(into, $eq.withPatch(token, { start: token.start + i | 0 }));
                i = end;
                if (close < 0) break;
                held = null;
                element = 0;
                continue;
            }
            if (at === MarkupLanguage.stateComment || at === MarkupLanguage.stateSection) {
                let mark = at === MarkupLanguage.stateComment ? '-->' : ']]>';
                let close = $eq.text.indexOf(line, mark, i, 'ordinal');
                let end = close < 0 ? line.length : close + mark.length | 0;
                MarkupLanguage.add(into, i, end - i | 0, at === MarkupLanguage.stateComment ? 'comment' : 'string');
                if (close >= 0) at = MarkupLanguage.stateText;
                i = end;
                continue;
            }
            if (at === MarkupLanguage.stateDoubleQuoted || at === MarkupLanguage.stateSingleQuoted) {
                let close = $eq.text.indexOfChar(line, at === MarkupLanguage.stateDoubleQuoted ? '"' : '\'', i);
                let end = close < 0 ? line.length : close + 1 | 0;
                MarkupLanguage.add(into, i, end - i | 0, 'string');
                if (close >= 0) {
                    element = this.elementAfter(element, attribute, line.slice(i, close));
                    at = MarkupLanguage.stateTag;
                }
                i = end;
                continue;
            }
            let c = line[i];
            if (MarkupLanguage.isWhiteSpace(c)) {
                i = i + 1 | 0;
                continue;
            }
            if (at === MarkupLanguage.stateText) {
                if (MarkupLanguage.starts(line, i, '<!--')) {
                    MarkupLanguage.add(into, i, 4, 'comment');
                    at = MarkupLanguage.stateComment;
                    i = i + 4 | 0;
                } else if (MarkupLanguage.starts(line, i, '<![CDATA[')) {
                    MarkupLanguage.add(into, i, 9, 'punctuation');
                    at = MarkupLanguage.stateSection;
                    i = i + 9 | 0;
                } else if (c === '<' && (i + 1 | 0) < line.length && ((/^\p{L}$/u.test(line[i + 1 | 0])) || (($0) => ((($0 === '/' || $0 === '?') || $0 === '!') || $0 === '_'))(line[i + 1 | 0]))) {
                    let name = i + 1 | 0;
                    if ((($0) => (($0 === '/' || $0 === '?') || $0 === '!'))(line[name])) name = name + 1 | 0;
                    let end = MarkupLanguage.nameEnd(line, name);
                    MarkupLanguage.add(into, i, name - i | 0, 'punctuation');
                    MarkupLanguage.add(into, name, end - name | 0, 'keyword');
                    element = name === (i + 1 | 0) ? this.elementOf(line.slice(name, end)) : 0;
                    at = MarkupLanguage.stateTag;
                    attribute = '';
                    valued = false;
                    i = end;
                } else {
                    let end = c === '&' ? MarkupLanguage.entityEnd(line, i) : i;
                    let kind: $CodeTokenKindValue = end > i ? 'constant' : 'plain';
                    if (end === i) end = MarkupLanguage.textEnd(line, i);
                    MarkupLanguage.add(into, i, end - i | 0, kind);
                    i = end;
                }
                continue;
            }
            if (c === '>') {
                MarkupLanguage.add(into, i, 1, 'punctuation');
                at = MarkupLanguage.stateText;
                held = i > 0 && line[i - 1 | 0] === '/' ? null : this.languageOf(element);
                if (held == null) element = 0;
                inner = CodeState.start;
                i = i + 1 | 0;
                continue;
            }
            if (c === '"' || c === '\'') {
                MarkupLanguage.add(into, i, 1, 'string');
                at = c === '"' ? MarkupLanguage.stateDoubleQuoted : MarkupLanguage.stateSingleQuoted;
                valued = false;
                i = i + 1 | 0;
                continue;
            }
            let word = valued ? MarkupLanguage.valueEnd(line, i) : MarkupLanguage.nameEnd(line, i);
            if (word === i) {
                MarkupLanguage.add(into, i, 1, ((c === '/' || c === '=') || c === '?') ? 'punctuation' : 'plain');
                valued = c === '=';
                i = i + 1 | 0;
                continue;
            }
            let assigned = MarkupLanguage.nextNonSpace(line, word) === '=';
            MarkupLanguage.add(into, i, word - i | 0, valued ? 'string' : assigned || this.hasBareAttributes ? 'property' : 'plain');
            if (valued) element = this.elementAfter(element, attribute, line.slice(i, word)); else attribute = line.slice(i, word);
            valued = false;
            i = word;
        }
        let value = at + Math.imul(element, MarkupLanguage.elementUnit) | 0;
        let $n1: CodeState; 
        return held == null ? CodeState.fromInt(value) : ($n1 = new CodeState(value), $n1.inside = held, $n1.inner = inner, $n1);
    }

    opensBlock(before: string, _state: CodeState) {
        let text = $eq.text.trimEnd(before);
        if (!text.endsWith('>') || $eq.text.endsWith(text, '/>', 'ordinal')) return false;
        let open = text.lastIndexOf('<');
        return open >= 0 && (open + 1 | 0) < text.length && (/^\p{L}$/u.test(text[open + 1 | 0])) && !this.isVoid(text.slice(open + 1 | 0, MarkupLanguage.nameEnd(text, open + 1 | 0)));
    }

    closesBlock(after: string) {
        return MarkupLanguage.starts(after, 0, '</');
    }

    static closingTag(line: string, from: number, name: string) {
        for (let i = $eq.text.indexOf(line, '</', from, 'ordinal'); i >= 0; i = $eq.text.indexOf(line, '</', i + 2 | 0, 'ordinal')) {
            let end = (i + 2 | 0) + name.length | 0;
            if (end > line.length || !$eq.text.instanceEquals(line.slice(i + 2 | 0, end), name, 'ordinalIgnoreCase')) continue;
            if (MarkupLanguage.nameEnd(line, end) === end) return i;
        }
        return -1;
    }

    static starts(line: string, index: number, mark: string) {
        return $eq.text.compareRangeBy(line, index, mark, 0, mark.length, 'ordinal') === 0;
    }

    static nameEnd(line: string, index: number) {
        while (index < line.length && (CodeDocument.isWordChar(line[index]) || (($0) => (($0 === '-' || $0 === ':') || $0 === '.'))(line[index]))) index = index + 1 | 0;
        return index;
    }

    static valueEnd(line: string, index: number) {
        while (index < line.length && line[index] !== '>' && !MarkupLanguage.isWhiteSpace(line[index])) index = index + 1 | 0;
        return index;
    }

    static entityEnd(line: string, index: number) {
        let end = index + 1 | 0;
        if (end < line.length && line[end] === '#') end = end + 1 | 0;
        let name = end;
        while (end < line.length && end < (name + 32 | 0) && /^[0-9A-Za-z]$/.test(line[end])) end = end + 1 | 0;
        return end > name && end < line.length && line[end] === ';' ? end + 1 | 0 : index;
    }

    static textEnd(line: string, index: number) {
        index = index + 1 | 0;
        while (index < line.length && (($0) => !(($0 === '<' || $0 === '&')))(line[index]) && !MarkupLanguage.isWhiteSpace(line[index])) index = index + 1 | 0;
        return index;
    }

    static isWhiteSpace(c: string) {
        return (((c === ' ' || c === '\t') || c === '\n') || c === '\r');
    }

    static nextNonSpace(line: string, from: number) {
        while (from < line.length && MarkupLanguage.isWhiteSpace(line[from])) from = from + 1 | 0;
        return from < line.length ? line[from] : '\u0000';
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
        return 'eQuantic.UI.Code.MarkupLanguage';
    }
}

