import { $eq } from "../runtime-exports";
import { CodeDocument } from "./CodeDocument";
import { CodeLanguageRules } from "./CodeLanguageRules";
import { CodeStringStart } from "./CodeStringStart";
import { CodeStringStop } from "./CodeStringStop";
import { CurlyBraceLanguage } from "./CurlyBraceLanguage";

export class PowerShellLanguage extends CurlyBraceLanguage {
    static $interfaces = ['eQuantic.UI.Code.ICodeLanguage'];

    constructor() {
        const $$$rules$PowerShellLanguage: CodeLanguageRules = (() => { let $n0: CodeLanguageRules; return ($n0 = new CodeLanguageRules(), $n0.lineComment = '#', $n0.blockComment = ['<#', '#>'], $n0); })();
        const $$$reservedWords$PowerShellLanguage: Set<string> = $eq.collections.hashSetOf<string>(['begin', 'break', 'catch', 'class', 'continue', 'data', 'do', 'dynamicparam', 'else', 'elseif', 'end', 'enum', 'exit', 'filter', 'finally', 'for', 'foreach', 'from', 'function', 'hidden', 'if', 'in', 'param', 'process', 'return', 'static', 'switch', 'throw', 'trap', 'try', 'until', 'using', 'while']);
        const $$$typeWords$PowerShellLanguage: Set<string> = $eq.collections.hashSet<string>();
        const $$$constantWords$PowerShellLanguage: Set<string> = $eq.collections.hashSet<string>();
        super();
        if (this.$rules$PowerShellLanguage === undefined) this.$rules$PowerShellLanguage = $$$rules$PowerShellLanguage;
        if (this.$reservedWords$PowerShellLanguage === undefined) this.$reservedWords$PowerShellLanguage = $$$reservedWords$PowerShellLanguage;
        if (this.$typeWords$PowerShellLanguage === undefined) this.$typeWords$PowerShellLanguage = $$$typeWords$PowerShellLanguage;
        if (this.$constantWords$PowerShellLanguage === undefined) this.$constantWords$PowerShellLanguage = $$$constantWords$PowerShellLanguage;
    }

    declare $rules$PowerShellLanguage: CodeLanguageRules;
    declare $reservedWords$PowerShellLanguage: Set<string>;
    declare $typeWords$PowerShellLanguage: Set<string>;
    declare $constantWords$PowerShellLanguage: Set<string>;
    static stateHereString: number = 16;
    static statePlainHereString: number = 17;

    get name(): string {
        return 'PowerShell';
    }

    get rules(): CodeLanguageRules {
        return this.$rules$PowerShellLanguage;
    }

    set rules(value: CodeLanguageRules) {
        this.$rules$PowerShellLanguage = value;
    }

    get expressionClose(): string {
        return ')';
    }

    get reservedWords(): Set<string> {
        return this.$reservedWords$PowerShellLanguage;
    }

    set reservedWords(value: Set<string>) {
        this.$reservedWords$PowerShellLanguage = value;
    }

    get typeWords(): Set<string> {
        return this.$typeWords$PowerShellLanguage;
    }

    set typeWords(value: Set<string>) {
        this.$typeWords$PowerShellLanguage = value;
    }

    get constantWords(): Set<string> {
        return this.$constantWords$PowerShellLanguage;
    }

    set constantWords(value: Set<string>) {
        this.$constantWords$PowerShellLanguage = value;
    }

    static $slots: any = null;
    static $failure: any = null;

    static $init(): any {
        if (PowerShellLanguage.$slots === null) {
            if (PowerShellLanguage.$failure !== null) throw PowerShellLanguage.$failure;
            let $slots: any = PowerShellLanguage.$slots = {};
            try {
                $slots.operators = null;
                $slots.operators = $eq.collections.hashSetOf<string>(['and', 'as', 'band', 'bnot', 'bor', 'bxor', 'ccontains', 'ceq', 'cge', 'cgt', 'cle', 'clike', 'clt', 'cmatch', 'cne', 'contains', 'creplace', 'csplit', 'eq', 'f', 'ge', 'gt', 'ieq', 'ilike', 'imatch', 'in', 'ireplace', 'is', 'isnot', 'isplit', 'join', 'le', 'like', 'lt', 'match', 'ne', 'not', 'notcontains', 'notin', 'notlike', 'notmatch', 'or', 'replace', 'shl', 'shr', 'split', 'xor']);
            } catch ($error) {
                PowerShellLanguage.$slots = null;
                throw PowerShellLanguage.$failure = $eq.exceptions.typeInitialization('eQuantic.UI.Code.PowerShellLanguage', $error);
            }
        }
        return PowerShellLanguage.$slots;
    }

    static get operators(): Set<string> {
        return PowerShellLanguage.$init().operators;
    }

    static set operators(value: Set<string>) {
        PowerShellLanguage.$init().operators = value;
    }

    opensLineComment(line: string, index: number) {
        return line[index] === '#' && (index === 0 || !CodeDocument.isWordChar(line[index - 1 | 0]));
    }

    stringAt(line: string, index: number) {
        if (line[index] !== '@' || (index + 1 | 0) >= line.length || (($0) => !(($0 === '"' || $0 === '\'')))(line[index + 1 | 0])) return super.stringAt(line, index);
        if (CurlyBraceLanguage.pastSpace(line, index + 2 | 0) < line.length) return null;
        return new CodeStringStart(line.length, line[index + 1 | 0] === '"' ? PowerShellLanguage.stateHereString : PowerShellLanguage.statePlainHereString);
    }

    stringStop(line: string, from: number, state: number, expressions: boolean) {
        let quote = (state === CurlyBraceLanguage.stateSingleQuoted || state === PowerShellLanguage.statePlainHereString) ? '\'' : '"';
        let here = state >= CurlyBraceLanguage.stateRawString;
        if (here && from === 0 && line.length > 1 && line[0] === quote && line[1] === '@') return new CodeStringStop(0, 2, 'closes');
        for (let i = from; i < line.length; i = i + 1 | 0) {
            if (!here && line[i] === quote) return new CodeStringStop(i, i + 1 | 0, 'closes');
            if (quote === '\'') continue;
            if (line[i] === '`') i = i + 1 | 0; else { let held: any; if (expressions && (held = this.heldAt(line, i, state)) != null) return held; }
        }
        return null;
    }

    spansLines(_line: string, _state: number) {
        return true;
    }

    expressionStart(line: string, index: number, _state: number) {
        return line[index] === '$' && CurlyBraceLanguage.repeats(line, index + 1 | 0, '(', 1) ? index + 2 | 0 : index;
    }

    nameEnd(line: string, index: number, _state: number) {
        return PowerShellLanguage.variableEnd(line, index);
    }

    static variableEnd(line: string, index: number) {
        if (line[index] !== '$' || (index + 1 | 0) >= line.length) return index;
        let c = line[index + 1 | 0];
        if (((c === '$' || c === '?') || c === '^')) return index + 2 | 0;
        if (c === '{') {
            let close: any; 
            return (($0) => (($0 > 0 && true) && (close = $0, true)))($eq.text.indexOfChar(line, '}', index)) ? close + 1 | 0 : index;
        }
        let end = CurlyBraceLanguage.wordCharsEnd(line, index + 1 | 0);
        if (end === (index + 1 | 0)) return index;
        let scoped = (end + 1 | 0) < line.length && line[end] === ':' ? CurlyBraceLanguage.wordCharsEnd(line, end + 1 | 0) : end;
        return scoped > (end + 1 | 0) ? scoped : end;
    }

    wordEnd(line: string, index: number) {
        if (line[index] === '$') return PowerShellLanguage.variableEnd(line, index);
        let typed = index > 0 && line[index - 1 | 0] === '[';
        let start = line[index] === '-' && (index + 1 | 0) < line.length && (/^\p{L}$/u.test(line[index + 1 | 0])) && (index === 0 || !CodeDocument.isWordChar(line[index - 1 | 0])) ? index + 1 | 0 : index;
        let end = super.wordEnd(line, start);
        if (end === start) return index;
        while ((end + 1 | 0) < line.length && (line[end] === '-' || typed && line[end] === '.') && (/^\p{L}$/u.test(line[end + 1 | 0]))) end = CurlyBraceLanguage.wordCharsEnd(line, end + 1 | 0);
        return end;
    }

    wordKind(word: string, line: string, afterIndex: number) {
        let lower = $eq.text.toLower(word, true);
        if (word[0] === '$') return ((lower === '$true' || lower === '$false') || lower === '$null') ? 'constant' : 'parameter';
        if (word[0] === '-') return PowerShellLanguage.operators.has(lower.slice(1)) ? 'operator' : 'property';
        let start = afterIndex - word.length | 0;
        let next = CurlyBraceLanguage.nextNonSpace(line, afterIndex);
        let before = start > 0 ? line[start - 1 | 0] : '\u0000';
        if (before === '[') return next === '(' ? 'attribute' : (next === ']' || next === '[') ? 'type' : 'plain';
        if ((before === '.' || before === ':')) return next === '(' ? 'function' : 'property';
        if (next === '=') return 'property';
        if (this.reservedWords.has(lower)) return 'keyword';
        let head = CurlyBraceLanguage.spaceStart(line, start);
        return word.includes('-') || head === 0 || (($0) => (((($0 === '|' || $0 === ';') || $0 === '{') || $0 === '(') || $0 === '&'))(line[head - 1 | 0]) ? 'function' : 'plain';
    }

    toJSON() {
        return $eq.json(this);
    }

    toString(): string {
        return 'eQuantic.UI.Code.PowerShellLanguage';
    }
}

