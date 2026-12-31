import { CodeLanguageRules } from "./CodeLanguageRules";
import { CodeStringStart } from "./CodeStringStart";
import { hashSetOf as $eq$collections$hashSetOf } from "../../utils/hash-set";
import { held as $eq$held } from "../../utils/marks";
import { twinJson as $eq$json } from "../../utils/twin-json";
import { CurlyBraceLanguage } from "./CurlyBraceLanguage";

export class RustLanguage extends CurlyBraceLanguage {
    static $interfaces = ['eQuantic.UI.Code.ICodeLanguage'];

    constructor() {
        const $$$rules$RustLanguage: CodeLanguageRules = CurlyBraceLanguage.sharedRules.with({ quotes: $eq$held(['"'], '<>z__ReadOnlySingleElementList`1[System.Char]') });
        const $$$reservedWords$RustLanguage: Set<string> = $eq$collections$hashSetOf<string>(['as', 'async', 'await', 'break', 'const', 'continue', 'crate', 'dyn', 'else', 'enum', 'extern', 'fn', 'for', 'gen', 'if', 'impl', 'in', 'let', 'loop', 'macro_rules', 'match', 'mod', 'move', 'mut', 'pub', 'ref', 'return', 'self', 'static', 'struct', 'super', 'trait', 'type', 'unsafe', 'use', 'where', 'while', 'yield']);
        const $$$softWords$RustLanguage: Set<string> = $eq$collections$hashSetOf<string>(['raw', 'union']);
        const $$$typeWords$RustLanguage: Set<string> = $eq$collections$hashSetOf<string>(['bool', 'char', 'f32', 'f64', 'i128', 'i16', 'i32', 'i64', 'i8', 'isize', 'Self', 'str', 'String', 'u128', 'u16', 'u32', 'u64', 'u8', 'usize']);
        const $$$constantWords$RustLanguage: Set<string> = $eq$collections$hashSetOf<string>(['false', 'true']);
        super();
        if (this.$rules$RustLanguage === undefined) this.$rules$RustLanguage = $$$rules$RustLanguage;
        if (this.$reservedWords$RustLanguage === undefined) this.$reservedWords$RustLanguage = $$$reservedWords$RustLanguage;
        if (this.$softWords$RustLanguage === undefined) this.$softWords$RustLanguage = $$$softWords$RustLanguage;
        if (this.$typeWords$RustLanguage === undefined) this.$typeWords$RustLanguage = $$$typeWords$RustLanguage;
        if (this.$constantWords$RustLanguage === undefined) this.$constantWords$RustLanguage = $$$constantWords$RustLanguage;
    }

    declare $rules$RustLanguage: CodeLanguageRules;
    declare $reservedWords$RustLanguage: Set<string>;
    declare $softWords$RustLanguage: Set<string>;
    declare $typeWords$RustLanguage: Set<string>;
    declare $constantWords$RustLanguage: Set<string>;

    get name(): string {
        return 'Rust';
    }

    get nestsBlockComments(): boolean {
        return true;
    }

    get rules(): CodeLanguageRules {
        return this.$rules$RustLanguage;
    }

    set rules(value: CodeLanguageRules) {
        this.$rules$RustLanguage = value;
    }

    get reservedWords(): Set<string> {
        return this.$reservedWords$RustLanguage;
    }

    set reservedWords(value: Set<string>) {
        this.$reservedWords$RustLanguage = value;
    }

    get softWords(): Set<string> {
        return this.$softWords$RustLanguage;
    }

    set softWords(value: Set<string>) {
        this.$softWords$RustLanguage = value;
    }

    get typeWords(): Set<string> {
        return this.$typeWords$RustLanguage;
    }

    set typeWords(value: Set<string>) {
        this.$typeWords$RustLanguage = value;
    }

    get constantWords(): Set<string> {
        return this.$constantWords$RustLanguage;
    }

    set constantWords(value: Set<string>) {
        this.$constantWords$RustLanguage = value;
    }

    stringAt(line: string, index: number) {
        if (line[index] === '\'' && RustLanguage.lifetimeEnd(line, index) > index) return null;
        let i = index;
        if (line[i] === 'b' || line[i] === 'c') i = i + 1 | 0;
        if (i < line.length && line[i] === 'r') {
            let quote = (i + 1 | 0) + CurlyBraceLanguage.countOf(line, i + 1 | 0, '#') | 0;
            if (quote < line.length && line[quote] === '"') return new CodeStringStart(quote + 1 | 0, ((CurlyBraceLanguage.stateRawString + quote | 0) - i | 0) - 1 | 0);
        }
        if (i > index && (i >= line.length || line[i] !== '"' && line[i] !== '\'')) return null;
        return super.stringAt(line, i);
    }

    stringEnd(line: string, from: number, state: number, depth: number) {
        if (state < CurlyBraceLanguage.stateRawString) return super.stringEnd(line, from, state, depth);
        let hashes = state - CurlyBraceLanguage.stateRawString | 0;
        for (let i = from; i < line.length; i = i + 1 | 0) if (line[i] === '"' && CurlyBraceLanguage.repeats(line, i + 1 | 0, '#', hashes)) return (i + 1 | 0) + hashes | 0;
        return -1;
    }

    spansLines(line: string, state: number) {
        return state === CurlyBraceLanguage.stateQuoted || super.spansLines(line, state);
    }

    wordEnd(line: string, index: number) {
        if (line[index] === '\'') return RustLanguage.lifetimeEnd(line, index);
        let raw = line[index] === 'r' && (index + 2 | 0) < line.length && line[index + 1 | 0] === '#' && RustLanguage.isNameStart(line[index + 2 | 0]);
        return raw ? CurlyBraceLanguage.wordCharsEnd(line, index + 2 | 0) : super.wordEnd(line, index);
    }

    attributeEnd(line: string, index: number) {
        if (line[index] !== '#') return index;
        let open = (index + 1 | 0) < line.length && line[index + 1 | 0] === '!' ? index + 2 | 0 : index + 1 | 0;
        return open < line.length && line[open] === '[' ? this.bracketsEnd(line, open) : index;
    }

    wordKind(word: string, line: string, afterIndex: number) {
        if (word[0] === '\'') return 'type';
        let called = (afterIndex + 1 | 0) < line.length && line[afterIndex] === '!' && (($0) => (($0 === '(' || $0 === '[') || $0 === '{'))(line[afterIndex + 1 | 0]);
        return called ? 'function' : super.wordKind(word, line, afterIndex);
    }

    static lifetimeEnd(line: string, index: number) {
        if ((index + 1 | 0) >= line.length || !RustLanguage.isNameStart(line[index + 1 | 0])) return index;
        return (index + 2 | 0) < line.length && line[index + 2 | 0] === '\'' ? index : CurlyBraceLanguage.wordCharsEnd(line, index + 1 | 0);
    }

    static isNameStart(c: string) {
        return (/^\p{L}$/u.test(c)) || c === '_';
    }

    toJSON() {
        return $eq$json(this);
    }

    toString(): string {
        return 'eQuantic.UI.Code.RustLanguage';
    }
}

