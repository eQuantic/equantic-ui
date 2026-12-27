import { $eq } from "../runtime-exports";
import { CodeDelimiter$keyOf } from "./CodeDelimiter$keyOf";
import { CodeLanguages } from "./CodeLanguages";
import { CodeState } from "./CodeState";
import { CodeStringStart } from "./CodeStringStart";
import { CodeStringStop } from "./CodeStringStop";
import { CodeToken } from "./CodeToken";
import { CodeTokenLayer$over } from "./CodeTokenLayer$over";
import { CurlyBraceLanguage } from "./CurlyBraceLanguage";

export class PhpLanguage extends CurlyBraceLanguage {
    static $interfaces = ['eQuantic.UI.Code.ICodeLanguage'];

    constructor() {
        const $$$reservedWords$PhpLanguage: Set<string> = $eq.collections.hashSetOf<string>(['abstract', 'and', 'array', 'as', 'break', 'callable', 'case', 'catch', 'class', 'clone', 'const', 'continue', 'declare', 'default', 'die', 'do', 'echo', 'else', 'elseif', 'empty', 'enddeclare', 'endfor', 'endforeach', 'endif', 'endswitch', 'endwhile', 'exit', 'extends', 'final', 'finally', 'fn', 'for', 'foreach', 'from', 'function', 'global', 'goto', 'if', 'implements', 'include', 'include_once', 'instanceof', 'insteadof', 'interface', 'isset', 'list', 'match', 'namespace', 'new', 'or', 'parent', 'print', 'private', 'protected', 'public', 'readonly', 'require', 'require_once', 'return', 'self', 'static', 'switch', 'throw', 'trait', 'try', 'unset', 'use', 'var', 'while', 'xor', 'yield']);
        const $$$softWords$PhpLanguage: Set<string> = $eq.collections.hashSetOf<string>(['enum']);
        const $$$typeWords$PhpLanguage: Set<string> = $eq.collections.hashSetOf<string>(['bool', 'float', 'int', 'iterable', 'mixed', 'never', 'object', 'string', 'void']);
        super();
        if (this.$reservedWords$PhpLanguage === undefined) this.$reservedWords$PhpLanguage = $$$reservedWords$PhpLanguage;
        if (this.$softWords$PhpLanguage === undefined) this.$softWords$PhpLanguage = $$$softWords$PhpLanguage;
        if (this.$typeWords$PhpLanguage === undefined) this.$typeWords$PhpLanguage = $$$typeWords$PhpLanguage;
    }

    declare $reservedWords$PhpLanguage: Set<string>;
    declare $softWords$PhpLanguage: Set<string>;
    declare $typeWords$PhpLanguage: Set<string>;

    get name(): string {
        return 'PHP';
    }

    get reservedWords(): Set<string> {
        return this.$reservedWords$PhpLanguage;
    }

    set reservedWords(value: Set<string>) {
        this.$reservedWords$PhpLanguage = value;
    }

    get softWords(): Set<string> {
        return this.$softWords$PhpLanguage;
    }

    set softWords(value: Set<string>) {
        this.$softWords$PhpLanguage = value;
    }

    get typeWords(): Set<string> {
        return this.$typeWords$PhpLanguage;
    }

    set typeWords(value: Set<string>) {
        this.$typeWords$PhpLanguage = value;
    }

    tokenize(line: string, state: CodeState, into: CodeToken[]) {
        let outside = !(state.inside == null) || $eq.equals(state, CodeState.start) && PhpLanguage.startsWithATag(line);
        if (!outside && state.inner == null) return super.tokenize(line, state, into);
        let page = state.inner ?? CodeState.start;
        let code = outside ? CodeState.start : $eq.withPatch(state, { inner: null });
        let text: string[] = [];
        let known: CodeToken[] = [];
        let written: CodeToken[] = [];
        let shown = outside;
        let looks = true;
        let at = 0;
        while (at < line.length) {
            let from = at;
            if (outside) {
                let open = PhpLanguage.openTag(line, at);
                at = open < 0 ? line.length : open;
                $eq.collections.listAdd(text, line.slice(from, at));
                if (open < 0) break;
                at = at + (line[open + 2 | 0] === '=' ? 3 : 5) | 0;
                CurlyBraceLanguage.add(known, open, at - open | 0, 'attribute');
                $eq.collections.listAdd(text, ' '.repeat(at - open | 0));
                code = CodeState.start;
            } else {
                [at, code, looks] = this.scan(line, at, code, looks, known);
                CurlyBraceLanguage.add(written, from, at - from | 0, 'plain');
                if (at < line.length) {
                    CurlyBraceLanguage.add(known, at, 2, 'attribute');
                    at = at + 2 | 0;
                    shown = true;
                    $eq.collections.listAdd(text, ' '.repeat(at - from | 0));
                    outside = true;
                    continue;
                }
                $eq.collections.listAdd(text, ' '.repeat(at - from | 0));
                break;
            }
            outside = false;
        }
        if (shown) {
            let markup: CodeToken[] = [];
            page = CodeLanguages.html.tokenize([...text].join(''), page, markup);
            $eq.collections.addRange(into, CodeTokenLayer$over(CodeTokenLayer$over(markup, written), known));
        } else $eq.collections.addRange(into, known);
        let $n0: CodeState; 
        return outside ? ($n0 = new CodeState(CurlyBraceLanguage.stateNormal), $n0.inside = CodeLanguages.html, $n0.inner = page, $n0) : $eq.withPatch(this.afterLine(line, code), { inner: page });
    }

    static startsWithATag(line: string) {
        let text = $eq.text.trimStart(line);
        return text.length > 0 && text[0] === '<' && (text.length === 1 || (/^\p{L}$/u.test(text[1])) || (($0) => (($0 === '!' || $0 === '?') || $0 === '/'))(text[1]));
    }

    static openTag(line: string, from: number) {
        for (let i = $eq.text.indexOf(line, '<?', from, 'ordinal'); i >= 0; i = $eq.text.indexOf(line, '<?', i + 2 | 0, 'ordinal')) {
            if ((i + 2 | 0) < line.length && line[i + 2 | 0] === '=') return i;
            if ((i + 5 | 0) <= line.length && $eq.text.instanceEquals(line.slice(i + 2 | 0, i + 5 | 0), 'php', 'ordinalIgnoreCase')) return i;
        }
        return -1;
    }

    leavesAt(line: string, index: number) {
        return line[index] === '?' && (index + 1 | 0) < line.length && line[index + 1 | 0] === '>';
    }

    opensLineComment(line: string, index: number) {
        return super.opensLineComment(line, index) || line[index] === '#' && ((index + 1 | 0) >= line.length || line[index + 1 | 0] !== '[');
    }

    lineCommentEnd(line: string, index: number) {
        let close = $eq.text.indexOf(line, '?>', index, 'ordinal');
        return close < 0 ? line.length : close;
    }

    stringAt(line: string, index: number) {
        if (!CurlyBraceLanguage.repeats(line, index, '<', 3)) return super.stringAt(line, index);
        let quote = CurlyBraceLanguage.pastSpace(line, index + 3 | 0);
        let start = PhpLanguage.pastQuote(line, quote);
        let end = CurlyBraceLanguage.wordCharsEnd(line, start);
        if (end === start || CurlyBraceLanguage.pastSpace(line, PhpLanguage.pastQuote(line, end)) < line.length) return null;
        return new CodeStringStart(line.length, PhpLanguage.hereDocument(line.slice(start, end), line[quote] === '\''));
    }

    static hereDocument(word: string, plain: boolean) {
        return (CurlyBraceLanguage.stateRawString + Math.imul(CodeDelimiter$keyOf(word), 2) | 0) + (plain ? 1 : 0) | 0;
    }

    static pastQuote(line: string, index: number) {
        return index < line.length && (($0) => ($0 === '"' || $0 === '\''))(line[index]) ? index + 1 | 0 : index;
    }

    stringStop(line: string, from: number, state: number, expressions: boolean) {
        if (state < CurlyBraceLanguage.stateRawString) return super.stringStop(line, from, state, expressions);
        if (from === 0) {
            let start = CurlyBraceLanguage.pastSpace(line, 0);
            let end = CurlyBraceLanguage.wordCharsEnd(line, start);
            if (end > start && PhpLanguage.hereDocument(line.slice(start, end), (state - CurlyBraceLanguage.stateRawString | 0) % 2 === 1) === state) return new CodeStringStop(start, end, 'closes');
        }
        for (let i = from; expressions && i < line.length; i = i + 1 | 0) {
            let held: any; 
            if ((held = this.heldAt(line, i, state)) != null) return held;
            if (line[i] === '\\') i = i + 1 | 0;
        }
        return null;
    }

    expressionStart(line: string, index: number, state: number) {
        return PhpLanguage.isRead(state) && line[index] === '{' && (index + 2 | 0) < line.length && line[index + 1 | 0] === '$' && ((($0) => ($0 === '$' || $0 === '{'))(line[index + 2 | 0]) || CurlyBraceLanguage.wordCharsEnd(line, index + 2 | 0) > (index + 2 | 0)) ? index + 1 | 0 : index;
    }

    nameEnd(line: string, index: number, state: number) {
        return PhpLanguage.isRead(state) && line[index] === '$' ? this.wordEnd(line, index) : index;
    }

    static isRead(state: number) {
        return state === CurlyBraceLanguage.stateQuoted || state >= CurlyBraceLanguage.stateRawString && (state - CurlyBraceLanguage.stateRawString | 0) % 2 === 0;
    }

    spansLines(_line: string, _state: number) {
        return true;
    }

    wordEnd(line: string, index: number) {
        if (line[index] !== '$') return super.wordEnd(line, index);
        let end = CurlyBraceLanguage.wordCharsEnd(line, index + 1 | 0);
        return end > (index + 1 | 0) ? end : index;
    }

    attributeEnd(line: string, index: number) {
        return line[index] === '#' && (index + 1 | 0) < line.length && line[index + 1 | 0] === '[' ? this.bracketsEnd(line, index + 1 | 0) : index;
    }

    wordKind(word: string, line: string, afterIndex: number) {
        let start = afterIndex - word.length | 0;
        if (word[0] !== '$' && start > 1 && line[start - 1 | 0] === '>' && line[start - 2 | 0] === '-') return CurlyBraceLanguage.nextNonSpace(line, afterIndex) === '(' ? 'function' : 'plain';
        let lower = $eq.text.toLower(word, true);
        let own = this.reservedWords.has(lower) || this.constantWords.has(lower) || this.softWords.has(lower) || this.typeWords.has(lower);
        return super.wordKind(own ? lower : word, line, afterIndex);
    }

    toJSON() {
        return $eq.json(this);
    }

    toString(): string {
        return 'eQuantic.UI.Code.PhpLanguage';
    }
}

