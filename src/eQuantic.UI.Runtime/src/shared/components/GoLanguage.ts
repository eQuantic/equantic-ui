import { CodeLanguageRules } from "./CodeLanguageRules";
import { CodeStringStart } from "./CodeStringStart";
import { hashSetOf as $eq$collections$hashSetOf } from "../../utils/hash-set";
import { held as $eq$held } from "../../utils/marks";
import { indexOfChar as $eq$text$indexOfChar } from "../../utils/string-search";
import { twinJson as $eq$json } from "../../utils/twin-json";
import { CurlyBraceLanguage } from "./CurlyBraceLanguage";

export class GoLanguage extends CurlyBraceLanguage {
    static $interfaces = ['eQuantic.UI.Code.ICodeLanguage'];

    constructor() {
        const $$$rules$GoLanguage: CodeLanguageRules = CurlyBraceLanguage.sharedRules.with({ quotes: $eq$held(['"', '\'', '`'], '<>z__ReadOnlyArray`1[System.Char]'), insertSpaces: false });
        const $$$reservedWords$GoLanguage: Set<string> = $eq$collections$hashSetOf<string>(['break', 'case', 'chan', 'const', 'continue', 'default', 'defer', 'else', 'fallthrough', 'for', 'func', 'go', 'goto', 'if', 'import', 'interface', 'map', 'package', 'range', 'return', 'select', 'struct', 'switch', 'type', 'var']);
        const $$$typeWords$GoLanguage: Set<string> = $eq$collections$hashSetOf<string>(['any', 'bool', 'byte', 'comparable', 'complex128', 'complex64', 'error', 'float32', 'float64', 'int', 'int16', 'int32', 'int64', 'int8', 'rune', 'string', 'uint', 'uint16', 'uint32', 'uint64', 'uint8', 'uintptr']);
        const $$$constantWords$GoLanguage: Set<string> = $eq$collections$hashSetOf<string>(['false', 'iota', 'nil', 'true']);
        super();
        if (this.$rules$GoLanguage === undefined) this.$rules$GoLanguage = $$$rules$GoLanguage;
        if (this.$reservedWords$GoLanguage === undefined) this.$reservedWords$GoLanguage = $$$reservedWords$GoLanguage;
        if (this.$typeWords$GoLanguage === undefined) this.$typeWords$GoLanguage = $$$typeWords$GoLanguage;
        if (this.$constantWords$GoLanguage === undefined) this.$constantWords$GoLanguage = $$$constantWords$GoLanguage;
    }

    declare $rules$GoLanguage: CodeLanguageRules;
    declare $reservedWords$GoLanguage: Set<string>;
    declare $typeWords$GoLanguage: Set<string>;
    declare $constantWords$GoLanguage: Set<string>;

    get name(): string {
        return 'Go';
    }

    get rules(): CodeLanguageRules {
        return this.$rules$GoLanguage;
    }

    set rules(value: CodeLanguageRules) {
        this.$rules$GoLanguage = value;
    }

    get reservedWords(): Set<string> {
        return this.$reservedWords$GoLanguage;
    }

    set reservedWords(value: Set<string>) {
        this.$reservedWords$GoLanguage = value;
    }

    get typeWords(): Set<string> {
        return this.$typeWords$GoLanguage;
    }

    set typeWords(value: Set<string>) {
        this.$typeWords$GoLanguage = value;
    }

    get constantWords(): Set<string> {
        return this.$constantWords$GoLanguage;
    }

    set constantWords(value: Set<string>) {
        this.$constantWords$GoLanguage = value;
    }

    stringAt(line: string, index: number) {
        return line[index] === '`' ? new CodeStringStart(index + 1 | 0, CurlyBraceLanguage.stateMultilineString) : super.stringAt(line, index);
    }

    stringEnd(line: string, from: number, state: number, depth: number) {
        if (state !== CurlyBraceLanguage.stateMultilineString) return super.stringEnd(line, from, state, depth);
        let close = $eq$text$indexOfChar(line, '`', from);
        return close < 0 ? -1 : close + 1 | 0;
    }

    toJSON() {
        return $eq$json(this);
    }

    toString(): string {
        return 'eQuantic.UI.Code.GoLanguage';
    }
}

