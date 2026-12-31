import { $CodeTokenKindValue, $eq } from "../runtime-exports";
import { CodeDocument } from "./CodeDocument";
import { CodeLanguageRules } from "./CodeLanguageRules";
import { CodeStringStart } from "./CodeStringStart";
import { CodeToken } from "./CodeToken";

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

    get hasVerbatimStrings(): boolean {
        return false;
    }

    get hasTemplateStrings(): boolean {
        return false;
    }

    get hasRawStrings(): boolean {
        return false;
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

    tokenize(line: string, state: number, into: CodeToken[]) {
        return this.scan(line, 0, state, 0, into)[1];
    }

    scan(line: string, from: number, state: number, depth: number, into: CodeToken[]): [number, number, number] {
        let i = from;
        let divided = from;
        if (CurlyBraceLanguage.commentDepth(state) > 0) {
            let inside: any; 
            [i, inside] = this.comment(line, i, i, CurlyBraceLanguage.commentDepth(state), into);
            if (inside !== CurlyBraceLanguage.stateNormal) return [i, inside, depth];
        } else if (state !== CurlyBraceLanguage.stateNormal) {
            let end: any; 
            [end, depth] = this.endOf(line, i, state, depth);
            let inside: any; 
            [i, inside] = this.literal(line, i, end, state, into);
            if (inside !== CurlyBraceLanguage.stateNormal) return [i, inside, depth];
        }
        while (i < line.length) {
            let c = line[i];
            if ($eq.text.isWhiteSpace(c)) {
                i = i + 1 | 0;
                continue;
            }
            if (this.leavesAt(line, i)) return [i, CurlyBraceLanguage.stateNormal, depth];
            if (this.opensLineComment(line, i)) {
                let end = this.lineCommentEnd(line, i);
                CurlyBraceLanguage.add(into, i, end - i | 0, 'comment');
                i = end;
                continue;
            }
            if (c === '/' && (i + 1 | 0) < line.length && line[i + 1 | 0] === '*') {
                let inside: any; 
                [i, inside] = this.comment(line, i, i + 2 | 0, 1, into);
                if (inside !== CurlyBraceLanguage.stateNormal) return [i, inside, depth];
                continue;
            }
            if (this.hasRegexLiterals && c === '/' && i >= divided && depth < CurlyBraceLanguage.mostNested && CurlyBraceLanguage.aValueStartsAfter(line, into, into.length - 1 | 0)) {
                let close = CurlyBraceLanguage.regexClose(line, i + 1 | 0);
                let end = close < 0 ? -1 : CurlyBraceLanguage.regexEnd(line, close + 1 | 0);
                if (close < 0) depth = CurlyBraceLanguage.mostNested; else if (end < 0) divided = close; else {
                    CurlyBraceLanguage.add(into, i, end - i | 0, 'string');
                    i = end;
                    continue;
                }
            }
            let opened: any; 
            if ((opened = this.stringAt(line, i)) != null) {
                let end: any; 
                [end, depth] = this.endOf(line, opened.textStart, opened.state, depth);
                let inside: any; 
                [i, inside] = this.literal(line, i, end, opened.state, into);
                if (inside !== CurlyBraceLanguage.stateNormal) return [i, inside, depth];
                continue;
            }
            if ((/^\p{Nd}$/u.test(c))) {
                let end = this.scanNumber(line, i);
                CurlyBraceLanguage.add(into, i, end - i | 0, 'number');
                i = end;
                continue;
            }
            let word = this.wordEnd(line, i);
            if (word > i) {
                let said = this.textFollows(line, i, word);
                CurlyBraceLanguage.add(into, i, word - i | 0, this.wordKind(line.slice(i, word), line, said ? line.length : word));
                i = word;
                if (!said) continue;
                i = CurlyBraceLanguage.pastSpace(line, word);
                if (i >= line.length) continue;
                let inside: any; 
                [i, inside] = this.literal(line, i, this.stringEnd(line, i, CurlyBraceLanguage.stateText, depth), CurlyBraceLanguage.stateText, into);
                if (inside !== CurlyBraceLanguage.stateNormal) return [i, inside, depth];
                continue;
            }
            let attribute = depth < CurlyBraceLanguage.mostNested ? this.attributeEnd(line, i) : i;
            if (attribute < 0) depth = CurlyBraceLanguage.mostNested;
            if (attribute > i) {
                CurlyBraceLanguage.add(into, i, attribute - i | 0, 'attribute');
                i = attribute;
                continue;
            }
            CurlyBraceLanguage.add(into, i, 1, CurlyBraceLanguage.punctuation.has(c) ? 'punctuation' : 'operator');
            i = i + 1 | 0;
        }
        return [i, CurlyBraceLanguage.stateNormal, depth];
    }

    comment(line: string, start: number, from: number, depth: number, into: CodeToken[]): [number, number] {
        let i = from;
        while ((i + 1 | 0) < line.length) {
            if (line[i] === '*' && line[i + 1 | 0] === '/') {
                i = i + 2 | 0;
                depth = depth - 1 | 0;
                if (depth > 0) continue;
                CurlyBraceLanguage.add(into, start, i - start | 0, 'comment');
                return [i, CurlyBraceLanguage.stateNormal];
            }
            if (this.nestsBlockComments && line[i] === '/' && line[i + 1 | 0] === '*') {
                i = i + 2 | 0;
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

    endOf(line: string, from: number, state: number, depth: number): [number, number] {
        let end = this.stringEnd(line, from, state, depth);
        return end >= 0 || depth === CurlyBraceLanguage.mostNested ? [end, depth] : [this.stringEnd(line, from, state, CurlyBraceLanguage.mostNested), CurlyBraceLanguage.mostNested];
    }

    literal(line: string, start: number, end: number, state: number, into: CodeToken[]): [number, number] {
        if (end < 0) {
            CurlyBraceLanguage.add(into, start, line.length - start | 0, 'string');
            return [line.length, this.spansLines(line, state) ? state : CurlyBraceLanguage.stateNormal];
        }
        CurlyBraceLanguage.add(into, start, end - start | 0, 'string');
        return [end, CurlyBraceLanguage.stateNormal];
    }

    stringAt(line: string, index: number) {
        let c = line[index];
        let prefixed: any; 
        if (this.hasVerbatimStrings && (c === '$' || c === '@') && (prefixed = CurlyBraceLanguage.prefixedString(line, index)) != null) {
            let run = CurlyBraceLanguage.quotesAt(line, prefixed[0]);
            if (this.hasRawStrings && !prefixed[1] && run >= 3) return new CodeStringStart(prefixed[0] + run | 0, CurlyBraceLanguage.stateRawString + run | 0);
            return new CodeStringStart(prefixed[0] + 1 | 0, prefixed[1] ? CurlyBraceLanguage.stateMultilineString : CurlyBraceLanguage.stateQuoted);
        }
        if (this.hasTemplateStrings && c === '`') return new CodeStringStart(index + 1 | 0, CurlyBraceLanguage.stateMultilineString);
        if (this.hasRawStrings && c === '"' && CurlyBraceLanguage.quotesAt(line, index) >= 3) {
            let quotes = CurlyBraceLanguage.quotesAt(line, index);
            return new CodeStringStart(index + quotes | 0, CurlyBraceLanguage.stateRawString + quotes | 0);
        }
        if (c === '"') return new CodeStringStart(index + 1 | 0, CurlyBraceLanguage.stateQuoted);
        return c === '\'' ? new CodeStringStart(index + 1 | 0, CurlyBraceLanguage.stateSingleQuoted) : null;
    }

    stringEnd(line: string, from: number, state: number, depth: number) {
        return (() => { const $s = state; if ($s === CurlyBraceLanguage.stateQuoted) return this.scanQuoted(line, from, '"', depth); if ($s === CurlyBraceLanguage.stateSingleQuoted) return this.scanQuoted(line, from, '\'', depth); if ($s === CurlyBraceLanguage.stateMultilineString) return this.hasTemplateStrings ? this.scanQuoted(line, from, '`', depth) : CurlyBraceLanguage.scanVerbatim(line, from); if ($s === CurlyBraceLanguage.stateText) return -1; return this.closeRaw(line, from, state - CurlyBraceLanguage.stateRawString | 0, depth); })();
    }

    expressionEnd(_line: string, index: number, _quote: string, _depth: number) {
        return index;
    }

    pastExpression(line: string, index: number, quote: string, depth: number) {
        return depth < CurlyBraceLanguage.mostNested ? this.expressionEnd(line, index, quote, depth) : index;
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
        return line[index] === '/' && (index + 1 | 0) < line.length && line[index + 1 | 0] === '/';
    }

    lineCommentEnd(line: string, _index: number) {
        return line.length;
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
        return this.balancedEnd(line, index + 1 | 0, '[', ']', 0);
    }

    balancedEnd(line: string, from: number, open: string, close: string, depth: number) {
        let opened = 1;
        for (let i = from; i < line.length; i = i + 1 | 0) {
            let text: any; 
            if ((text = this.stringAt(line, i)) != null) {
                let end = this.stringEnd(line, text.textStart, text.state, depth + 1 | 0);
                if (end < 0) return -1;
                i = end - 1 | 0;
            } else if (line[i] === open) opened = opened + 1 | 0; else if (line[i] === close && (opened = opened - 1 | 0) === 0) return i + 1 | 0;
        }
        return -1;
    }

    wordKind(word: string, line: string, afterIndex: number) {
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

    static prefixedString(line: string, start: number): [number, boolean] | null {
        let verbatim = false;
        let i = start;
        while (i < line.length && i < (start + CurlyBraceLanguage.mostMarks | 0) && (line[i] === '$' || line[i] === '@')) {
            if (line[i] === '@') {
                if (verbatim) return null;
                verbatim = true;
            }
            i = i + 1 | 0;
        }
        return i < line.length && line[i] === '"' ? [i, verbatim] : null;
    }

    static add(into: CodeToken[], start: number, length: number, kind: $CodeTokenKindValue) {
        if (length <= 0) return;
        if (into.length > 0 && into[into.length - 1].kind === kind && into[into.length - 1].end === start) {
            $eq.collections.listSet(into, into.length - 1, $eq.withPatch(into[into.length - 1], { length: into[into.length - 1].length + length | 0 }));
            return;
        }
        $eq.collections.listAdd(into, new CodeToken(start, length, kind));
    }

    scanQuoted(line: string, from: number, quote: string, depth: number) {
        for (let i = from; i < line.length; i = i + 1 | 0) {
            if (line[i] === '\\') {
                i = i + 1 | 0;
                continue;
            }
            if (line[i] === quote) return i + 1 | 0;
            let past = this.pastExpression(line, i, quote, depth);
            if (past < 0) return -1;
            if (past > i) i = past - 1 | 0;
        }
        return -1;
    }

    literalEnd(line: string, index: number) {
        let text: any; 
        if (!((text = this.stringAt(line, index)) != null)) return index;
        let end = this.stringEnd(line, text.textStart, text.state, 0);
        return end < 0 ? line.length : end;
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

    static repeats(line: string, index: number, mark: string, times: number) {
        return CurlyBraceLanguage.countOf(line, index, mark, times) === times;
    }

    closeRaw(line: string, from: number, quotes: number, depth: number) {
        for (let i = from; i < line.length; i = i + 1 | 0) {
            if (line[i] !== '"') {
                let past = this.pastExpression(line, i, '"', depth);
                if (past < 0) return -1;
                if (past > i) i = past - 1 | 0;
                continue;
            }
            let run = CurlyBraceLanguage.quotesAt(line, i);
            if (run >= quotes) return i + run | 0;
            i = i + (run - 1 | 0) | 0;
        }
        return -1;
    }

    static scanVerbatim(line: string, from: number) {
        for (let i = from; i < line.length; i = i + 1 | 0) {
            if (line[i] !== '"') continue;
            if ((i + 1 | 0) < line.length && line[i + 1 | 0] === '"') {
                i = i + 1 | 0;
                continue;
            }
            return i + 1 | 0;
        }
        return -1;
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

    static scanTripleQuoted(line: string, from: number) {
        for (let i = from; i < line.length; i = i + 1 | 0) {
            if (line[i] === '\\') {
                i = i + 1 | 0;
                continue;
            }
            if (CurlyBraceLanguage.repeats(line, i, '"', 3)) return i + 3 | 0;
        }
        return -1;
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
        while (index < line.length && $eq.text.isWhiteSpace(line[index])) index = index + 1 | 0;
        return index;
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

    toString(): string {
        return 'eQuantic.UI.Code.CurlyBraceLanguage';
    }
}

