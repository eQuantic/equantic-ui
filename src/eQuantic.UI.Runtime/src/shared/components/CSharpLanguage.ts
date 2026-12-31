import { $eq } from "../runtime-exports";
import { CodeStringStart } from "./CodeStringStart";
import { CodeStringStop } from "./CodeStringStop";
import { CurlyBraceLanguage } from "./CurlyBraceLanguage";

export class CSharpLanguage extends CurlyBraceLanguage {
    static $interfaces = ['eQuantic.UI.Code.ICodeLanguage'];

    constructor() {
        const $$$reservedWords$CSharpLanguage: Set<string> = $eq.collections.hashSetOf<string>(['abstract', 'as', 'async', 'await', 'base', 'break', 'case', 'catch', 'checked', 'class', 'const', 'continue', 'default', 'delegate', 'do', 'else', 'enum', 'event', 'explicit', 'extern', 'file', 'finally', 'fixed', 'for', 'foreach', 'get', 'global', 'goto', 'if', 'implicit', 'in', 'init', 'interface', 'internal', 'is', 'lock', 'namespace', 'new', 'not', 'operator', 'out', 'override', 'params', 'partial', 'private', 'protected', 'public', 'readonly', 'record', 'ref', 'required', 'return', 'sealed', 'set', 'sizeof', 'stackalloc', 'static', 'struct', 'switch', 'this', 'throw', 'try', 'typeof', 'unchecked', 'unsafe', 'using', 'value', 'virtual', 'volatile', 'when', 'where', 'while', 'with', 'yield']);
        const $$$typeWords$CSharpLanguage: Set<string> = $eq.collections.hashSetOf<string>(['bool', 'byte', 'char', 'decimal', 'double', 'dynamic', 'float', 'int', 'long', 'nint', 'nuint', 'object', 'sbyte', 'short', 'string', 'uint', 'ulong', 'ushort', 'var', 'void']);
        const $$$constantWords$CSharpLanguage: Set<string> = $eq.collections.hashSetOf<string>(['true', 'false', 'null', 'default']);
        super();
        if (this.$reservedWords$CSharpLanguage === undefined) this.$reservedWords$CSharpLanguage = $$$reservedWords$CSharpLanguage;
        if (this.$typeWords$CSharpLanguage === undefined) this.$typeWords$CSharpLanguage = $$$typeWords$CSharpLanguage;
        if (this.$constantWords$CSharpLanguage === undefined) this.$constantWords$CSharpLanguage = $$$constantWords$CSharpLanguage;
    }

    declare $reservedWords$CSharpLanguage: Set<string>;
    declare $typeWords$CSharpLanguage: Set<string>;
    declare $constantWords$CSharpLanguage: Set<string>;
    static stateInterpolated: number = 5;
    static stateInterpolatedVerbatim: number = 7;
    static quotesUnit: number = 256;

    get name(): string {
        return 'C#';
    }

    get hasBracketAttributes(): boolean {
        return true;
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

    textFollows(line: string, start: number, end: number) {
        let mark = CurlyBraceLanguage.spaceStart(line, start) - 1 | 0;
        return mark >= 0 && line[mark] === '#' && CurlyBraceLanguage.isLineHead(line, mark) && (($0) => ((($0 === 'region' || $0 === 'endregion') || $0 === 'error') || $0 === 'warning'))(line.slice(start, end));
    }

    stringAt(line: string, index: number) {
        if (line[index] === '\'') return super.stringAt(line, index);
        let dollars = 0;
        let verbatim = false;
        let quote = index;
        while (quote < line.length && quote < (index + CurlyBraceLanguage.mostMarks | 0) && (($0) => ($0 === '$' || $0 === '@'))(line[quote])) {
            if (line[quote] === '$') dollars = dollars + 1 | 0; else if (verbatim) return null; else verbatim = true;
            quote = quote + 1 | 0;
        }
        if (quote >= line.length || line[quote] !== '"') return null;
        let quotes = CurlyBraceLanguage.quotesAt(line, quote);
        if (quotes >= 3 && !verbatim) return new CodeStringStart(quote + quotes | 0, (CurlyBraceLanguage.stateRawString + Math.imul(quotes, CSharpLanguage.quotesUnit) | 0) + dollars | 0);
        let state = dollars > 0 ? verbatim ? CSharpLanguage.stateInterpolatedVerbatim : CSharpLanguage.stateInterpolated : verbatim ? CurlyBraceLanguage.stateMultilineString : CurlyBraceLanguage.stateQuoted;
        return new CodeStringStart(quote + 1 | 0, state);
    }

    stringStop(line: string, from: number, state: number, expressions: boolean) {
        if (((state === CurlyBraceLanguage.stateQuoted || state === CurlyBraceLanguage.stateSingleQuoted) || state === CurlyBraceLanguage.stateText)) return super.stringStop(line, from, state, expressions);
        let quotes = state < CurlyBraceLanguage.stateRawString ? 0 : Math.trunc((state - CurlyBraceLanguage.stateRawString | 0) / CSharpLanguage.quotesUnit);
        let dollars = state < CurlyBraceLanguage.stateRawString ? state === CurlyBraceLanguage.stateMultilineString ? 0 : 1 : (state - CurlyBraceLanguage.stateRawString | 0) % CSharpLanguage.quotesUnit;
        for (let i = from; i < line.length; i = i + 1 | 0) {
            if (line[i] === '\\' && state === CSharpLanguage.stateInterpolated) i = i + 1 | 0; else if (line[i] === '"') {
                if (quotes === 0) {
                    if (state === CSharpLanguage.stateInterpolated || !CurlyBraceLanguage.repeats(line, i, '"', 2)) return new CodeStringStop(i, i + 1 | 0, 'closes');
                    i = i + 1 | 0;
                    continue;
                }
                let run = CurlyBraceLanguage.quotesAt(line, i);
                if (run >= quotes) return new CodeStringStop(i, i + run | 0, 'closes');
                i = i + (run - 1 | 0) | 0;
            } else if (line[i] === '{' && dollars > 0) {
                let run = CurlyBraceLanguage.countOf(line, i, '{');
                let opens = quotes > 0 ? run >= dollars : run % 2 === 1;
                if (opens && expressions) return new CodeStringStop((i + run | 0) - dollars | 0, i + run | 0, 'opens');
                i = i + (run - 1 | 0) | 0;
            }
        }
        return null;
    }

    expressionEnd(line: string, index: number, state: number) {
        let braces = state < CurlyBraceLanguage.stateRawString ? 1 : (state - CurlyBraceLanguage.stateRawString | 0) % CSharpLanguage.quotesUnit;
        return CurlyBraceLanguage.repeats(line, index, '}', braces) ? index + braces | 0 : index;
    }

    expressionTail(line: string, index: number) {
        if (line[index] !== ':' || CurlyBraceLanguage.repeats(line, index, ':', 2) || index > 0 && line[index - 1 | 0] === ':') return index;
        while (index < line.length && (($0) => !(($0 === '}' || $0 === '"')))(line[index])) index = index + 1 | 0;
        return index;
    }

    spansLines(line: string, state: number) {
        return state === CSharpLanguage.stateInterpolatedVerbatim || super.spansLines(line, state);
    }

    toJSON() {
        return $eq.json(this);
    }

    toString(): string {
        return 'eQuantic.UI.Code.CSharpLanguage';
    }
}

