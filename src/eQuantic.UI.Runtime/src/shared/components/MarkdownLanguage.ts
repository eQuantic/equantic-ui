import { $CodeTokenKindValue, $eq } from "../runtime-exports";
import { CodeDocument } from "./CodeDocument";
import { CodeLanguageRules } from "./CodeLanguageRules";
import { CodeLanguages } from "./CodeLanguages";
import { CodeLineScan$pastSpace } from "./CodeLineScan$pastSpace";
import { CodeState } from "./CodeState";
import { CodeToken } from "./CodeToken";
import { CodeTokenLayer$add } from "./CodeTokenLayer$add";
import { MarkdownFoldProvider } from "./MarkdownFoldProvider";

export class MarkdownLanguage {
    static $interfaces = ['eQuantic.UI.Code.ICodeLanguage'];

    constructor(held: boolean = undefined!) {
        if (arguments.length === 0) {
            let $c0: any;
            {
                $c0 = false;
            }
            held = $c0;
        }
        this.rules = (() => { let $n0: CodeLanguageRules; return ($n0 = new CodeLanguageRules(), $n0.blockComment = ['<!--', '-->'], $n0.coloredBrackets = $eq.held([], 'System.ValueTuple`2[System.Char,System.Char][]'), $n0.quotes = $eq.held(['`'], '<>z__ReadOnlySingleElementList`1[System.Char]'), $n0.indentAfter = $eq.held([], 'System.Char[]'), $n0.outdentOn = $eq.held([], 'System.Char[]'), $n0.indentWidth = 2, $n0); })();
        this.folds = new MarkdownFoldProvider();
        this._held = held;
    }

    _held: boolean = false;
    rules!: CodeLanguageRules;
    folds!: any;
    static stateFirst: number = 0;
    static stateText: number = 1;
    static stateFrontMatter: number = 2;
    static stateComment: number = 3;
    static stateFence: number = 16;

    get name(): string {
        return 'Markdown';
    }

    static $slots: any = null;
    static $failure: any = null;

    static $init(): any {
        if (MarkdownLanguage.$slots === null) {
            if (MarkdownLanguage.$failure !== null) throw MarkdownLanguage.$failure;
            let $slots: any = MarkdownLanguage.$slots = {};
            try {
                $slots.held = null;
                $slots.held = new MarkdownLanguage(true);
            } catch ($error) {
                MarkdownLanguage.$slots = null;
                throw MarkdownLanguage.$failure = $eq.exceptions.typeInitialization('eQuantic.UI.Code.MarkdownLanguage', $error);
            }
        }
        return MarkdownLanguage.$slots;
    }

    static get held(): MarkdownLanguage {
        return MarkdownLanguage.$init().held;
    }

    static set held(value: MarkdownLanguage) {
        MarkdownLanguage.$init().held = value;
    }

    tokenize(line: string, state: CodeState, into: CodeToken[]) {
        let text = MarkdownLanguage.pastSpace(line, 0);
        let goesOn = MarkdownLanguage.afterBlocks(line, state.value);
        let held: any; 
        if ((held = state.inside) != null) {
            if (goesOn === MarkdownLanguage.stateText) {
                MarkdownLanguage.add(into, text, line.length - text | 0, 'punctuation');
                return CodeState.fromInt(MarkdownLanguage.stateText);
            }
            return $eq.withPatch(state, { inner: held.tokenize(line, state.inner ?? CodeState.start, into) });
        }
        if (goesOn === MarkdownLanguage.stateFrontMatter) {
            MarkdownLanguage.add(into, 0, line.length, 'punctuation');
            return MarkdownLanguage.holding(goesOn, CodeLanguages.for('yaml'));
        }
        if (goesOn >= MarkdownLanguage.stateFence) {
            let marks = MarkdownLanguage.pastItems(line, text);
            let name = marks + MarkdownLanguage.marksOf(line, marks) | 0;
            let start = MarkdownLanguage.pastSpace(line, name);
            MarkdownLanguage.add(into, text, $eq.text.trimEnd(line.slice(text, marks)).length, 'keyword');
            MarkdownLanguage.add(into, marks, name - marks | 0, 'punctuation');
            MarkdownLanguage.add(into, start, $eq.text.trimEnd(line).length - start | 0, 'attribute');
            return MarkdownLanguage.holding(goesOn, this.fenceLanguage(line, start));
        }
        return CodeState.fromInt(MarkdownLanguage.text(line, state.value === MarkdownLanguage.stateComment, into));
    }

    static text(line: string, commented: boolean, into: CodeToken[]) {
        let i = MarkdownLanguage.pastSpace(line, 0);
        if (!commented) {
            if (MarkdownLanguage.headingOf(line) > 0) {
                MarkdownLanguage.add(into, i, line.length - i | 0, 'heading');
                return MarkdownLanguage.stateText;
            }
            if (MarkdownLanguage.isRule(line, i)) {
                MarkdownLanguage.add(into, i, line.length - i | 0, 'punctuation');
                return MarkdownLanguage.stateText;
            }
            while (i < line.length && line[i] === '>') {
                MarkdownLanguage.add(into, i, 1, 'punctuation');
                i = MarkdownLanguage.pastSpace(line, i + 1 | 0);
            }
            let item = MarkdownLanguage.itemEnd(line, i);
            if (item > i) {
                MarkdownLanguage.add(into, i, item - i | 0, 'keyword');
                i = MarkdownLanguage.pastSpace(line, item);
                if (MarkdownLanguage.isTask(line, i)) {
                    MarkdownLanguage.add(into, i, 3, 'constant');
                    i = i + 3 | 0;
                }
            }
        }
        return MarkdownLanguage.inline(line, i, commented, into) ? MarkdownLanguage.stateComment : MarkdownLanguage.stateText;
    }

    continues(before: string) {
        let i = MarkdownLanguage.pastSpace(before, 0);
        let start = i;
        while (i < before.length && before[i] === '>') i = MarkdownLanguage.pastSpace(before, i + 1 | 0);
        let quoted = before.slice(start, i);
        if (MarkdownLanguage.isRule(before, i)) return quoted;
        let item = MarkdownLanguage.itemEnd(before, i);
        if (item === i) return quoted.length === 0 ? '' : i === before.length ? null : quoted;
        let text = MarkdownLanguage.pastSpace(before, item);
        if (text === item) return quoted;
        if (quoted.length === 0 && MarkdownLanguage.isFence(MarkdownLanguage.afterBlocks(before, MarkdownLanguage.stateText))) return ' '.repeat(MarkdownLanguage.pastItems(before, i) - i | 0);
        let mark = before.slice(i, text);
        if (/^[0-9]$/.test(mark[0])) {
            let digits = (item - i | 0) - 1 | 0;
            mark = String(($eq.num.intParse(mark.slice(0, digits), 'int', undefined, true) + 1 | 0)) + mark.slice(digits);
        }
        if (MarkdownLanguage.isTask(before, text)) {
            mark += '[ ] ';
            text = MarkdownLanguage.pastSpace(before, text + 3 | 0);
        }
        return text === before.length ? null : quoted + mark;
    }

    static headingOf(line: string) {
        let text = MarkdownLanguage.pastSpace(line, 0);
        let level = 0;
        while (level < 7 && (text + level | 0) < line.length && line[text + level | 0] === '#') level = level + 1 | 0;
        return (level > 0 && level < 7) && ((text + level | 0) === line.length || $eq.text.isWhiteSpace(line[text + level | 0])) ? level : 0;
    }

    static after(line: string, state: number) {
        let after = MarkdownLanguage.afterBlocks(line, state);
        let text = ((state === MarkdownLanguage.stateFirst || state === MarkdownLanguage.stateText) || state === MarkdownLanguage.stateComment) && after === MarkdownLanguage.stateText;
        if (!text || state !== MarkdownLanguage.stateComment && !$eq.text.contains(line, '<!--', 'ordinal')) return after;
        return MarkdownLanguage.text(line, state === MarkdownLanguage.stateComment, []);
    }

    static afterBlocks(line: string, state: number) {
        let text = MarkdownLanguage.pastSpace(line, 0);
        if (state === MarkdownLanguage.stateFirst && $eq.text.trimEnd(line) === '---') return MarkdownLanguage.stateFrontMatter;
        if (state === MarkdownLanguage.stateFrontMatter) return (($0) => ($0 === '---' || $0 === '...'))($eq.text.trimEnd(line)) ? MarkdownLanguage.stateText : state;
        if (state < MarkdownLanguage.stateFence) text = MarkdownLanguage.pastItems(line, text);
        let marks = MarkdownLanguage.marksOf(line, text);
        if (state >= MarkdownLanguage.stateFence) {
            let closes = marks > 0 && line[text] === '~' === (state % 2 === 1) && marks >= Math.trunc((state - MarkdownLanguage.stateFence | 0) / 2) && MarkdownLanguage.pastSpace(line, text + marks | 0) === line.length;
            return closes ? MarkdownLanguage.stateText : state;
        }
        if (marks === 0 || state === MarkdownLanguage.stateComment) return MarkdownLanguage.stateText;
        if (line[text] === '`' && $eq.text.indexOfChar(line, '`', text + marks | 0) >= 0) return MarkdownLanguage.stateText;
        return (MarkdownLanguage.stateFence + Math.imul(marks, 2) | 0) + (line[text] === '~' ? 1 : 0) | 0;
    }

    static isFence(state: number) {
        return state >= MarkdownLanguage.stateFence;
    }

    static holding(state: number, language: any) {
        let $n1: CodeState; 
        return ($n1 = new CodeState(state), $n1.inside = language, $n1);
    }

    fenceLanguage(line: string, start: number) {
        while (start < line.length && (($0) => ($0 === '{' || $0 === '.'))(line[start])) start = start + 1 | 0;
        let end = start;
        while (end < line.length && !$eq.text.isWhiteSpace(line[end]) && (($0) => !((($0 === '}' || $0 === ',') || $0 === ':')))(line[end])) end = end + 1 | 0;
        let language = CodeLanguages.for(line.slice(start, end));
        return !(language instanceof MarkdownLanguage) ? language : this._held ? CodeLanguages.plainText : MarkdownLanguage.held;
    }

    static marksOf(line: string, index: number) {
        if (index >= line.length || (($0) => !(($0 === '`' || $0 === '~')))(line[index])) return 0;
        let marks = MarkdownLanguage.runOf(line, index);
        return marks < 3 ? 0 : marks;
    }

    static runOf(line: string, index: number) {
        let end = index;
        while (end < line.length && line[end] === line[index]) end = end + 1 | 0;
        return end - index | 0;
    }

    static isRule(line: string, index: number) {
        if (index >= line.length || (($0) => !(((($0 === '-' || $0 === '*') || $0 === '_') || $0 === '=')))(line[index])) return false;
        let marks = 0;
        for (let i = index; i < line.length; i = i + 1 | 0) {
            if (line[i] === line[index]) marks = marks + 1 | 0; else if (!$eq.text.isWhiteSpace(line[i])) return false;
        }
        return marks >= 3;
    }

    static itemEnd(line: string, index: number) {
        let end = index;
        while (end < line.length && end < (index + 9 | 0) && /^[0-9]$/.test(line[end])) end = end + 1 | 0;
        if (end >= line.length || !(end > index ? (($0) => ($0 === '.' || $0 === ')'))(line[end]) : (($0) => (($0 === '-' || $0 === '*') || $0 === '+'))(line[end]))) return index;
        return (end + 1 | 0) === line.length || $eq.text.isWhiteSpace(line[end + 1 | 0]) ? end + 1 | 0 : index;
    }

    static pastItems(line: string, index: number) {
        for (let item = MarkdownLanguage.itemEnd(line, index); item > index; item = MarkdownLanguage.itemEnd(line, index)) index = MarkdownLanguage.pastSpace(line, item);
        return index;
    }

    static isTask(line: string, index: number) {
        return (index + 2 | 0) < line.length && line[index] === '[' && (($0) => (($0 === ' ' || $0 === 'x') || $0 === 'X'))(line[index + 1 | 0]) && line[index + 2 | 0] === ']' && ((index + 3 | 0) === line.length || $eq.text.isWhiteSpace(line[index + 3 | 0]));
    }

    static inline(line: string, i: number, commented: boolean, into: CodeToken[]) {
        let missing: Set<number> = $eq.collections.hashSet<number>();
        while (i < line.length) {
            if (commented) {
                let close = $eq.text.indexOf(line, '-->', i, 'ordinal');
                let after = close < 0 ? line.length : close + 3 | 0;
                MarkdownLanguage.add(into, i, after - i | 0, 'comment');
                if (close < 0) return true;
                commented = false;
                i = after;
                continue;
            }
            let c = line[i];
            if (c === '\\') {
                i = i + 2 | 0;
                continue;
            }
            if (c === '|') {
                MarkdownLanguage.add(into, i, 1, 'punctuation');
                i = i + 1 | 0;
                continue;
            }
            if (((c === '`' || c === '*') || c === '_')) {
                let run = MarkdownLanguage.runOf(line, i);
                let end = c === '`' || MarkdownLanguage.opens(line, i, run) ? MarkdownLanguage.runEnd(line, i + run | 0, c, run, missing) : -1;
                if (end >= 0) MarkdownLanguage.add(into, i, end - i | 0, c === '`' ? 'string' : run === 1 ? 'emphasis' : 'strong');
                i = end < 0 ? i + run | 0 : end;
                continue;
            }
            if (c === '[') {
                let close = MarkdownLanguage.next(line, i, ']', missing);
                let address = close < 0 || (close + 1 | 0) >= line.length ? '\u0000' : line[close + 1 | 0];
                let end = address === '(' ? MarkdownLanguage.next(line, close + 1 | 0, ')', missing) : address === '[' ? MarkdownLanguage.next(line, close + 1 | 0, ']', missing) : -1;
                if (end < 0 && address !== ':') {
                    i = i + 1 | 0;
                    continue;
                }
                MarkdownLanguage.add(into, i, 1, 'punctuation');
                MarkdownLanguage.add(into, i + 1 | 0, (close - i | 0) - 1 | 0, 'function');
                MarkdownLanguage.add(into, close, 2, 'punctuation');
                i = close + 2 | 0;
                if (address === ':') continue;
                MarkdownLanguage.add(into, i, end - i | 0, 'string');
                MarkdownLanguage.add(into, end, 1, 'punctuation');
                i = end + 1 | 0;
                continue;
            }
            if (c === '<') {
                if ($eq.text.compareRangeBy(line, i, '<!--', 0, 4, 'ordinal') === 0) {
                    MarkdownLanguage.add(into, i, 4, 'comment');
                    commented = true;
                    i = i + 4 | 0;
                    if (i === line.length) return true;
                    continue;
                }
                let tag = (i + 1 | 0) < line.length && ((/^\p{L}$/u.test(line[i + 1 | 0])) || line[i + 1 | 0] === '/') ? MarkdownLanguage.next(line, i, '>', missing) : -1;
                if (tag < 0) {
                    i = i + 1 | 0;
                    continue;
                }
                let name = i + 1 | 0;
                while (name < tag && (($0) => !(($0 === ':' || $0 === '@')))(line[name]) && !$eq.text.isWhiteSpace(line[name])) name = name + 1 | 0;
                if ((($0) => ($0 === ':' || $0 === '@'))(line[name])) MarkdownLanguage.add(into, i, (tag + 1 | 0) - i | 0, 'string'); else {
                    let tokens: CodeToken[] = [];
                    CodeLanguages.html.tokenize(line.slice(i, tag + 1 | 0), CodeState.start, tokens);
                    for (const token of $eq.collections.listWalk(tokens)) $eq.collections.listAdd(into, $eq.withPatch(token, { start: token.start + i | 0 }));
                }
                i = tag + 1 | 0;
                continue;
            }
            if (c === 'h' && MarkdownLanguage.isAddress(line, i)) {
                let end = i;
                while (end < line.length && !$eq.text.isWhiteSpace(line[end]) && (($0) => !(((($0 === ')' || $0 === '>') || $0 === '|') || $0 === '"')))(line[end])) end = end + 1 | 0;
                MarkdownLanguage.add(into, i, end - i | 0, 'string');
                i = end;
                continue;
            }
            i = i + 1 | 0;
        }
        return commented;
    }

    static opens(line: string, index: number, run: number) {
        let next = index + run | 0;
        if (next >= line.length || $eq.text.isWhiteSpace(line[next])) return false;
        return line[index] === '*' || index === 0 || !CodeDocument.isWordChar(line[index - 1 | 0]);
    }

    static runEnd(line: string, from: number, mark: string, run: number, missing: Set<number>) {
        let key = Math.imul(run, 4) + (mark === '`' ? 0 : mark === '*' ? 1 : 2) | 0;
        if (missing.has(key)) return -1;
        for (let i = from; i < line.length; i = i + 1 | 0) {
            if (line[i] === '\\' && mark !== '`') {
                i = i + 1 | 0;
                continue;
            }
            if (line[i] !== mark) continue;
            let length = MarkdownLanguage.runOf(line, i);
            let closes = length === run && (mark === '`' || !$eq.text.isWhiteSpace(line[i - 1 | 0])) && (mark !== '_' || (i + length | 0) === line.length || !CodeDocument.isWordChar(line[i + length | 0]));
            if (closes) return i + length | 0;
            i = i + (length - 1 | 0) | 0;
        }
        $eq.collections.setAdd(missing, key);
        return -1;
    }

    static next(line: string, from: number, mark: string, missing: Set<number>) {
        let key = -mark.charCodeAt(0) | 0;
        if (missing.has(key)) return -1;
        let next = $eq.text.indexOfChar(line, mark, from + 1 | 0);
        if (next < 0) $eq.collections.setAdd(missing, key);
        return next;
    }

    static isAddress(line: string, index: number) {
        return (index === 0 || !CodeDocument.isWordChar(line[index - 1 | 0])) && ($eq.text.compareRangeBy(line, index, 'https://', 0, 8, 'ordinal') === 0 || $eq.text.compareRangeBy(line, index, 'http://', 0, 7, 'ordinal') === 0);
    }

    static pastSpace(line: string, index: number) {
        return CodeLineScan$pastSpace(line, index);
    }

    static add(into: CodeToken[], start: number, length: number, kind: $CodeTokenKindValue) {
        return CodeTokenLayer$add(into, start, length, kind);
    }

    get keywords(): string[] {
        return [];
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

    toString(): string {
        return 'eQuantic.UI.Code.MarkdownLanguage';
    }
}

