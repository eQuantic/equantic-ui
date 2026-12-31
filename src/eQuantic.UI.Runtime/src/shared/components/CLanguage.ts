import { $CodeTokenKindValue, $eq } from "../runtime-exports";
import { CodeDocument } from "./CodeDocument";
import { CodeStringStart } from "./CodeStringStart";
import { CodeStringStop } from "./CodeStringStop";
import { CurlyBraceLanguage } from "./CurlyBraceLanguage";

export class CLanguage extends CurlyBraceLanguage {
    static $interfaces = ['eQuantic.UI.Code.ICodeLanguage'];

    constructor() {
        const $$$reservedWords$CLanguage: Set<string> = $eq.collections.hashSetOf<string>(['_Alignas', '_Alignof', '_Atomic', '_Generic', '_Noreturn', '_Static_assert', '_Thread_local', 'alignas', 'alignof', 'auto', 'break', 'case', 'const', 'constexpr', 'continue', 'default', 'do', 'else', 'enum', 'extern', 'for', 'goto', 'if', 'inline', 'register', 'restrict', 'return', 'sizeof', 'static', 'static_assert', 'struct', 'switch', 'thread_local', 'typedef', 'typeof', 'typeof_unqual', 'union', 'volatile', 'while']);
        const $$$typeWords$CLanguage: Set<string> = $eq.collections.hashSetOf<string>(['_Bool', '_Complex', 'bool', 'char', 'double', 'float', 'int', 'int16_t', 'int32_t', 'int64_t', 'int8_t', 'intptr_t', 'long', 'ptrdiff_t', 'short', 'signed', 'size_t', 'ssize_t', 'uint16_t', 'uint32_t', 'uint64_t', 'uint8_t', 'uintptr_t', 'unsigned', 'void', 'wchar_t']);
        const $$$constantWords$CLanguage: Set<string> = $eq.collections.hashSetOf<string>(['false', 'NULL', 'nullptr', 'true']);
        super();
        if (this.$reservedWords$CLanguage === undefined) this.$reservedWords$CLanguage = $$$reservedWords$CLanguage;
        if (this.$typeWords$CLanguage === undefined) this.$typeWords$CLanguage = $$$typeWords$CLanguage;
        if (this.$constantWords$CLanguage === undefined) this.$constantWords$CLanguage = $$$constantWords$CLanguage;
    }

    declare $reservedWords$CLanguage: Set<string>;
    declare $typeWords$CLanguage: Set<string>;
    declare $constantWords$CLanguage: Set<string>;
    static stateHeader: number = 5;

    get name(): string {
        return 'C';
    }

    get digitSeparator(): string {
        return '\'';
    }

    get reservedWords(): Set<string> {
        return this.$reservedWords$CLanguage;
    }

    set reservedWords(value: Set<string>) {
        this.$reservedWords$CLanguage = value;
    }

    get typeWords(): Set<string> {
        return this.$typeWords$CLanguage;
    }

    set typeWords(value: Set<string>) {
        this.$typeWords$CLanguage = value;
    }

    get constantWords(): Set<string> {
        return this.$constantWords$CLanguage;
    }

    set constantWords(value: Set<string>) {
        this.$constantWords$CLanguage = value;
    }

    stringAt(line: string, index: number) {
        if (line[index] === '<' && CLanguage.isInclude(line, index)) return new CodeStringStart(index + 1 | 0, CLanguage.stateHeader);
        let quote = CLanguage.prefixEnd(line, index);
        return quote < line.length && (($0) => ($0 === '"' || $0 === '\''))(line[quote]) ? super.stringAt(line, quote) : null;
    }

    stringStop(line: string, from: number, state: number, expressions: boolean) {
        if (state === CurlyBraceLanguage.stateText) {
            let end: any; 
            return (($0) => ($0 >= 0 && (end = $0, true)))(this.messageEnd(line, from)) ? new CodeStringStop(end, end, 'closes') : null;
        }
        if (state !== CLanguage.stateHeader) return super.stringStop(line, from, state, expressions);
        let close = $eq.text.indexOfChar(line, '>', from);
        return close < 0 ? null : new CodeStringStop(close, close + 1 | 0, 'closes');
    }

    wordEnd(line: string, index: number) {
        if (line[index] !== '#' || !CurlyBraceLanguage.isLineHead(line, index)) return super.wordEnd(line, index);
        let name = CurlyBraceLanguage.pastSpace(line, index + 1 | 0);
        let end = CurlyBraceLanguage.wordCharsEnd(line, name);
        return end > name ? end : index;
    }

    textFollows(line: string, start: number, end: number) {
        return line[start] === '#' && (($0) => ($0 === 'error' || $0 === 'warning'))(line.slice(CurlyBraceLanguage.pastSpace(line, start + 1 | 0), end));
    }

    messageEnd(line: string, from: number) {
        let quotes = true;
        for (let i = from; i < line.length; i = i + 1 | 0) {
            if (line[i] === '"' && quotes) {
                let closed: any; 
                if ((closed = this.scanQuoted(line, i + 1 | 0, '"', CurlyBraceLanguage.stateQuoted, false)) != null) i = closed.past - 1 | 0; else quotes = false;
            } else if (line[i] === '/' && (i + 1 | 0) < line.length && line[i + 1 | 0] === '/') return i; else if (line[i] === '/' && (i + 1 | 0) < line.length && line[i + 1 | 0] === '*') {
                let close = $eq.text.indexOf(line, '*/', i + 2 | 0, 'ordinal');
                if (close < 0) return i;
                i = close + 1 | 0;
            }
        }
        return -1;
    }

    attributeEnd(line: string, index: number) {
        return line[index] === '[' && (index + 1 | 0) < line.length && line[index + 1 | 0] === '[' ? this.bracketsEnd(line, index) : index;
    }

    wordKind(word: string, line: string, afterIndex: number): $CodeTokenKindValue {
        return word[0] === '#' ? 'keyword' : super.wordKind(word, line, afterIndex);
    }

    static prefixEnd(line: string, index: number) {
        let c = line[index];
        if (c === 'L' || c === 'U') return index + 1 | 0;
        if (c !== 'u') return index;
        return (index + 1 | 0) < line.length && line[index + 1 | 0] === '8' ? index + 2 | 0 : index + 1 | 0;
    }

    spansLines(line: string, state: number) {
        return ((state === CurlyBraceLanguage.stateQuoted || state === CurlyBraceLanguage.stateSingleQuoted) || state === CurlyBraceLanguage.stateText) && line.endsWith('\\') || super.spansLines(line, state);
    }

    static isInclude(line: string, index: number) {
        let end = CurlyBraceLanguage.spaceStart(line, index);
        let name = end;
        while (name > 0 && CodeDocument.isWordChar(line[name - 1 | 0])) name = name - 1 | 0;
        let mark = CurlyBraceLanguage.spaceStart(line, name) - 1 | 0;
        return mark >= 0 && line[mark] === '#' && CurlyBraceLanguage.isLineHead(line, mark) && (($0) => (($0 === 'include' || $0 === 'include_next') || $0 === 'import'))(line.slice(name, end));
    }

    toJSON() {
        return $eq.json(this);
    }

    toString(): string {
        return 'eQuantic.UI.Code.CLanguage';
    }
}

