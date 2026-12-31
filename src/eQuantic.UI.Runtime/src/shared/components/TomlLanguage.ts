import { $eq } from "../runtime-exports";
import { CodeLanguageRules } from "./CodeLanguageRules";
import { CodeLineScan$nextQuote } from "./CodeLineScan$nextQuote";
import { CodeLineScan$pastSpace } from "./CodeLineScan$pastSpace";
import { CodeState } from "./CodeState";
import { CodeToken } from "./CodeToken";
import { CodeTokenLayer$add } from "./CodeTokenLayer$add";
import { SectionFoldProvider } from "./SectionFoldProvider";

export class TomlLanguage {
    static $interfaces = ['eQuantic.UI.Code.ICodeLanguage'];

    constructor() {
        this.rules = (() => { let $n0: CodeLanguageRules; return ($n0 = new CodeLanguageRules(), $n0.lineComment = '#', $n0.indentAfter = $eq.held(['[', '{'], '<>z__ReadOnlyArray`1[System.Char]'), $n0.outdentOn = $eq.held([']', '}'], '<>z__ReadOnlyArray`1[System.Char]'), $n0.indentWidth = 2, $n0); })();
        this.keywords = ['false', 'inf', 'nan', 'true'];
        this.folds = new SectionFoldProvider(this, true);
    }

    rules!: CodeLanguageRules;
    keywords!: string[];
    folds: any = null;
    static strings: number = 3;
    static mostArrays: number = 255;

    get name(): string {
        return 'TOML';
    }

    tokenize(line: string, state: CodeState, into: CodeToken[]) {
        let arrays = Math.trunc(state.value / TomlLanguage.strings);
        let text = state.value % TomlLanguage.strings;
        let i = TomlLanguage.pastSpace(line, 0);
        if (text !== 0) {
            let closed: any; 
            [i, closed] = TomlLanguage.textEnd(line, 0, text === 1 ? '"' : '\'', 3);
            CodeTokenLayer$add(into, 0, i, 'string');
            if (!closed) return state;
        } else {
            if (i === 0 && TomlLanguage.keyEnd(line, i) > i) arrays = 0;
            if (arrays === 0 && i < line.length && line[i] === '[') {
                let end = TomlLanguage.headingEnd(line, i);
                CodeTokenLayer$add(into, i, end - i | 0, 'heading');
                i = end;
            }
        }
        let key = text === 0;
        while (i < line.length) {
            let c = line[i];
            if ($eq.text.isWhiteSpace(c)) {
                i = i + 1 | 0;
                continue;
            }
            if (c === '#') {
                CodeTokenLayer$add(into, i, line.length - i | 0, 'comment');
                break;
            }
            let end = key ? TomlLanguage.keyEnd(line, i) : i;
            key = (c === '{' || c === ',');
            if (end > i) {
                CodeTokenLayer$add(into, i, end - i | 0, 'property');
                i = end;
                continue;
            }
            if ((c === '"' || c === '\'')) {
                let marks = (i + 2 | 0) < line.length && line[i + 1 | 0] === c && line[i + 2 | 0] === c ? 3 : 1;
                let closed: any; 
                [end, closed] = TomlLanguage.textEnd(line, i + marks | 0, c, marks);
                CodeTokenLayer$add(into, i, end - i | 0, 'string');
                if (marks === 3 && !closed) return CodeState.fromInt(Math.imul(arrays, TomlLanguage.strings) + (c === '"' ? 1 : 2) | 0);
                i = end;
                continue;
            }
            end = i;
            while (end < line.length && ((/^[\p{L}\p{Nd}]$/u.test(line[end])) || (($0) => (((($0 === '_' || $0 === '+') || $0 === '-') || $0 === '.') || $0 === ':'))(line[end]))) end = end + 1 | 0;
            if (end > i) {
                CodeTokenLayer$add(into, i, end - i | 0, TomlLanguage.kindOf(line.slice(i, end)));
                i = end;
                continue;
            }
            if (c === '[') arrays = Math.min(arrays + 1 | 0, TomlLanguage.mostArrays); else if (c === ']') arrays = Math.max(arrays - 1 | 0, 0);
            CodeTokenLayer$add(into, i, 1, c === '=' ? 'operator' : 'punctuation');
            i = i + 1 | 0;
        }
        return CodeState.fromInt(Math.imul(arrays, TomlLanguage.strings));
    }

    static kindOf(value: string) {
        let bare = (($0) => ($0 === '+' || $0 === '-'))(value[0]) ? value.slice(1) : value;
        if ((bare === 'inf' || bare === 'nan') || (value === 'true' || value === 'false')) return 'constant';
        return bare.length > 0 && /^[0-9]$/.test(bare[0]) ? 'number' : 'plain';
    }

    static keyEnd(line: string, index: number) {
        let i = index;
        while (i < line.length) {
            let part = i;
            if ((($0) => ($0 === '"' || $0 === '\''))(line[i])) {
                let closed: any; 
                [i, closed] = TomlLanguage.textEnd(line, i + 1 | 0, line[i], 1);
                if (!closed) return index;
            } else while (i < line.length && ((/^[\p{L}\p{Nd}]$/u.test(line[i])) || (($0) => ($0 === '_' || $0 === '-'))(line[i]))) i = i + 1 | 0;
            if (i === part) return index;
            let next = TomlLanguage.pastSpace(line, i);
            if (next === line.length || (($0) => !(($0 === '.' || $0 === '=')))(line[next])) return index;
            if (line[next] === '=') return i;
            i = TomlLanguage.pastSpace(line, next + 1 | 0);
        }
        return index;
    }

    static headingEnd(line: string, index: number) {
        let i = index;
        while (i < line.length) {
            if ((($0) => ($0 === '"' || $0 === '\''))(line[i])) i = TomlLanguage.textEnd(line, i + 1 | 0, line[i], 1)[0]; else if (line[i] === '#') return $eq.text.trimEnd(line.slice(0, i)).length; else if (line[i] === ']') return (i + 1 | 0) < line.length && line[i + 1 | 0] === ']' ? i + 2 | 0 : i + 1 | 0; else i = i + 1 | 0;
        }
        return line.length;
    }

    static textEnd(line: string, from: number, quote: string, marks: number): [number, boolean] {
        let end = from;
        for (let i = CodeLineScan$nextQuote(line, from, quote); i < line.length; i = CodeLineScan$nextQuote(line, end, quote)) {
            if (marks === 1) return [i + 1 | 0, true];
            end = i;
            while (end < line.length && line[end] === quote) end = end + 1 | 0;
            if ((end - i | 0) >= marks) return [end, true];
        }
        return [line.length, false];
    }

    static pastSpace(line: string, index: number) {
        return CodeLineScan$pastSpace(line, index);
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
        return 'eQuantic.UI.Code.TomlLanguage';
    }
}

