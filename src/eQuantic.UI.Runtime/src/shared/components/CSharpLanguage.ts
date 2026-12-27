import { CodeLanguageRules } from "./CodeLanguageRules";
import { hashSetOf as $eq$collections$hashSetOf } from "../../utils/hash-set";
import { twinJson as $eq$json } from "../../utils/twin-json";
import { CurlyBraceLanguage } from "./CurlyBraceLanguage";

export class CSharpLanguage extends CurlyBraceLanguage {
    static $interfaces = ['eQuantic.UI.Code.ICodeLanguage'];

    constructor() {
        const $$$rules$CSharpLanguage: CodeLanguageRules = (() => { let $n0: CodeLanguageRules; return ($n0 = new CodeLanguageRules(), $n0.lineComment = '//', $n0.blockComment = ['/*', '*/'], $n0); })();
        const $$$reservedWords$CSharpLanguage: Set<string> = $eq$collections$hashSetOf<string>(['abstract', 'as', 'async', 'await', 'base', 'break', 'case', 'catch', 'checked', 'class', 'const', 'continue', 'default', 'delegate', 'do', 'else', 'enum', 'event', 'explicit', 'extern', 'file', 'finally', 'fixed', 'for', 'foreach', 'get', 'global', 'goto', 'if', 'implicit', 'in', 'init', 'interface', 'internal', 'is', 'lock', 'namespace', 'new', 'not', 'operator', 'out', 'override', 'params', 'partial', 'private', 'protected', 'public', 'readonly', 'record', 'ref', 'required', 'return', 'sealed', 'set', 'sizeof', 'stackalloc', 'static', 'struct', 'switch', 'this', 'throw', 'try', 'typeof', 'unchecked', 'unsafe', 'using', 'value', 'virtual', 'volatile', 'when', 'where', 'while', 'with', 'yield']);
        const $$$typeWords$CSharpLanguage: Set<string> = $eq$collections$hashSetOf<string>(['bool', 'byte', 'char', 'decimal', 'double', 'dynamic', 'float', 'int', 'long', 'nint', 'nuint', 'object', 'sbyte', 'short', 'string', 'uint', 'ulong', 'ushort', 'var', 'void']);
        const $$$constantWords$CSharpLanguage: Set<string> = $eq$collections$hashSetOf<string>(['true', 'false', 'null', 'default']);
        super();
        if (this.$rules$CSharpLanguage === undefined) this.$rules$CSharpLanguage = $$$rules$CSharpLanguage;
        if (this.$reservedWords$CSharpLanguage === undefined) this.$reservedWords$CSharpLanguage = $$$reservedWords$CSharpLanguage;
        if (this.$typeWords$CSharpLanguage === undefined) this.$typeWords$CSharpLanguage = $$$typeWords$CSharpLanguage;
        if (this.$constantWords$CSharpLanguage === undefined) this.$constantWords$CSharpLanguage = $$$constantWords$CSharpLanguage;
    }

    declare $rules$CSharpLanguage: CodeLanguageRules;
    declare $reservedWords$CSharpLanguage: Set<string>;
    declare $typeWords$CSharpLanguage: Set<string>;
    declare $constantWords$CSharpLanguage: Set<string>;

    get name(): string {
        return 'C#';
    }

    get hasVerbatimStrings(): boolean {
        return true;
    }

    get hasRawStrings(): boolean {
        return true;
    }

    get hasBracketAttributes(): boolean {
        return true;
    }

    get rules(): CodeLanguageRules {
        return this.$rules$CSharpLanguage;
    }

    set rules(value: CodeLanguageRules) {
        this.$rules$CSharpLanguage = value;
    }

    get reservedWords(): Set<string> {
        return this.$reservedWords$CSharpLanguage;
    }

    set reservedWords(value: Set<string>) {
        this.$reservedWords$CSharpLanguage = value;
    }

    get typeWords(): Set<string> {
        return this.$typeWords$CSharpLanguage;
    }

    set typeWords(value: Set<string>) {
        this.$typeWords$CSharpLanguage = value;
    }

    get constantWords(): Set<string> {
        return this.$constantWords$CSharpLanguage;
    }

    set constantWords(value: Set<string>) {
        this.$constantWords$CSharpLanguage = value;
    }

    toJSON() {
        return $eq$json(this);
    }

    toString(): string {
        return 'eQuantic.UI.Code.CSharpLanguage';
    }
}

