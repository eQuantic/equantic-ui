import { CodeDelimiter$keyOf } from "./CodeDelimiter$keyOf";
import { CodeStringStart } from "./CodeStringStart";
import { CurlyBraceLanguage } from "./CurlyBraceLanguage";
import { hashSetOf as $eq$collections$hashSetOf } from "../../utils/hash-set";
import { twinJson as $eq$json } from "../../utils/twin-json";
import { isWhiteSpace as $eq$text$isWhiteSpace } from "../../utils/white-space";
import { CLanguage } from "./CLanguage";

export class CppLanguage extends CLanguage {
    static $interfaces = ['eQuantic.UI.Code.ICodeLanguage'];

    constructor() {
        const $$$reservedWords$CppLanguage: Set<string> = $eq$collections$hashSetOf<string>(['alignas', 'alignof', 'and', 'and_eq', 'asm', 'auto', 'bitand', 'bitor', 'break', 'case', 'catch', 'class', 'co_await', 'co_return', 'co_yield', 'compl', 'concept', 'const', 'const_cast', 'consteval', 'constexpr', 'constinit', 'continue', 'decltype', 'default', 'delete', 'do', 'dynamic_cast', 'else', 'enum', 'explicit', 'extern', 'final', 'for', 'friend', 'goto', 'if', 'inline', 'mutable', 'namespace', 'new', 'noexcept', 'not', 'not_eq', 'operator', 'or', 'or_eq', 'override', 'private', 'protected', 'public', 'register', 'reinterpret_cast', 'requires', 'return', 'sizeof', 'static', 'static_assert', 'static_cast', 'struct', 'switch', 'template', 'this', 'thread_local', 'throw', 'try', 'typedef', 'typeid', 'typename', 'union', 'using', 'virtual', 'volatile', 'while', 'xor', 'xor_eq']);
        const $$$softWords$CppLanguage: Set<string> = $eq$collections$hashSetOf<string>(['export', 'import', 'module']);
        const $$$typeWords$CppLanguage: Set<string> = $eq$collections$hashSetOf<string>(['bool', 'char', 'char16_t', 'char32_t', 'char8_t', 'double', 'float', 'int', 'int16_t', 'int32_t', 'int64_t', 'int8_t', 'intptr_t', 'long', 'ptrdiff_t', 'short', 'signed', 'size_t', 'ssize_t', 'string', 'string_view', 'uint16_t', 'uint32_t', 'uint64_t', 'uint8_t', 'uintptr_t', 'unsigned', 'void', 'wchar_t']);
        super();
        if (this.$reservedWords$CppLanguage === undefined) this.$reservedWords$CppLanguage = $$$reservedWords$CppLanguage;
        if (this.$softWords$CppLanguage === undefined) this.$softWords$CppLanguage = $$$softWords$CppLanguage;
        if (this.$typeWords$CppLanguage === undefined) this.$typeWords$CppLanguage = $$$typeWords$CppLanguage;
    }

    declare $reservedWords$CppLanguage: Set<string>;
    declare $softWords$CppLanguage: Set<string>;
    declare $typeWords$CppLanguage: Set<string>;

    get name(): string {
        return 'C++';
    }

    get reservedWords(): Set<string> {
        return this.$reservedWords$CppLanguage;
    }

    set reservedWords(value: Set<string>) {
        this.$reservedWords$CppLanguage = value;
    }

    get softWords(): Set<string> {
        return this.$softWords$CppLanguage;
    }

    set softWords(value: Set<string>) {
        this.$softWords$CppLanguage = value;
    }

    get typeWords(): Set<string> {
        return this.$typeWords$CppLanguage;
    }

    set typeWords(value: Set<string>) {
        this.$typeWords$CppLanguage = value;
    }

    stringAt(line: string, index: number) {
        let raw = CLanguage.prefixEnd(line, index);
        if ((raw + 1 | 0) >= line.length || line[raw] !== 'R' || line[raw + 1 | 0] !== '"') return super.stringAt(line, index);
        let open = CppLanguage.delimiterEnd(line, raw + 2 | 0, '(');
        return open < 0 ? super.stringAt(line, index) : new CodeStringStart(open + 1 | 0, CurlyBraceLanguage.stateRawString + CodeDelimiter$keyOf(line.slice(raw + 2 | 0, open)) | 0);
    }

    stringEnd(line: string, from: number, state: number, depth: number) {
        if (state < CurlyBraceLanguage.stateRawString) return super.stringEnd(line, from, state, depth);
        for (let i = from; i < line.length; i = i + 1 | 0) {
            if (line[i] !== ')') continue;
            let quote = CppLanguage.delimiterEnd(line, i + 1 | 0, '"');
            if (quote >= 0 && (CurlyBraceLanguage.stateRawString + CodeDelimiter$keyOf(line.slice(i + 1 | 0, quote)) | 0) === state) return quote + 1 | 0;
        }
        return -1;
    }

    static delimiterEnd(line: string, from: number, close: string) {
        for (let i = from; i < line.length && i <= (from + 16 | 0); i = i + 1 | 0) {
            if (line[i] === close) return i;
            if ($eq$text$isWhiteSpace(line[i]) || (($0) => ((($0 === '(' || $0 === ')') || $0 === '\\') || $0 === '"'))(line[i])) return -1;
        }
        return -1;
    }

    toJSON() {
        return $eq$json(this);
    }

    toString(): string {
        return 'eQuantic.UI.Code.CppLanguage';
    }
}

