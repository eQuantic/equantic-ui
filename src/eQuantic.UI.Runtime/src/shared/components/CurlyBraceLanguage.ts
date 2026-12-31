import { $CodeTokenKindValue, $eq } from "../runtime-exports";
import { CodeDocument } from "./CodeDocument";
import { CodeLanguageRules } from "./CodeLanguageRules";
import { CodeLineScan$pastSpace } from "./CodeLineScan$pastSpace";
import { CodeState } from "./CodeState";
import { CodeStringStart } from "./CodeStringStart";
import { CodeStringStop } from "./CodeStringStop";
import { CodeToken } from "./CodeToken";
import { CodeTokenLayer$add } from "./CodeTokenLayer$add";

export abstract class CurlyBraceLanguage {
    static $interfaces = ['eQuantic.UI.Code.ICodeLanguage'];

    constructor() {
        this.$rules = CurlyBraceLanguage.sharedRules;
        this.$constantWords = $eq.collections.hashSetOf<string>(['false', 'null', 'true']);
    }

    $rules!: CodeLanguageRules;
    $constantWords!: Set<string>;
    _keywords: string[] | null = null;
    static stateNormal: number = 0;
    static stateBlockComment: number = 1;
    static stateMultilineString: number = 2;
    static stateQuoted: number = 3;
    static stateSingleQuoted: number = 4;
    static stateText: number = 6;
    static stateRawString: number = 16;
    static mostNested: number = 16;
    static mostMarks: number = 255;
    abstract name: string;

    get rules(): CodeLanguageRules {
        return this.$rules;
    }

    set rules(value: CodeLanguageRules) {
        this.$rules = value;
    }

    abstract reservedWords: Set<string>;
    abstract typeWords: Set<string>;

    get constantWords(): Set<string> {
        return this.$constantWords;
    }

    set constantWords(value: Set<string>) {
        this.$constantWords = value;
    }

    get softWords(): Set<string> {
        return CurlyBraceLanguage.noWords;
    }

    get keywords(): string[] {
        return this._keywords ?? (this._keywords = $eq.linq.toArray($eq.query.defer(($src) => [...new Set($src)], $eq.query.concat($eq.query.concat($eq.query.concat(this.reservedWords, this.softWords), this.typeWords), this.constantWords))));
    }

    get hasBracketAttributes(): boolean {
        return false;
    }

    get hasAtDecorators(): boolean {
        return false;
    }

    get hasRegexLiterals(): boolean {
        return false;
    }

    get nestsBlockComments(): boolean {
        return false;
    }

    get digitSeparator(): string {
        return '_';
    }

    get expressionClose(): string {
        return '}';
    }

    static $slots: any = null;
    static $failure: any = null;

    static $init(): any {
        if (CurlyBraceLanguage.$slots === null) {
            if (CurlyBraceLanguage.$failure !== null) throw CurlyBraceLanguage.$failure;
            let $slots: any = CurlyBraceLanguage.$slots = {};
            try {
                $slots.sharedRules = null;
                $slots.noWords = null;
                $slots.operatorWords = null;
                $slots.punctuation = null;
                $slots.sharedRules = (() => { let $n0: CodeLanguageRules; return ($n0 = new CodeLanguageRules(), $n0.lineComment = '//', $n0.blockComment = ['/*', '*/'], $n0); })();
                $slots.noWords = $eq.collections.hashSetOf<string>([]);
                $slots.operatorWords = $eq.collections.hashSetOf<string>(['and', 'as', 'in', 'instanceof', 'is', 'or', 'to', 'until', 'xor']);
                $slots.punctuation = $eq.collections.hashSetOf<string>(['(', ')', '[', ']', '{', '}', ',', ';', '.', ':']);
            } catch ($error) {
                CurlyBraceLanguage.$slots = null;
                throw CurlyBraceLanguage.$failure = $eq.exceptions.typeInitialization('eQuantic.UI.Code.CurlyBraceLanguage', $error);
            }
        }
        return CurlyBraceLanguage.$slots;
    }

    static get sharedRules(): CodeLanguageRules {
        return CurlyBraceLanguage.$init().sharedRules;
    }

    static set sharedRules(value: CodeLanguageRules) {
        CurlyBraceLanguage.$init().sharedRules = value;
    }

    static get noWords(): Set<string> {
        return CurlyBraceLanguage.$init().noWords;
    }

    static set noWords(value: Set<string>) {
        CurlyBraceLanguage.$init().noWords = value;
    }

    static get operatorWords(): Set<string> {
        return CurlyBraceLanguage.$init().operatorWords;
    }

    static set operatorWords(value: Set<string>) {
        CurlyBraceLanguage.$init().operatorWords = value;
    }

    static get punctuation(): Set<string> {
        return CurlyBraceLanguage.$init().punctuation;
    }

    static set punctuation(value: Set<string>) {
        CurlyBraceLanguage.$init().punctuation = value;
    }

    tokenize(line: string, state: CodeState, into: CodeToken[]) {
        return this.afterLine(line, this.scan(line, 0, state, true, into)[1]);
    }

    scan(line: string, from: number, state: CodeState, looks: boolean, into: CodeToken[]): [number, CodeState, boolean] {
        let i = from;
        let marks = this.rules.blockComment;
        let divided = from;
        while (i < line.length) {
            if (CurlyBraceLanguage.commentDepth(state.value) > 0) {
                let inside: any; 
                [i, inside] = this.comment(line, i, i, CurlyBraceLanguage.commentDepth(state.value), into);
                state = CurlyBraceLanguage.in(state, inside);
                continue;
            }
            if (state.value !== CurlyBraceLanguage.stateNormal) {
                [i, state] = this.text(line, i, i, state.value, CurlyBraceLanguage.in(state, CurlyBraceLanguage.stateNormal), into);
                continue;
            }
            let c = line[i];
            if ($eq.text.isWhiteSpace(c)) {
                i = i + 1 | 0;
                continue;
            }
            let text: any; 
            if ((text = state.around) != null) {
                let past = c === this.expressionClose && !state.open.includes(CurlyBraceLanguage.openingOf(c)) ? this.expressionEnd(line, i, text.value) : i;
                if (past > i) {
                    CurlyBraceLanguage.add(into, i, past - i | 0, 'punctuation');
                    i = past;
                    state = text;
                    continue;
                }
                past = state.open.length === 0 ? this.expressionTail(line, i) : i;
                if (past > i) {
                    CurlyBraceLanguage.add(into, i, past - i | 0, 'string');
                    i = past;
                    continue;
                }
                state = CurlyBraceLanguage.bracketed(state, c);
            } else if (this.leavesAt(line, i)) return [i, state, looks];
            if (this.opensLineComment(line, i)) {
                let end = this.lineCommentEnd(line, i);
                CurlyBraceLanguage.add(into, i, end - i | 0, 'comment');
                i = end;
                continue;
            }
            let comment: any; 
            if ((comment = marks) != null && CurlyBraceLanguage.startsAt(line, i, comment[0])) {
                let inside: any; 
                [i, inside] = this.comment(line, i, i + comment[0].length | 0, 1, into);
                state = CurlyBraceLanguage.in(state, inside);
                continue;
            }
            if (this.hasRegexLiterals && c === '/' && i >= divided && looks && CurlyBraceLanguage.aValueStartsAfter(line, into, into.length - 1 | 0)) {
                let close = CurlyBraceLanguage.regexClose(line, i + 1 | 0);
                let end = close < 0 ? -1 : CurlyBraceLanguage.regexEnd(line, close + 1 | 0);
                if (close < 0) looks = false; else if (end < 0) divided = close; else {
                    CurlyBraceLanguage.add(into, i, end - i | 0, 'string');
                    i = end;
                    continue;
                }
            }
            let opened: any; 
            if ((opened = this.stringAt(line, i)) != null) {
                [i, state] = this.text(line, i, opened.textStart, opened.state, state, into);
                continue;
            }
            let number = this.numberEnd(line, i);
            if (number > i) {
                CurlyBraceLanguage.add(into, i, number - i | 0, 'number');
                i = number;
                continue;
            }
            let word = this.wordEnd(line, i);
            if (word > i) {
                let said = this.textFollows(line, i, word);
                CurlyBraceLanguage.add(into, i, word - i | 0, this.wordKind(line.slice(i, word), line, said ? line.length : word));
                i = word;
                if (!said) continue;
                i = CurlyBraceLanguage.pastSpace(line, word);
                if (i < line.length) [i, state] = this.text(line, i, i, CurlyBraceLanguage.stateText, state, into);
                continue;
            }
            let attribute = looks ? this.attributeEnd(line, i) : i;
            if (attribute < 0) looks = false;
            if (attribute > i) {
                CurlyBraceLanguage.add(into, i, attribute - i | 0, 'attribute');
                i = attribute;
                continue;
            }
            CurlyBraceLanguage.add(into, i, 1, CurlyBraceLanguage.punctuation.has(c) ? 'punctuation' : 'operator');
            i = i + 1 | 0;
        }
        return [i, state, looks];
    }

    afterLine(line: string, state: CodeState) {
        let ended: CodeState | null = null;
        let text = state.value !== CurlyBraceLanguage.stateNormal && CurlyBraceLanguage.commentDepth(state.value) === 0 ? state : state.around;
        while (!(text == null)) {
            if (!this.spansLines(line, text.value)) ended = text;
            text = text.around;
        }
        return ended == null ? state : CurlyBraceLanguage.in(ended, CurlyBraceLanguage.stateNormal);
    }

    static in(state: CodeState, value: number) {
        return state.value === value ? state : state.around == null ? CodeState.fromInt(value) : $eq.withPatch(state, { value: value });
    }

    text(line: string, start: number, from: number, value: number, code: CodeState, into: CodeToken[]): [number, CodeState] {
        let expressions = CurlyBraceLanguage.holdsAnother(code);
        for (let stop: any; (stop = this.stringStop(line, from, value, expressions)) != null;) {
            if (stop.kind === 'closes') {
                CurlyBraceLanguage.add(into, start, stop.past - start | 0, 'string');
                return [stop.past, code];
            }
            CurlyBraceLanguage.add(into, start, stop.at - start | 0, 'string');
            if (stop.kind === 'opens') {
                CurlyBraceLanguage.add(into, stop.at, stop.past - stop.at | 0, 'punctuation');
                let $n1: CodeState; 
                return [stop.past, ($n1 = new CodeState(CurlyBraceLanguage.stateNormal), $n1.around = CurlyBraceLanguage.in(code, value), $n1)];
            }
            CurlyBraceLanguage.add(into, stop.at, stop.past - stop.at | 0, this.wordKind(line.slice(stop.at, stop.past), line, stop.past));
            start = stop.past;
            from = stop.past;
        }
        CurlyBraceLanguage.add(into, start, line.length - start | 0, 'string');
        return [line.length, CurlyBraceLanguage.in(code, value)];
    }

    static holdsAnother(code: CodeState) {
        let depth = 0;
        for (let text = code.around; !(text == null); text = text.around) depth = depth + 1 | 0;
        return depth < CurlyBraceLanguage.mostNested;
    }

    static bracketed(state: CodeState, c: string) {
        if (((c === '(' || c === '[') || c === '{')) return state.open.length < CurlyBraceLanguage.mostMarks ? $eq.withPatch(state, { open: state.open + c }) : state;
        let last = ((c === ')' || c === ']') || c === '}') ? state.open.lastIndexOf(CurlyBraceLanguage.openingOf(c)) : -1;
        return last < 0 ? state : $eq.withPatch(state, { open: state.open.slice(0, last) });
    }

    static openingOf(close: string) {
        return close === ')' ? '(' : close === ']' ? '[' : '{';
    }

    comment(line: string, start: number, from: number, depth: number, into: CodeToken[]): [number, number] {
        let i = from;
        let [open, close] = this.rules.blockComment ?? ['', ''];
        while (close.length > 0 && (i + close.length | 0) <= line.length) {
            if (CurlyBraceLanguage.startsAt(line, i, close)) {
                i = i + close.length | 0;
                depth = depth - 1 | 0;
                if (depth > 0) continue;
                CurlyBraceLanguage.add(into, start, i - start | 0, 'comment');
                return [i, CurlyBraceLanguage.stateNormal];
            }
            if (this.nestsBlockComments && CurlyBraceLanguage.startsAt(line, i, open)) {
                i = i + open.length | 0;
                depth = depth + 1 | 0;
                continue;
            }
            i = i + 1 | 0;
        }
        CurlyBraceLanguage.add(into, start, line.length - start | 0, 'comment');
        return [line.length, depth === 1 ? CurlyBraceLanguage.stateBlockComment : -depth | 0];
    }

    static commentDepth(state: number) {
        return state === CurlyBraceLanguage.stateBlockComment ? 1 : state < 0 ? -state | 0 : 0;
    }

    stringAt(line: string, index: number) {
        if (line[index] === '"') return new CodeStringStart(index + 1 | 0, CurlyBraceLanguage.stateQuoted);
        return line[index] === '\'' ? new CodeStringStart(index + 1 | 0, CurlyBraceLanguage.stateSingleQuoted) : null;
    }

    stringStop(line: string, from: number, state: number, expressions: boolean) {
        return state === CurlyBraceLanguage.stateText ? null : this.scanQuoted(line, from, state === CurlyBraceLanguage.stateSingleQuoted ? '\'' : '"', state, expressions);
    }

    expressionStart(_line: string, index: number, _state: number) {
        return index;
    }

    nameEnd(_line: string, index: number, _state: number) {
        return index;
    }

    heldAt(line: string, index: number, state: number) {
        let past = this.expressionStart(line, index, state);
        if (past > index) return new CodeStringStop(index, past, 'opens');
        past = this.nameEnd(line, index, state);
        return past > index ? new CodeStringStop(index, past, 'names') : null;
    }

    expressionEnd(_line: string, index: number, _state: number) {
        return index + 1 | 0;
    }

    expressionTail(_line: string, index: number) {
        return index;
    }

    spansLines(_line: string, state: number) {
        return state === CurlyBraceLanguage.stateMultilineString || state >= CurlyBraceLanguage.stateRawString;
    }

    leavesAt(_line: string, _index: number) {
        return false;
    }

    textFollows(_line: string, _start: number, _end: number) {
        return false;
    }

    opensLineComment(line: string, index: number) {
        let mark: any; 
        return (mark = this.rules.lineComment) != null && CurlyBraceLanguage.startsAt(line, index, mark);
    }

    lineCommentEnd(line: string, _index: number) {
        return line.length;
    }

    numberEnd(line: string, index: number) {
        return (/^\p{Nd}$/u.test(line[index])) ? this.scanNumber(line, index) : index;
    }

    wordEnd(line: string, index: number) {
        let c = line[index];
        if (!(/^\p{L}$/u.test(c)) && c !== '_' && !(this.hasAtDecorators && c === '@')) return index;
        return CurlyBraceLanguage.wordCharsEnd(line, c === '@' ? index + 1 | 0 : index);
    }

    static wordCharsEnd(line: string, index: number) {
        while (index < line.length && CodeDocument.isWordChar(line[index])) index = index + 1 | 0;
        return index;
    }

    attributeEnd(line: string, index: number) {
        if (!this.hasBracketAttributes || line[index] !== '[' || !CurlyBraceLanguage.isLineHead(line, index)) return index;
        let end = CurlyBraceLanguage.wordCharsEnd(line, index + 1 | 0);
        let word = line.slice(index + 1 | 0, end);
        if (word.length === 0 || (/^\p{Nd}$/u.test(word[0]))) return index;
        return this.reservedWords.has(word) && CurlyBraceLanguage.nextNonSpace(line, end) !== ':' ? index : this.bracketsEnd(line, index);
    }

    bracketsEnd(line: string, index: number) {
        let opened = 0;
        for (let i = index; i < line.length; i = i + 1 | 0) {
            let literal = this.literalEnd(line, i);
            if (literal > i) i = literal - 1 | 0; else if (line[i] === '[') opened = opened + 1 | 0; else if (line[i] === ']' && (opened = opened - 1 | 0) === 0) return i + 1 | 0;
        }
        return -1;
    }

    wordKind(word: string, line: string, afterIndex: number): $CodeTokenKindValue {
        if (word[0] === '$') return 'plain';
        if (word.length > 1 && word[0] === '@') return 'attribute';
        let next = CurlyBraceLanguage.nextNonSpace(line, afterIndex);
        let dot = (afterIndex - word.length | 0) - 1 | 0;
        if (next === '(' && dot >= 0 && line[dot] === '.' && (dot === 0 || line[dot - 1 | 0] !== '.')) return 'function';
        if (this.reservedWords.has(word)) return 'keyword';
        if (this.constantWords.has(word)) return 'constant';
        if (this.typeWords.has(word)) return 'type';
        if (this.softWords.has(word) && CurlyBraceLanguage.introducesAName(line, afterIndex)) return 'keyword';
        if (next === '(') return 'function';
        if (word.length > 0 && (/^\p{Lu}$/u.test(word[0]))) return 'type';
        return 'plain';
    }

    static introducesAName(line: string, index: number) {
        index = CurlyBraceLanguage.pastSpace(line, index);
        if (index >= line.length || !(/^\p{L}$/u.test(line[index])) && line[index] !== '_') return false;
        return !CurlyBraceLanguage.operatorWords.has(line.slice(index, CurlyBraceLanguage.wordCharsEnd(line, index)));
    }

    static add(into: CodeToken[], start: number, length: number, kind: $CodeTokenKindValue) {
        return CodeTokenLayer$add(into, start, length, kind);
    }

    scanQuoted(line: string, from: number, quote: string, state: number, expressions: boolean) {
        for (let i = from; i < line.length; i = i + 1 | 0) {
            if (line[i] === '\\') {
                i = i + 1 | 0;
                continue;
            }
            if (line[i] === quote) return new CodeStringStop(i, i + 1 | 0, 'closes');
            let held: any; 
            if (expressions && (held = this.heldAt(line, i, state)) != null) return held;
        }
        return null;
    }

    scanHeld(line: string, from: number, state: number) {
        for (let i = from; i < line.length; i = i + 1 | 0) {
            let held: any; 
            if ((held = this.heldAt(line, i, state)) != null) return held;
            if (line[i] === '\\') i = i + 1 | 0;
        }
        return null;
    }

    literalEnd(line: string, index: number) {
        let text: any; 
        if (!((text = this.stringAt(line, index)) != null)) return index;
        return this.stringStop(line, text.textStart, text.state, false)?.past ?? line.length;
    }

    static aValueStartsAfter(line: string, read: CodeToken[], last: number): boolean {
        while (last >= 0 && read[last].kind === 'comment') last = last - 1 | 0;
        if (last < 0) return true;
        let token = read[last];
        if (token.kind === 'keyword') return (($0) => !(($0 === 'this' || $0 === 'super')))(line.slice(token.start, token.end)) && (token.start === 0 || line[token.start - 1 | 0] !== '.' || token.start > 1 && line[token.start - 2 | 0] === '.');
        if (token.kind !== 'operator' && token.kind !== 'punctuation') return false;
        let before = line[token.end - 1 | 0];
        let twice = token.length > 1 ? line[token.end - 2 | 0] : '\u0000';
        return (() => { const $s = before; if (((($s === ')' || $s === ']') || $s === '}') || $s === '<')) return false; if ($s === '>') return twice === '='; if (($s === '+' || $s === '-')) return twice !== before; if ($s === '!') return token.length > 1 || last === 0 || read[last - 1 | 0].end !== token.start || (($0) => ($0 === ')' || $0 === '}'))(line[token.start - 1 | 0]) && token.end < line.length && line[token.end] === '/' || CurlyBraceLanguage.aValueStartsAfter(line, read, last - 1 | 0); return true; })();
    }

    static regexClose(line: string, from: number) {
        let inClass = false;
        for (let i = from; i < line.length; i = i + 1 | 0) {
            if (line[i] === '\\') i = i + 1 | 0; else if (line[i] === '[') inClass = true; else if (line[i] === ']') inClass = false; else if (line[i] === '/' && !inClass) return i;
        }
        return -1;
    }

    static regexEnd(line: string, from: number) {
        let end = from;
        while (end < line.length && (($0) => ((((((($0 === 'd' || $0 === 'g') || $0 === 'i') || $0 === 'm') || $0 === 's') || $0 === 'u') || $0 === 'v') || $0 === 'y'))(line[end])) end = end + 1 | 0;
        if (end < line.length && (CodeDocument.isWordChar(line[end]) || (($0) => ($0 === '$' || $0 === '/'))(line[end]))) return -1;
        let next = CurlyBraceLanguage.pastSpace(line, end);
        if (next >= line.length) return end;
        if ((($0) => (((((($0 === '(' || $0 === '"') || $0 === '\'') || $0 === '`') || $0 === '$') || $0 === '>') || $0 === '-'))(line[next])) return -1;
        if (line[next] === '/') return (next + 1 | 0) < line.length && (($0) => ($0 === '/' || $0 === '*'))(line[next + 1 | 0]) ? end : -1;
        if (!CodeDocument.isWordChar(line[next])) return end;
        return (($0) => ((($0 === 'in' || $0 === 'instanceof') || $0 === 'as') || $0 === 'satisfies'))(line.slice(next, CurlyBraceLanguage.wordCharsEnd(line, next))) ? end : -1;
    }

    static quotesAt(line: string, index: number) {
        return CurlyBraceLanguage.countOf(line, index, '"');
    }

    static countOf(line: string, index: number, mark: string, most: number = 2147483647) {
        let count = 0;
        while (count < most && (index + count | 0) < line.length && line[index + count | 0] === mark) count = count + 1 | 0;
        return count;
    }

    static startsAt(line: string, index: number, mark: string) {
        if ((index + mark.length | 0) > line.length) return false;
        for (let i = 0; i < mark.length; i = i + 1 | 0) if (line[index + i | 0] !== mark[i]) return false;
        return true;
    }

    static repeats(line: string, index: number, mark: string, times: number) {
        return CurlyBraceLanguage.countOf(line, index, mark, times) === times;
    }

    scanRaw(line: string, from: number, quotes: number, state: number, expressions: boolean) {
        for (let i = from; i < line.length; i = i + 1 | 0) {
            if (line[i] === '"') {
                let run = CurlyBraceLanguage.quotesAt(line, i);
                if (run >= quotes) return new CodeStringStop(i, i + run | 0, 'closes');
                i = i + (run - 1 | 0) | 0;
                continue;
            }
            let held: any; 
            if (expressions && (held = this.heldAt(line, i, state)) != null) return held;
        }
        return null;
    }

    scanNumber(line: string, from: number) {
        let i = from;
        if (line[i] === '0' && (i + 1 | 0) < line.length && (line[i + 1 | 0] === 'x' || line[i + 1 | 0] === 'X' || line[i + 1 | 0] === 'b' || line[i + 1 | 0] === 'B')) {
            i = i + 2 | 0;
            while (i < line.length && ((/^[\p{L}\p{Nd}]$/u.test(line[i])) || this.separates(line, i))) i = i + 1 | 0;
            return i;
        }
        while (i < line.length && ((/^\p{Nd}$/u.test(line[i])) || this.separates(line, i))) i = i + 1 | 0;
        if (i < line.length && line[i] === '.' && (i + 1 | 0) < line.length && (/^\p{Nd}$/u.test(line[i + 1 | 0]))) {
            i = i + 1 | 0;
            while (i < line.length && ((/^\p{Nd}$/u.test(line[i])) || this.separates(line, i))) i = i + 1 | 0;
        }
        if (i < line.length && (line[i] === 'e' || line[i] === 'E')) {
            let exponent = i + 1 | 0;
            if (exponent < line.length && (line[exponent] === '+' || line[exponent] === '-')) exponent = exponent + 1 | 0;
            if (exponent < line.length && (/^\p{Nd}$/u.test(line[exponent]))) {
                i = exponent;
                while (i < line.length && (/^\p{Nd}$/u.test(line[i]))) i = i + 1 | 0;
            }
        }
        while (i < line.length && (/^\p{L}$/u.test(line[i]))) i = i + 1 | 0;
        return i;
    }

    separates(line: string, index: number) {
        return line[index] === this.digitSeparator && (this.digitSeparator === '_' || (index + 1 | 0) < line.length && (/^[\p{L}\p{Nd}]$/u.test(line[index + 1 | 0])));
    }

    static quotedNameEnd(line: string, index: number) {
        let close = $eq.text.indexOfChar(line, '`', index + 1 | 0);
        return close < 0 ? index : close + 1 | 0;
    }

    static nextNonSpace(line: string, from: number) {
        let next = CurlyBraceLanguage.pastSpace(line, from);
        return next < line.length ? line[next] : '\u0000';
    }

    static pastSpace(line: string, index: number) {
        return CodeLineScan$pastSpace(line, index);
    }

    static spaceStart(line: string, index: number) {
        while (index > 0 && $eq.text.isWhiteSpace(line[index - 1 | 0])) index = index - 1 | 0;
        return index;
    }

    static isLineHead(line: string, index: number) {
        return CurlyBraceLanguage.spaceStart(line, index) === 0;
    }

    toJSON() {
        return $eq.json(this);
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
        return 'eQuantic.UI.Code.CurlyBraceLanguage';
    }
}

