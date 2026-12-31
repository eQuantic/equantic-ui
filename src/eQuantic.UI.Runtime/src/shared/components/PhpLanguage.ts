import { CodeDelimiter$keyOf } from "./CodeDelimiter$keyOf";
import { CodeLanguages } from "./CodeLanguages";
import { CodeStringStart } from "./CodeStringStart";
import { CodeToken } from "./CodeToken";
import { toLower as $eq$text$toLower } from "../../utils/casing";
import { hashSetOf as $eq$collections$hashSetOf } from "../../utils/hash-set";
import { listWalk as $eq$collections$listWalk } from "../../utils/list-version";
import { indexOf as $eq$text$indexOf, instanceEquals as $eq$text$instanceEquals } from "../../utils/string-search";
import { twinJson as $eq$json } from "../../utils/twin-json";
import { trimStart as $eq$text$trimStart } from "../../utils/white-space";
import { CurlyBraceLanguage } from "./CurlyBraceLanguage";

export class PhpLanguage extends CurlyBraceLanguage {
    static $interfaces = ['eQuantic.UI.Code.ICodeLanguage'];

    constructor() {
        const $$$reservedWords$PhpLanguage: Set<string> = $eq$collections$hashSetOf<string>(['abstract', 'and', 'array', 'as', 'break', 'callable', 'case', 'catch', 'class', 'clone', 'const', 'continue', 'declare', 'default', 'die', 'do', 'echo', 'else', 'elseif', 'empty', 'enddeclare', 'endfor', 'endforeach', 'endif', 'endswitch', 'endwhile', 'exit', 'extends', 'final', 'finally', 'fn', 'for', 'foreach', 'from', 'function', 'global', 'goto', 'if', 'implements', 'include', 'include_once', 'instanceof', 'insteadof', 'interface', 'isset', 'list', 'match', 'namespace', 'new', 'or', 'parent', 'print', 'private', 'protected', 'public', 'readonly', 'require', 'require_once', 'return', 'self', 'static', 'switch', 'throw', 'trait', 'try', 'unset', 'use', 'var', 'while', 'xor', 'yield']);
        const $$$softWords$PhpLanguage: Set<string> = $eq$collections$hashSetOf<string>(['enum']);
        const $$$typeWords$PhpLanguage: Set<string> = $eq$collections$hashSetOf<string>(['bool', 'float', 'int', 'iterable', 'mixed', 'never', 'object', 'string', 'void']);
        super();
        if (this.$reservedWords$PhpLanguage === undefined) this.$reservedWords$PhpLanguage = $$$reservedWords$PhpLanguage;
        if (this.$softWords$PhpLanguage === undefined) this.$softWords$PhpLanguage = $$$softWords$PhpLanguage;
        if (this.$typeWords$PhpLanguage === undefined) this.$typeWords$PhpLanguage = $$$typeWords$PhpLanguage;
    }

    declare $reservedWords$PhpLanguage: Set<string>;
    declare $softWords$PhpLanguage: Set<string>;
    declare $typeWords$PhpLanguage: Set<string>;
    static stateMarkup: number = 8;
    static codeBits: number = 29;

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

    tokenize(line: string, state: number, into: CodeToken[]) {
        let code = state & (1 << PhpLanguage.codeBits) - 1;
        let outside = (code >= PhpLanguage.stateMarkup && code < CurlyBraceLanguage.stateRawString) || state === CurlyBraceLanguage.stateNormal && PhpLanguage.startsWithATag(line);
        let markup = outside && state !== CurlyBraceLanguage.stateNormal ? code - PhpLanguage.stateMarkup | 0 : state >> PhpLanguage.codeBits;
        let at = 0;
        let depth = 0;
        while (true) {
            if (outside) {
                let open = PhpLanguage.openTag(line, at);
                let end = open < 0 ? line.length : open;
                markup = PhpLanguage.markup(line, at, end, markup, into);
                if (open < 0) return PhpLanguage.stateMarkup + markup | 0;
                at = open + (line[open + 2 | 0] === '=' ? 3 : 5) | 0;
                CurlyBraceLanguage.add(into, open, at - open | 0, 'attribute');
                code = CurlyBraceLanguage.stateNormal;
            } else {
                [at, code, depth] = this.scan(line, at, code, depth, into);
                if (at >= line.length) return code | markup << PhpLanguage.codeBits;
                CurlyBraceLanguage.add(into, at, 2, 'attribute');
                at = at + 2 | 0;
            }
            outside = !outside;
        }
    }

    static markup(line: string, from: number, to: number, state: number, into: CodeToken[]) {
        let tokens: CodeToken[] = [];
        let after = CodeLanguages.xml.tokenize(line.slice(from, to), state, tokens);
        for (const token of $eq$collections$listWalk(tokens)) CurlyBraceLanguage.add(into, from + token.start | 0, token.length, token.kind);
        return after;
    }

    static startsWithATag(line: string) {
        let text = $eq$text$trimStart(line);
        return text.length > 1 && text[0] === '<' && ((/^\p{L}$/u.test(text[1])) || (($0) => (($0 === '!' || $0 === '?') || $0 === '/'))(text[1]));
    }

    static openTag(line: string, from: number) {
        for (let i = $eq$text$indexOf(line, '<?', from, 'ordinal'); i >= 0; i = $eq$text$indexOf(line, '<?', i + 2 | 0, 'ordinal')) {
            if ((i + 2 | 0) < line.length && line[i + 2 | 0] === '=') return i;
            if ((i + 5 | 0) <= line.length && $eq$text$instanceEquals(line.slice(i + 2 | 0, i + 5 | 0), 'php', 'ordinalIgnoreCase')) return i;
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
        let close = $eq$text$indexOf(line, '?>', index, 'ordinal');
        return close < 0 ? line.length : close;
    }

    stringAt(line: string, index: number) {
        if (!CurlyBraceLanguage.repeats(line, index, '<', 3)) return super.stringAt(line, index);
        let start = PhpLanguage.pastQuote(line, CurlyBraceLanguage.pastSpace(line, index + 3 | 0));
        let end = CurlyBraceLanguage.wordCharsEnd(line, start);
        if (end === start || CurlyBraceLanguage.pastSpace(line, PhpLanguage.pastQuote(line, end)) < line.length) return null;
        return new CodeStringStart(line.length, CurlyBraceLanguage.stateRawString + CodeDelimiter$keyOf(line.slice(start, end)) | 0);
    }

    static pastQuote(line: string, index: number) {
        return index < line.length && (($0) => ($0 === '"' || $0 === '\''))(line[index]) ? index + 1 | 0 : index;
    }

    stringEnd(line: string, from: number, state: number, depth: number) {
        if (state < CurlyBraceLanguage.stateRawString) return super.stringEnd(line, from, state, depth);
        if (from > 0) return -1;
        let start = CurlyBraceLanguage.pastSpace(line, 0);
        let end = CurlyBraceLanguage.wordCharsEnd(line, start);
        return end > start && (CurlyBraceLanguage.stateRawString + CodeDelimiter$keyOf(line.slice(start, end)) | 0) === state ? end : -1;
    }

    expressionEnd(line: string, index: number, quote: string, depth: number) {
        return quote === '"' && line[index] === '{' && (index + 1 | 0) < line.length && line[index + 1 | 0] === '$' ? this.balancedEnd(line, index + 1 | 0, '{', '}', depth) : index;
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
        if (word[0] === '$') return 'plain';
        let start = afterIndex - word.length | 0;
        if (start > 1 && line[start - 1 | 0] === '>' && line[start - 2 | 0] === '-') return CurlyBraceLanguage.nextNonSpace(line, afterIndex) === '(' ? 'function' : 'plain';
        let lower = $eq$text$toLower(word, true);
        let own = this.reservedWords.has(lower) || this.constantWords.has(lower) || this.softWords.has(lower) || this.typeWords.has(lower);
        return super.wordKind(own ? lower : word, line, afterIndex);
    }

    toJSON() {
        return $eq$json(this);
    }

    toString(): string {
        return 'eQuantic.UI.Code.PhpLanguage';
    }
}

