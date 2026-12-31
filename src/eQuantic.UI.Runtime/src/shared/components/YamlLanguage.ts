import { $eq } from "../runtime-exports";
import { CodeLanguageRules } from "./CodeLanguageRules";
import { CodeLineScan$nextQuote } from "./CodeLineScan$nextQuote";
import { CodeLineScan$pastSpace } from "./CodeLineScan$pastSpace";
import { CodeState } from "./CodeState";
import { CodeToken } from "./CodeToken";
import { CodeTokenLayer$add } from "./CodeTokenLayer$add";
import { IndentationFoldProvider } from "./IndentationFoldProvider";

export class YamlLanguage {
    static $interfaces = ['eQuantic.UI.Code.ICodeLanguage'];

    constructor() {
        this.rules = (() => { let $n0: CodeLanguageRules; return ($n0 = new CodeLanguageRules(), $n0.lineComment = '#', $n0.brackets = $eq.held([['[', ']'], ['{', '}']], '<>z__ReadOnlyArray`1[System.ValueTuple`2[System.Char,System.Char]]'), $n0.indentAfter = $eq.held([':', '[', '{'], '<>z__ReadOnlyArray`1[System.Char]'), $n0.outdentOn = $eq.held([']', '}'], '<>z__ReadOnlyArray`1[System.Char]'), $n0.indentWidth = 2, $n0.blocksEndByIndentation = true, $n0); })();
        this.keywords = ['false', 'null', 'true'];
        this.folds = new IndentationFoldProvider(2, true);
    }

    rules!: CodeLanguageRules;
    keywords!: string[];
    folds!: any;
    static shapes: number = 4;
    static inDoubleQuotes: number = 1;
    static inSingleQuotes: number = 2;
    static inBlock: number = 3;
    static mostOpen: number = 255;

    get name(): string {
        return 'YAML';
    }

    tokenize(line: string, state: CodeState, into: CodeToken[]) {
        let i = YamlLanguage.pastSpace(line, 0);
        let count = Math.trunc(state.value / YamlLanguage.shapes);
        let shape = state.value % YamlLanguage.shapes;
        if (i === line.length) return state;
        if (shape === YamlLanguage.inBlock) {
            if (i >= count && !YamlLanguage.isMarker(line)) {
                CodeTokenLayer$add(into, i, line.length - i | 0, 'string');
                return state;
            }
            count = shape = 0;
        }
        if (i === 0 && (($0) => !(($0 === ']' || $0 === '}')))(line[0])) count = shape = 0;
        if (shape !== 0) {
            let quote = shape === YamlLanguage.inDoubleQuotes ? '"' : '\'';
            let close = YamlLanguage.quoteEnd(line, i, quote);
            CodeTokenLayer$add(into, i, (close < 0 ? line.length : close) - i | 0, 'string');
            if (close < 0) return state;
            i = close;
        } else if (i === 0 && YamlLanguage.isMarker(line)) {
            CodeTokenLayer$add(into, 0, 3, 'punctuation');
            i = 3;
        } else if (line[0] === '%') {
            CodeTokenLayer$add(into, 0, line.length, 'attribute');
            return CodeState.start;
        }
        let node = shape === 0;
        let column = i;
        let keyed = false;
        while (i < line.length) {
            let c = line[i];
            if ($eq.text.isWhiteSpace(c)) {
                i = i + 1 | 0;
                continue;
            }
            if (c === '#' && (i === 0 || $eq.text.isWhiteSpace(line[i - 1 | 0]))) {
                CodeTokenLayer$add(into, i, line.length - i | 0, 'comment');
                break;
            }
            let alone = (i + 1 | 0) === line.length || $eq.text.isWhiteSpace(line[i + 1 | 0]);
            if (count === 0 && node && (c === '-' || c === '?') && alone) {
                column = i;
                keyed = true;
                CodeTokenLayer$add(into, i, 1, 'punctuation');
                i = i + 1 | 0;
                continue;
            }
            if (c === ':' && (alone || count > 0)) {
                CodeTokenLayer$add(into, i, 1, 'punctuation');
                i = i + 1 | 0;
                continue;
            }
            if ((((c === '[' || c === '{') || c === ']') || c === '}') || c === ',' && count > 0) {
                if ((c === '[' || c === '{')) count = Math.min(count + 1 | 0, YamlLanguage.mostOpen); else if (c !== ',') count = Math.max(count - 1 | 0, 0);
                CodeTokenLayer$add(into, i, 1, 'punctuation');
                node = false;
                i = i + 1 | 0;
                continue;
            }
            let header: any; 
            if ((c === '|' || c === '>') && count === 0 && (($0) => (($0 > 0 && true) && (header = $0, true)))(YamlLanguage.blockEnd(line, i))) {
                CodeTokenLayer$add(into, i, header - i | 0, 'operator');
                YamlLanguage.comment(line, header, into);
                return CodeState.fromInt(Math.imul((keyed ? column + 1 | 0 : column), YamlLanguage.shapes) + YamlLanguage.inBlock | 0);
            }
            if (((c === '&' || c === '*') || c === '!') && (!alone || c === '!')) {
                let end = i + 1 | 0;
                while (end < line.length && !$eq.text.isWhiteSpace(line[end]) && !(count > 0 && (($0) => (($0 === ',' || $0 === ']') || $0 === '}'))(line[end]))) end = end + 1 | 0;
                CodeTokenLayer$add(into, i, end - i | 0, c === '!' ? 'type' : 'attribute');
                i = end;
                continue;
            }
            let past = (c === '"' || c === '\'') ? YamlLanguage.quoteEnd(line, i + 1 | 0, c) : YamlLanguage.plainEnd(line, i, count > 0);
            if (past < 0) {
                CodeTokenLayer$add(into, i, line.length - i | 0, 'string');
                return CodeState.fromInt(Math.imul(count, YamlLanguage.shapes) + (c === '"' ? YamlLanguage.inDoubleQuotes : YamlLanguage.inSingleQuotes) | 0);
            }
            let key = YamlLanguage.isKey(line, past, count > 0 && (c === '"' || c === '\''));
            if (key && count === 0) {
                column = i;
                keyed = true;
            }
            CodeTokenLayer$add(into, i, past - i | 0, key ? 'property' : (c === '"' || c === '\'') ? 'string' : YamlLanguage.kindOf(line.slice(i, past)));
            node = false;
            i = past;
        }
        return CodeState.fromInt(Math.imul(count, YamlLanguage.shapes));
    }

    opensBlock(before: string, _state: CodeState) {
        let tokens: CodeToken[] = [];
        let after = this.tokenize(before, CodeState.start, tokens);
        if (after.value % YamlLanguage.shapes === YamlLanguage.inBlock) return true;
        while (tokens.length > 0 && tokens[tokens.length - 1].kind === 'comment') $eq.collections.listRemoveAt(tokens, tokens.length - 1 | 0);
        return tokens.length > 0 && tokens[tokens.length - 1].kind === 'punctuation' && this.rules.indentAfter.includes(before[tokens[tokens.length - 1].end - 1 | 0]);
    }

    continues(before: string) {
        let start = YamlLanguage.pastSpace(before, 0);
        let i = start;
        let last = start;
        while (i < before.length && before[i] === '-' && ((i + 1 | 0) === before.length || $eq.text.isWhiteSpace(before[i + 1 | 0]))) {
            last = i;
            i = YamlLanguage.pastSpace(before, i + 1 | 0);
        }
        if (i === start) return '';
        if (i === before.length) return null;
        let tokens: CodeToken[] = [];
        let after = this.tokenize(before, CodeState.start, tokens);
        if ($eq.query.any(tokens, (token) => token.start === i && token.kind === 'property')) return ' '.repeat(i - start | 0);
        if ($eq.equals(after, CodeState.start)) return ' '.repeat(last - start | 0) + before.slice(last, i);
        return this.opensBlock(before, CodeState.start) ? '' : ' '.repeat(i - start | 0);
    }

    static isMarker(line: string) {
        return ($eq.text.compareRangeBy(line, 0, '---', 0, 3, 'ordinal') === 0 || $eq.text.compareRangeBy(line, 0, '...', 0, 3, 'ordinal') === 0) && (line.length === 3 || $eq.text.isWhiteSpace(line[3]));
    }

    static isKey(line: string, end: number, tight: boolean) {
        let colon = YamlLanguage.pastSpace(line, end);
        return colon < line.length && line[colon] === ':' && (tight || (colon + 1 | 0) === line.length || $eq.text.isWhiteSpace(line[colon + 1 | 0]));
    }

    static plainEnd(line: string, index: number, bracketed: boolean) {
        let end = index;
        for (let i = index; i < line.length; i = i + 1 | 0) {
            let c = line[i];
            if ($eq.text.isWhiteSpace(c)) continue;
            if (c === '#' && i > index && $eq.text.isWhiteSpace(line[i - 1 | 0])) break;
            if (c === ':' && ((i + 1 | 0) === line.length || $eq.text.isWhiteSpace(line[i + 1 | 0]) || bracketed && (($0) => (($0 === ',' || $0 === ']') || $0 === '}'))(line[i + 1 | 0]))) break;
            if (bracketed && ((((c === ',' || c === '[') || c === ']') || c === '{') || c === '}')) break;
            end = i + 1 | 0;
        }
        return Math.max(end, index + 1 | 0);
    }

    static quoteEnd(line: string, from: number, quote: string) {
        for (let i = CodeLineScan$nextQuote(line, from, quote); i < line.length; i = CodeLineScan$nextQuote(line, i + 2 | 0, quote)) {
            if (quote === '"' || (i + 1 | 0) === line.length || line[i + 1 | 0] !== quote) return i + 1 | 0;
        }
        return -1;
    }

    static blockEnd(line: string, index: number) {
        let end = index + 1 | 0;
        while (end < line.length && ((($0) => ($0 === '+' || $0 === '-'))(line[end]) || /^[0-9]$/.test(line[end]))) end = end + 1 | 0;
        let next = YamlLanguage.pastSpace(line, end);
        return next === line.length || line[next] === '#' && next > end ? end : -1;
    }

    static comment(line: string, index: number, into: CodeToken[]) {
        let start = YamlLanguage.pastSpace(line, index);
        CodeTokenLayer$add(into, start, line.length - start | 0, 'comment');
    }

    static kindOf(value: string) {
        if ((((((((((value === '~' || value === 'null') || value === 'Null') || value === 'NULL') || value === 'true') || value === 'True') || value === 'TRUE') || value === 'false') || value === 'False') || value === 'FALSE')) return 'constant';
        return YamlLanguage.isNumber(value) ? 'number' : 'string';
    }

    static isNumber(value: string) {
        let i = (($0) => ($0 === '-' || $0 === '+'))(value[0]) ? 1 : 0;
        let rest = value.slice(i);
        if ((((((rest === '.inf' || rest === '.Inf') || rest === '.INF') || rest === '.nan') || rest === '.NaN') || rest === '.NAN')) return true;
        if (rest.length > 2 && rest[0] === '0' && (($0) => ($0 === 'x' || $0 === 'o'))(rest[1])) return $eq.query.all(rest.slice(2), $eq.delegates.ofStatic('bool char.IsAsciiHexDigit(char)', (c: string) => /^[0-9A-Fa-f]$/.test(c)));
        let digits = 0;
        let points = 0;
        for (let at = 0; at < rest.length; at = at + 1 | 0) {
            let c = rest[at];
            if (/^[0-9]$/.test(c)) digits = digits + 1 | 0; else if (c === '.' && points === 0) points = points + 1 | 0; else if ((c === 'e' || c === 'E') && digits > 0) {
                let power = (at + 1 | 0) < rest.length && (($0) => ($0 === '-' || $0 === '+'))(rest[at + 1 | 0]) ? rest.slice(at + 2 | 0) : rest.slice(at + 1 | 0);
                return power.length > 0 && $eq.query.all(power, $eq.delegates.ofStatic('bool char.IsAsciiDigit(char)', (c: string) => /^[0-9]$/.test(c)));
            } else return false;
        }
        return digits > 0;
    }

    static pastSpace(line: string, index: number) {
        return CodeLineScan$pastSpace(line, index);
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

    toString(): string {
        return 'eQuantic.UI.Code.YamlLanguage';
    }
}

