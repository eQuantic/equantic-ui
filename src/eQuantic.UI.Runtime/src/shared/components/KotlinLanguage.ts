import { $eq } from "../runtime-exports";
import { CodeStringStart } from "./CodeStringStart";
import { CurlyBraceLanguage } from "./CurlyBraceLanguage";

export class KotlinLanguage extends CurlyBraceLanguage {
    static $interfaces = ['eQuantic.UI.Code.ICodeLanguage'];

    constructor() {
        const $$$reservedWords$KotlinLanguage: Set<string> = $eq.collections.hashSetOf<string>(['abstract', 'as', 'break', 'catch', 'class', 'companion', 'const', 'constructor', 'continue', 'crossinline', 'do', 'else', 'final', 'finally', 'for', 'fun', 'get', 'if', 'import', 'in', 'init', 'interface', 'internal', 'is', 'lateinit', 'noinline', 'object', 'override', 'package', 'private', 'protected', 'public', 'reified', 'return', 'sealed', 'set', 'super', 'suspend', 'tailrec', 'this', 'throw', 'try', 'typealias', 'typeof', 'val', 'var', 'vararg', 'when', 'where', 'while']);
        const $$$softWords$KotlinLanguage: Set<string> = $eq.collections.hashSetOf<string>(['actual', 'annotation', 'by', 'data', 'dynamic', 'enum', 'expect', 'external', 'infix', 'inline', 'inner', 'open', 'operator', 'out', 'value']);
        const $$$typeWords$KotlinLanguage: Set<string> = $eq.collections.hashSetOf<string>(['Any', 'Array', 'Boolean', 'Byte', 'Char', 'Double', 'Float', 'Int', 'Long', 'Nothing', 'Short', 'String', 'UByte', 'UInt', 'ULong', 'Unit', 'UShort']);
        super();
        if (this.$reservedWords$KotlinLanguage === undefined) this.$reservedWords$KotlinLanguage = $$$reservedWords$KotlinLanguage;
        if (this.$softWords$KotlinLanguage === undefined) this.$softWords$KotlinLanguage = $$$softWords$KotlinLanguage;
        if (this.$typeWords$KotlinLanguage === undefined) this.$typeWords$KotlinLanguage = $$$typeWords$KotlinLanguage;
    }

    declare $reservedWords$KotlinLanguage: Set<string>;
    declare $softWords$KotlinLanguage: Set<string>;
    declare $typeWords$KotlinLanguage: Set<string>;

    get name(): string {
        return 'Kotlin';
    }

    get hasAtDecorators(): boolean {
        return true;
    }

    get nestsBlockComments(): boolean {
        return true;
    }

    get reservedWords(): Set<string> {
        return this.$reservedWords$KotlinLanguage;
    }

    set reservedWords(value: Set<string>) {
        this.$reservedWords$KotlinLanguage = value;
    }

    get softWords(): Set<string> {
        return this.$softWords$KotlinLanguage;
    }

    set softWords(value: Set<string>) {
        this.$softWords$KotlinLanguage = value;
    }

    get typeWords(): Set<string> {
        return this.$typeWords$KotlinLanguage;
    }

    set typeWords(value: Set<string>) {
        this.$typeWords$KotlinLanguage = value;
    }

    stringAt(line: string, index: number) {
        return CurlyBraceLanguage.repeats(line, index, '"', 3) ? new CodeStringStart(index + 3 | 0, CurlyBraceLanguage.stateRawString + 3) : super.stringAt(line, index);
    }

    stringStop(line: string, from: number, state: number, expressions: boolean) {
        return state >= CurlyBraceLanguage.stateRawString ? this.scanRaw(line, from, 3, state, expressions) : super.stringStop(line, from, state, expressions);
    }

    expressionStart(line: string, index: number, state: number) {
        return state !== CurlyBraceLanguage.stateSingleQuoted && line[index] === '$' && CurlyBraceLanguage.repeats(line, index + 1 | 0, '{', 1) ? index + 2 | 0 : index;
    }

    nameEnd(line: string, index: number, state: number) {
        if (state === CurlyBraceLanguage.stateSingleQuoted || line[index] !== '$' || (index + 1 | 0) >= line.length || (/^\p{Nd}$/u.test(line[index + 1 | 0]))) return index;
        let end = CurlyBraceLanguage.wordCharsEnd(line, index + 1 | 0);
        return end > (index + 1 | 0) ? end : index;
    }

    wordEnd(line: string, index: number) {
        return line[index] === '`' ? CurlyBraceLanguage.quotedNameEnd(line, index) : super.wordEnd(line, index);
    }

    toJSON() {
        return $eq.json(this);
    }

    toString(): string {
        return 'eQuantic.UI.Code.KotlinLanguage';
    }
}

