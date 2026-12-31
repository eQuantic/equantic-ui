import { CodeLanguageRules } from "./CodeLanguageRules";
import { CodeStringStart } from "./CodeStringStart";
import { hashSetOf as $eq$collections$hashSetOf } from "../../utils/hash-set";
import { held as $eq$held } from "../../utils/marks";
import { twinJson as $eq$json } from "../../utils/twin-json";
import { CurlyBraceLanguage } from "./CurlyBraceLanguage";

export class SwiftLanguage extends CurlyBraceLanguage {
    static $interfaces = ['eQuantic.UI.Code.ICodeLanguage'];

    constructor() {
        const $$$rules$SwiftLanguage: CodeLanguageRules = CurlyBraceLanguage.sharedRules.with({ quotes: $eq$held(['"'], '<>z__ReadOnlySingleElementList`1[System.Char]') });
        const $$$reservedWords$SwiftLanguage: Set<string> = $eq$collections$hashSetOf<string>(['as', 'associatedtype', 'async', 'await', 'break', 'case', 'catch', 'class', 'continue', 'default', 'defer', 'deinit', 'didSet', 'do', 'else', 'enum', 'extension', 'fallthrough', 'fileprivate', 'final', 'for', 'func', 'get', 'guard', 'if', 'import', 'in', 'init', 'inout', 'internal', 'is', 'let', 'mutating', 'nonisolated', 'nonmutating', 'operator', 'override', 'package', 'precedencegroup', 'private', 'protocol', 'public', 'repeat', 'rethrows', 'return', 'self', 'set', 'static', 'struct', 'subscript', 'super', 'switch', 'throw', 'throws', 'try', 'typealias', 'unowned', 'var', 'weak', 'where', 'while', 'willSet']);
        const $$$softWords$SwiftLanguage: Set<string> = $eq$collections$hashSetOf<string>(['actor', 'any', 'borrowing', 'consuming', 'convenience', 'dynamic', 'indirect', 'infix', 'isolated', 'lazy', 'macro', 'open', 'optional', 'postfix', 'prefix', 'required', 'sending', 'some']);
        const $$$typeWords$SwiftLanguage: Set<string> = $eq$collections$hashSetOf<string>(['Any', 'AnyObject', 'Array', 'Bool', 'Character', 'Dictionary', 'Double', 'Float', 'Int', 'Int16', 'Int32', 'Int64', 'Int8', 'Never', 'Self', 'Set', 'String', 'UInt', 'UInt16', 'UInt32', 'UInt64', 'UInt8', 'Void']);
        const $$$constantWords$SwiftLanguage: Set<string> = $eq$collections$hashSetOf<string>(['false', 'nil', 'true']);
        super();
        if (this.$rules$SwiftLanguage === undefined) this.$rules$SwiftLanguage = $$$rules$SwiftLanguage;
        if (this.$reservedWords$SwiftLanguage === undefined) this.$reservedWords$SwiftLanguage = $$$reservedWords$SwiftLanguage;
        if (this.$softWords$SwiftLanguage === undefined) this.$softWords$SwiftLanguage = $$$softWords$SwiftLanguage;
        if (this.$typeWords$SwiftLanguage === undefined) this.$typeWords$SwiftLanguage = $$$typeWords$SwiftLanguage;
        if (this.$constantWords$SwiftLanguage === undefined) this.$constantWords$SwiftLanguage = $$$constantWords$SwiftLanguage;
    }

    declare $rules$SwiftLanguage: CodeLanguageRules;
    declare $reservedWords$SwiftLanguage: Set<string>;
    declare $softWords$SwiftLanguage: Set<string>;
    declare $typeWords$SwiftLanguage: Set<string>;
    declare $constantWords$SwiftLanguage: Set<string>;

    get name(): string {
        return 'Swift';
    }

    get hasAtDecorators(): boolean {
        return true;
    }

    get nestsBlockComments(): boolean {
        return true;
    }

    get rules(): CodeLanguageRules {
        return this.$rules$SwiftLanguage;
    }

    set rules(value: CodeLanguageRules) {
        this.$rules$SwiftLanguage = value;
    }

    get reservedWords(): Set<string> {
        return this.$reservedWords$SwiftLanguage;
    }

    set reservedWords(value: Set<string>) {
        this.$reservedWords$SwiftLanguage = value;
    }

    get softWords(): Set<string> {
        return this.$softWords$SwiftLanguage;
    }

    set softWords(value: Set<string>) {
        this.$softWords$SwiftLanguage = value;
    }

    get typeWords(): Set<string> {
        return this.$typeWords$SwiftLanguage;
    }

    set typeWords(value: Set<string>) {
        this.$typeWords$SwiftLanguage = value;
    }

    get constantWords(): Set<string> {
        return this.$constantWords$SwiftLanguage;
    }

    set constantWords(value: Set<string>) {
        this.$constantWords$SwiftLanguage = value;
    }

    stringAt(line: string, index: number) {
        let quote = index + CurlyBraceLanguage.countOf(line, index, '#', CurlyBraceLanguage.mostMarks) | 0;
        if (quote >= line.length || line[quote] !== '"') return null;
        let several = CurlyBraceLanguage.repeats(line, quote, '"', 3) && (quote === index || CurlyBraceLanguage.nextNonSpace(line, quote + 3 | 0) === '\u0000');
        return new CodeStringStart(quote + (several ? 3 : 1) | 0, (CurlyBraceLanguage.stateRawString + Math.imul((quote - index | 0), 2) | 0) + (several ? 1 : 0) | 0);
    }

    stringEnd(line: string, from: number, state: number, depth: number) {
        let hashes = Math.trunc((state - CurlyBraceLanguage.stateRawString | 0) / 2);
        let quotes = this.spansLines(line, state) ? 3 : 1;
        for (let i = from; i < line.length; i = i + 1 | 0) {
            if (line[i] === '\\' && CurlyBraceLanguage.repeats(line, i + 1 | 0, '#', hashes)) {
                i = i + (hashes + 1 | 0) | 0;
                if (depth >= CurlyBraceLanguage.mostNested || i >= line.length || line[i] !== '(') continue;
                let past = this.balancedEnd(line, i + 1 | 0, '(', ')', depth);
                if (past < 0) return -1;
                i = past - 1 | 0;
                continue;
            }
            if (CurlyBraceLanguage.repeats(line, i, '"', quotes) && CurlyBraceLanguage.repeats(line, i + quotes | 0, '#', hashes)) return (i + quotes | 0) + hashes | 0;
        }
        return -1;
    }

    spansLines(_line: string, state: number) {
        return state >= CurlyBraceLanguage.stateRawString && (state - CurlyBraceLanguage.stateRawString | 0) % 2 === 1;
    }

    wordEnd(line: string, index: number) {
        if (line[index] === '`') return CurlyBraceLanguage.quotedNameEnd(line, index);
        if (line[index] !== '#') return super.wordEnd(line, index);
        let end = CurlyBraceLanguage.wordCharsEnd(line, index + 1 | 0);
        return end > (index + 1 | 0) ? end : index;
    }

    wordKind(word: string, line: string, afterIndex: number) {
        return word[0] === '#' || word === 'init' ? 'keyword' : super.wordKind(word, line, afterIndex);
    }

    toJSON() {
        return $eq$json(this);
    }

    toString(): string {
        return 'eQuantic.UI.Code.SwiftLanguage';
    }
}

