import { $CodeTokenKindValue, $eq } from "../runtime-exports";
import { CodeDocument } from "./CodeDocument";
import { CodeLanguageRules } from "./CodeLanguageRules";
import { CodeLineScan$pastSpace } from "./CodeLineScan$pastSpace";
import { CodeState } from "./CodeState";
import { CodeToken } from "./CodeToken";
import { CodeTokenLayer$add } from "./CodeTokenLayer$add";
import { SectionFoldProvider } from "./SectionFoldProvider";

export class IniLanguage {
    static $interfaces = ['eQuantic.UI.Code.ICodeLanguage'];

    constructor(hashes: boolean = undefined!) {
        if (arguments.length === 0) {
            let $c0: any;
            {
                $c0 = false;
            }
            hashes = $c0;
        }
        this.keywords = ['false', 'no', 'off', 'on', 'true', 'yes'];
        this._hashes = hashes;
        let $n0: CodeLanguageRules; 
        this.rules = ($n0 = new CodeLanguageRules(), $n0.lineComment = hashes ? '#' : ';', $n0.indentAfter = $eq.held([], 'System.Char[]'), $n0.outdentOn = $eq.held([], 'System.Char[]'), $n0);
        this.folds = new SectionFoldProvider(this, false);
    }

    _hashes: boolean = false;
    rules: CodeLanguageRules = null!;
    keywords!: string[];
    folds: any = null;
    static stateContinued: number = 1;

    get name(): string {
        return this._hashes ? 'Properties' : 'INI';
    }

    tokenize(line: string, state: CodeState, into: CodeToken[]) {
        let i = IniLanguage.pastSpace(line, 0);
        if (i === line.length) return CodeState.start;
        if (state.value === IniLanguage.stateContinued) return this.value(line, i, into);
        if ((($0) => ($0 === '#' || $0 === ';'))(line[i])) {
            CodeTokenLayer$add(into, i, line.length - i | 0, 'comment');
            return CodeState.start;
        }
        if (line[i] === '[') {
            let close = line.lastIndexOf(']');
            let end = close < i ? $eq.text.trimEnd(line).length : close + 1 | 0;
            CodeTokenLayer$add(into, i, end - i | 0, 'heading');
            return this.value(line, end, into);
        }
        if (this._hashes && $eq.text.compareRangeBy(line, i, 'export ', 0, 7, 'ordinal') === 0) {
            CodeTokenLayer$add(into, i, 6, 'keyword');
            i = IniLanguage.pastSpace(line, i + 6 | 0);
        }
        let sign = i;
        while (sign < line.length && (($0) => !(($0 === '=' || $0 === ':')))(line[sign])) sign = sign + 1 | 0;
        CodeTokenLayer$add(into, i, $eq.text.trimEnd(line.slice(i, sign)).length, 'property');
        CodeTokenLayer$add(into, sign, Math.min(1, line.length - sign | 0), 'operator');
        return this.value(line, sign + 1 | 0, into);
    }

    value(line: string, from: number, into: CodeToken[]) {
        let start = IniLanguage.pastSpace(line, Math.min(from, line.length));
        let variables: CodeToken[] = [];
        let end = line.length;
        let i = start;
        while (i < line.length) {
            let c = line[i];
            if ((c === '#' || c === ';') && i > 0 && $eq.text.isWhiteSpace(line[i - 1 | 0])) {
                end = i;
                break;
            }
            let past = i;
            let close: any; 
            if ((c === '"' || c === '\'') && (($0) => (($0 >= 0 && true) && (close = $0, true)))($eq.text.indexOfChar(line, c, i + 1 | 0))) past = close + 1 | 0;
            if (past > i) CodeTokenLayer$add(variables, i, past - i | 0, 'string'); else {
                past = this.variableEnd(line, i);
                CodeTokenLayer$add(variables, i, past - i | 0, 'parameter');
            }
            i = Math.max(past, i + 1 | 0);
        }
        let value = $eq.text.trimEnd(line.slice(start, end));
        let kind: $CodeTokenKindValue = IniLanguage.kindOf(value);
        if (kind !== 'plain') CodeTokenLayer$add(into, start, value.length, kind); else $eq.collections.addRange(into, variables);
        CodeTokenLayer$add(into, end, line.length - end | 0, 'comment');
        return this._hashes && end === line.length && IniLanguage.endsWithABackslash(value) ? CodeState.fromInt(IniLanguage.stateContinued) : CodeState.start;
    }

    static endsWithABackslash(value: string) {
        return (value.length - $eq.text.trimEnd(value, '\\').length | 0) % 2 === 1;
    }

    variableEnd(line: string, index: number) {
        if (line[index] !== '$' || (index + 1 | 0) >= line.length) return index;
        if (line[index + 1 | 0] === '{') {
            let close: any; 
            return (($0) => (($0 >= 0 && true) && (close = $0, true)))($eq.text.indexOfChar(line, '}', index)) ? close + 1 | 0 : index;
        }
        if (!this._hashes || !((/^\p{L}$/u.test(line[index + 1 | 0])) || line[index + 1 | 0] === '_')) return index;
        let end = index + 1 | 0;
        while (end < line.length && CodeDocument.isWordChar(line[end])) end = end + 1 | 0;
        return end;
    }

    static kindOf(value: string) {
        if (value.length === 0) return 'plain';
        if ((($0) => ((((($0 === 'true' || $0 === 'false') || $0 === 'yes') || $0 === 'no') || $0 === 'on') || $0 === 'off'))($eq.text.toLower(value, true))) return 'constant';
        let i = (($0) => ($0 === '-' || $0 === '+'))(value[0]) ? 1 : 0;
        let points = 0;
        for (let at = i; at < value.length; at = at + 1 | 0) {
            if (value[at] === '.' && at > i && (at + 1 | 0) < value.length) points = points + 1 | 0; else if (!/^[0-9]$/.test(value[at])) return 'plain';
        }
        return i < value.length && points < 2 ? 'number' : 'plain';
    }

    static pastSpace(line: string, index: number) {
        return CodeLineScan$pastSpace(line, index);
    }

    opensBlock(before: string, _state: CodeState) {
        let text = $eq.text.trimEnd(before);
        return text.length > 0 && this.rules.indentAfter.includes(text[text.length - 1]);
    }

    closesBlock(after: string) {
        return after.length > 0 && this.rules.outdentOn.includes(after[0]);
    }

    endsBlock(_before: string, _state: CodeState) {
        return false;
    }

    blocksOf(_line: string, _closing: string) {
        return 0;
    }

    continues(_before: string) {
        return '';
    }

    toString(): string {
        return 'eQuantic.UI.Code.IniLanguage';
    }
}

