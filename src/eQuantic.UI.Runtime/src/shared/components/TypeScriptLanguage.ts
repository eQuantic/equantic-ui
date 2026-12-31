import { CodeLanguageRules } from "./CodeLanguageRules";
import { hashSetOf as $eq$collections$hashSetOf } from "../../utils/hash-set";
import { twinJson as $eq$json } from "../../utils/twin-json";
import { CurlyBraceLanguage } from "./CurlyBraceLanguage";

export class TypeScriptLanguage extends CurlyBraceLanguage {
    static $interfaces = ['eQuantic.UI.Code.ICodeLanguage'];

    constructor() {
        const $$$rules$TypeScriptLanguage: CodeLanguageRules = CurlyBraceLanguage.sharedRules.with({ indentWidth: 2 });
        const $$$reservedWords$TypeScriptLanguage: Set<string> = $eq$collections$hashSetOf<string>(['abstract', 'any', 'as', 'async', 'await', 'break', 'case', 'catch', 'class', 'const', 'constructor', 'continue', 'debugger', 'declare', 'default', 'delete', 'do', 'else', 'enum', 'export', 'extends', 'finally', 'for', 'from', 'function', 'get', 'if', 'implements', 'import', 'in', 'infer', 'instanceof', 'interface', 'is', 'keyof', 'let', 'namespace', 'new', 'of', 'private', 'protected', 'public', 'readonly', 'return', 'satisfies', 'set', 'static', 'super', 'switch', 'this', 'throw', 'try', 'type', 'typeof', 'var', 'while', 'yield']);
        const $$$typeWords$TypeScriptLanguage: Set<string> = $eq$collections$hashSetOf<string>(['bigint', 'boolean', 'never', 'number', 'object', 'string', 'symbol', 'unknown', 'void']);
        const $$$constantWords$TypeScriptLanguage: Set<string> = $eq$collections$hashSetOf<string>(['true', 'false', 'null', 'undefined', 'NaN', 'Infinity']);
        super();
        if (this.$rules$TypeScriptLanguage === undefined) this.$rules$TypeScriptLanguage = $$$rules$TypeScriptLanguage;
        if (this.$reservedWords$TypeScriptLanguage === undefined) this.$reservedWords$TypeScriptLanguage = $$$reservedWords$TypeScriptLanguage;
        if (this.$typeWords$TypeScriptLanguage === undefined) this.$typeWords$TypeScriptLanguage = $$$typeWords$TypeScriptLanguage;
        if (this.$constantWords$TypeScriptLanguage === undefined) this.$constantWords$TypeScriptLanguage = $$$constantWords$TypeScriptLanguage;
    }

    declare $rules$TypeScriptLanguage: CodeLanguageRules;
    declare $reservedWords$TypeScriptLanguage: Set<string>;
    declare $typeWords$TypeScriptLanguage: Set<string>;
    declare $constantWords$TypeScriptLanguage: Set<string>;

    get name(): string {
        return 'TypeScript';
    }

    get hasTemplateStrings(): boolean {
        return true;
    }

    get hasAtDecorators(): boolean {
        return true;
    }

    get rules(): CodeLanguageRules {
        return this.$rules$TypeScriptLanguage;
    }

    set rules(value: CodeLanguageRules) {
        this.$rules$TypeScriptLanguage = value;
    }

    get reservedWords(): Set<string> {
        return this.$reservedWords$TypeScriptLanguage;
    }

    set reservedWords(value: Set<string>) {
        this.$reservedWords$TypeScriptLanguage = value;
    }

    get typeWords(): Set<string> {
        return this.$typeWords$TypeScriptLanguage;
    }

    set typeWords(value: Set<string>) {
        this.$typeWords$TypeScriptLanguage = value;
    }

    get constantWords(): Set<string> {
        return this.$constantWords$TypeScriptLanguage;
    }

    set constantWords(value: Set<string>) {
        this.$constantWords$TypeScriptLanguage = value;
    }

    expressionEnd(line: string, index: number, quote: string, depth: number) {
        return quote === '`' && line[index] === '$' && (index + 1 | 0) < line.length && line[index + 1 | 0] === '{' ? this.balancedEnd(line, index + 2 | 0, '{', '}', depth) : index;
    }

    toJSON() {
        return $eq$json(this);
    }

    toString(): string {
        return 'eQuantic.UI.Code.TypeScriptLanguage';
    }
}

