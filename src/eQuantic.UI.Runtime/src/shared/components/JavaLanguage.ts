import { $eq } from "../runtime-exports";
import { CodeStringStart } from "./CodeStringStart";
import { CodeStringStop } from "./CodeStringStop";
import { CurlyBraceLanguage } from "./CurlyBraceLanguage";

export class JavaLanguage extends CurlyBraceLanguage {
    static $interfaces = ['eQuantic.UI.Code.ICodeLanguage'];

    constructor() {
        const $$$reservedWords$JavaLanguage: Set<string> = $eq.collections.hashSetOf<string>(['abstract', 'assert', 'break', 'case', 'catch', 'class', 'const', 'continue', 'default', 'do', 'else', 'enum', 'extends', 'final', 'finally', 'for', 'goto', 'if', 'implements', 'import', 'instanceof', 'interface', 'native', 'new', 'package', 'private', 'protected', 'public', 'return', 'static', 'strictfp', 'super', 'switch', 'synchronized', 'this', 'throw', 'throws', 'transient', 'try', 'volatile', 'while', 'yield']);
        const $$$softWords$JavaLanguage: Set<string> = $eq.collections.hashSetOf<string>(['exports', 'module', 'open', 'opens', 'permits', 'provides', 'record', 'requires', 'sealed', 'to', 'transitive', 'uses', 'when', 'with']);
        const $$$typeWords$JavaLanguage: Set<string> = $eq.collections.hashSetOf<string>(['boolean', 'byte', 'char', 'double', 'float', 'int', 'long', 'short', 'var', 'void']);
        super();
        if (this.$reservedWords$JavaLanguage === undefined) this.$reservedWords$JavaLanguage = $$$reservedWords$JavaLanguage;
        if (this.$softWords$JavaLanguage === undefined) this.$softWords$JavaLanguage = $$$softWords$JavaLanguage;
        if (this.$typeWords$JavaLanguage === undefined) this.$typeWords$JavaLanguage = $$$typeWords$JavaLanguage;
    }

    declare $reservedWords$JavaLanguage: Set<string>;
    declare $softWords$JavaLanguage: Set<string>;
    declare $typeWords$JavaLanguage: Set<string>;

    get name(): string {
        return 'Java';
    }

    get hasAtDecorators(): boolean {
        return true;
    }

    get reservedWords(): Set<string> {
        return this.$reservedWords$JavaLanguage;
    }

    set reservedWords(value: Set<string>) {
        this.$reservedWords$JavaLanguage = value;
    }

    get softWords(): Set<string> {
        return this.$softWords$JavaLanguage;
    }

    set softWords(value: Set<string>) {
        this.$softWords$JavaLanguage = value;
    }

    get typeWords(): Set<string> {
        return this.$typeWords$JavaLanguage;
    }

    set typeWords(value: Set<string>) {
        this.$typeWords$JavaLanguage = value;
    }

    stringAt(line: string, index: number) {
        return CurlyBraceLanguage.repeats(line, index, '"', 3) ? new CodeStringStart(index + 3 | 0, CurlyBraceLanguage.stateMultilineString) : super.stringAt(line, index);
    }

    stringStop(line: string, from: number, state: number, expressions: boolean) {
        if (state !== CurlyBraceLanguage.stateMultilineString) return super.stringStop(line, from, state, expressions);
        for (let i = from; i < line.length; i = i + 1 | 0) {
            if (line[i] === '\\') i = i + 1 | 0; else if (CurlyBraceLanguage.repeats(line, i, '"', 3)) return new CodeStringStop(i, i + 3 | 0, 'closes');
        }
        return null;
    }

    wordKind(word: string, line: string, afterIndex: number) {
        return word === '@interface' ? 'keyword' : super.wordKind(word, line, afterIndex);
    }

    toJSON() {
        return $eq.json(this);
    }

    toString(): string {
        return 'eQuantic.UI.Code.JavaLanguage';
    }
}

