import { $CodeTokenKindValue, $eq } from "../runtime-exports";
import { CodeDelimiter$keyOf } from "./CodeDelimiter$keyOf";
import { CodeDocument } from "./CodeDocument";
import { CodeLanguageRules } from "./CodeLanguageRules";
import { CodeState } from "./CodeState";
import { CodeStringStart } from "./CodeStringStart";
import { CodeStringStop } from "./CodeStringStop";
import { CodeToken } from "./CodeToken";
import { CurlyBraceLanguage } from "./CurlyBraceLanguage";

export class ShellLanguage extends CurlyBraceLanguage {
    static $interfaces = ['eQuantic.UI.Code.ICodeLanguage'];

    constructor() {
        const $$$rules$ShellLanguage: CodeLanguageRules = (() => { let $n0: CodeLanguageRules; return ($n0 = new CodeLanguageRules(), $n0.lineComment = '#', $n0.quotes = ['"', '\'', '`'], $n0.indentAfter = ['{', '('], $n0.outdentOn = ['}', ')'], $n0.indentWidth = 2, $n0); })();
        const $$$reservedWords$ShellLanguage: Set<string> = $eq.collections.hashSet<string>(false, $eq.query.concat($eq.query.where(ShellLanguage.flow, (word: string) => word !== '!'), ShellLanguage.own));
        const $$$typeWords$ShellLanguage: Set<string> = $eq.collections.hashSet<string>();
        const $$$constantWords$ShellLanguage: Set<string> = $eq.collections.hashSetOf<string>(['false', 'true']);
        super();
        if (this.$rules$ShellLanguage === undefined) this.$rules$ShellLanguage = $$$rules$ShellLanguage;
        if (this.$reservedWords$ShellLanguage === undefined) this.$reservedWords$ShellLanguage = $$$reservedWords$ShellLanguage;
        if (this.$typeWords$ShellLanguage === undefined) this.$typeWords$ShellLanguage = $$$typeWords$ShellLanguage;
        if (this.$constantWords$ShellLanguage === undefined) this.$constantWords$ShellLanguage = $$$constantWords$ShellLanguage;
    }

    declare $rules$ShellLanguage: CodeLanguageRules;
    declare $reservedWords$ShellLanguage: Set<string>;
    declare $typeWords$ShellLanguage: Set<string>;
    declare $constantWords$ShellLanguage: Set<string>;
    static stateContinued: number = 5;
    static stateEscaped: number = 6;
    static stateList: number = 7;
    static documentUnit: number = 4;

    get name(): string {
        return 'Shell';
    }

    get rules(): CodeLanguageRules {
        return this.$rules$ShellLanguage;
    }

    set rules(value: CodeLanguageRules) {
        this.$rules$ShellLanguage = value;
    }

    get expressionClose(): string {
        return ')';
    }

    get reservedWords(): Set<string> {
        return this.$reservedWords$ShellLanguage;
    }

    set reservedWords(value: Set<string>) {
        this.$reservedWords$ShellLanguage = value;
    }

    get typeWords(): Set<string> {
        return this.$typeWords$ShellLanguage;
    }

    set typeWords(value: Set<string>) {
        this.$typeWords$ShellLanguage = value;
    }

    get constantWords(): Set<string> {
        return this.$constantWords$ShellLanguage;
    }

    set constantWords(value: Set<string>) {
        this.$constantWords$ShellLanguage = value;
    }

    static $slots: any = null;
    static $failure: any = null;

    static $init(): any {
        if (ShellLanguage.$slots === null) {
            if (ShellLanguage.$failure !== null) throw ShellLanguage.$failure;
            let $slots: any = ShellLanguage.$slots = {};
            try {
                $slots.flow = null;
                $slots.own = null;
                $slots.flow = $eq.collections.hashSetOf<string>(['!', 'case', 'coproc', 'do', 'done', 'elif', 'else', 'esac', 'fi', 'for', 'function', 'if', 'in', 'select', 'then', 'time', 'until', 'while']);
                $slots.own = $eq.collections.hashSetOf<string>(['alias', 'break', 'continue', 'declare', 'eval', 'exec', 'exit', 'export', 'local', 'readonly', 'return', 'set', 'shift', 'source', 'trap', 'typeset', 'unalias', 'unset']);
            } catch ($error) {
                ShellLanguage.$slots = null;
                throw ShellLanguage.$failure = $eq.exceptions.typeInitialization('eQuantic.UI.Code.ShellLanguage', $error);
            }
        }
        return ShellLanguage.$slots;
    }

    static get flow(): Set<string> {
        return ShellLanguage.$init().flow;
    }

    static set flow(value: Set<string>) {
        ShellLanguage.$init().flow = value;
    }

    static get own(): Set<string> {
        return ShellLanguage.$init().own;
    }

    static set own(value: Set<string>) {
        ShellLanguage.$init().own = value;
    }

    tokenize(line: string, state: CodeState, into: CodeToken[]) {
        let first = into.length;
        let goesOn = (($0) => ($0 === ShellLanguage.stateContinued || $0 === ShellLanguage.stateList))(state.value);
        let after = super.tokenize(line, goesOn ? CurlyBraceLanguage.in(state, CurlyBraceLanguage.stateNormal) : state, into);
        let opened = ShellLanguage.commands(line, into, first, state);
        if (after.value !== CurlyBraceLanguage.stateNormal) return after;
        if (opened !== CurlyBraceLanguage.stateNormal) return CurlyBraceLanguage.in(after, opened);
        let ends = into.length > first ? into[into.length - 1] : CodeToken.$zero();
        return ends.kind === 'operator' && line[ends.end - 1 | 0] === '\\' && ends.end === line.length ? CurlyBraceLanguage.in(after, ShellLanguage.stateContinued) : after;
    }

    opensLineComment(line: string, index: number) {
        return line[index] === '#' && (index === 0 || $eq.text.isWhiteSpace(line[index - 1 | 0]) || (($0) => (((($0 === ';' || $0 === '(') || $0 === ')') || $0 === '&') || $0 === '|'))(line[index - 1 | 0]));
    }

    stringAt(line: string, index: number) {
        if (line[index] === '$' && (index + 1 | 0) < line.length && (($0) => ($0 === '"' || $0 === '\''))(line[index + 1 | 0])) return new CodeStringStart(index + 2 | 0, line[index + 1 | 0] === '"' ? CurlyBraceLanguage.stateQuoted : ShellLanguage.stateEscaped);
        return super.stringAt(line, index);
    }

    stringStop(line: string, from: number, state: number, expressions: boolean) {
        if (state === ShellLanguage.stateEscaped) return this.scanQuoted(line, from, '\'', state, false);
        if (state === CurlyBraceLanguage.stateSingleQuoted) {
            let close = $eq.text.indexOfChar(line, '\'', from);
            return close < 0 ? null : new CodeStringStop(close, close + 1 | 0, 'closes');
        }
        if (state < CurlyBraceLanguage.stateRawString) return this.scanQuoted(line, from, '"', state, expressions);
        if (from === 0 && ShellLanguage.closes(line, state)) return new CodeStringStop(0, line.length, 'closes');
        for (let i = from; expressions && i < line.length; i = i + 1 | 0) {
            let held: any; 
            if ((held = this.heldAt(line, i, state)) != null) return held;
            if (line[i] === '\\') i = i + 1 | 0;
        }
        return null;
    }

    spansLines(_line: string, _state: number) {
        return true;
    }

    expressionStart(line: string, index: number, state: number) {
        return ShellLanguage.isRead(state) && line[index] === '$' && CurlyBraceLanguage.repeats(line, index + 1 | 0, '(', 1) ? index + 2 | 0 : index;
    }

    nameEnd(line: string, index: number, state: number) {
        return ShellLanguage.isRead(state) ? ShellLanguage.variableEnd(line, index) : index;
    }

    static isRead(state: number) {
        return state === CurlyBraceLanguage.stateQuoted || state >= CurlyBraceLanguage.stateRawString && (state - CurlyBraceLanguage.stateRawString | 0) % 2 === 0;
    }

    numberEnd(line: string, index: number) {
        let end = index;
        while (end < line.length && /^[0-9]$/.test(line[end])) end = end + 1 | 0;
        return end === index || end === line.length || ShellLanguage.endsAWord(line[end]) ? end : index;
    }

    wordEnd(line: string, index: number) {
        if (line[index] === '$') return ShellLanguage.variableEnd(line, index);
        if ((($0) => (($0 === '=' || $0 === '[') || $0 === ']'))(line[index])) return index;
        let named = line[index] === '-' || (/^\p{L}$/u.test(line[index])) || line[index] === '_';
        let end = index;
        while (end < line.length && !ShellLanguage.endsAWord(line[end]) && (($0) => !((($0 === '$' || $0 === '[') || $0 === ']')))(line[end])) {
            if (named && (line[end] === '=' || CurlyBraceLanguage.startsAt(line, end, '+='))) return end;
            if (line[end] === '\\') {
                if ((end + 1 | 0) === line.length) return end;
                end = end + 1 | 0;
            } else if (named && !CodeDocument.isWordChar(line[end]) && !(line[index] === '-' && line[end] === '-')) named = false;
            end = end + 1 | 0;
        }
        return Math.min(end, line.length);
    }

    static endsAWord(c: string) {
        return $eq.text.isWhiteSpace(c) || (((((((((((c === '"' || c === '\'') || c === '`') || c === ';') || c === '&') || c === '|') || c === '<') || c === '>') || c === '(') || c === ')') || c === '{') || c === '}');
    }

    static variableEnd(line: string, index: number) {
        if (line[index] !== '$' || (index + 1 | 0) >= line.length) return index;
        let c = line[index + 1 | 0];
        if (((((((c === '@' || c === '*') || c === '#') || c === '?') || c === '$') || c === '!') || c === '-') || /^[0-9]$/.test(c)) return index + 2 | 0;
        if (c !== '{') return CodeDocument.isWordChar(c) ? CurlyBraceLanguage.wordCharsEnd(line, index + 1 | 0) : index;
        let opened = 0;
        for (let i = index + 1 | 0; i < line.length; i = i + 1 | 0) {
            if (line[i] === '\\') i = i + 1 | 0; else if (line[i] === '{') opened = opened + 1 | 0; else if (line[i] === '}' && (opened = opened - 1 | 0) === 0) return i + 1 | 0;
        }
        return line.length;
    }

    wordKind(word: string, _line: string, _afterIndex: number) {
        return word[0] === '$' ? 'parameter' : 'plain';
    }

    static commands(line: string, into: CodeToken[], first: number, state: CodeState) {
        let document = CurlyBraceLanguage.stateNormal;
        let opened: boolean[] = [];
        if (state.value === ShellLanguage.stateList) $eq.collections.listAdd(opened, true);
        let command = state.value === CurlyBraceLanguage.stateNormal;
        let branch = first;
        let [listed, named, valued, file, quoted] = [false, false, false, false, false];
        for (let at = first; at < into.length; at = at + 1 | 0) {
            let token = into[at];
            let glued = at > first && into[at - 1 | 0].end === token.start;
            if (!glued) valued = false;
            let inValue = opened.length > 0 && opened[opened.length - 1];
            if ((($0) => ($0 === 'operator' || $0 === 'punctuation'))(token.kind)) {
                named = false;
                for (let i = token.start; i < token.end; i = i + 1 | 0) {
                    let c = line[i];
                    let before = i > 0 ? line[i - 1 | 0] : '\u0000';
                    let next = (i + 1 | 0) < line.length ? line[i + 1 | 0] : ' ';
                    if (c === '(') {
                        if (before === '(' && opened.length > 0) $eq.collections.listSet(opened, opened.length - 1, true);
                        inValue = (before === '(' || before === '=') || before !== '$' && opened.length > 0 && opened[opened.length - 1];
                        $eq.collections.listAdd(opened, inValue);
                        command = !inValue;
                        file = false;
                    } else if (c === ')') {
                        command = opened.length === 0 && state.around == null;
                        for (let j = branch; command && j < at; j = j + 1 | 0) if ((($0) => ($0 === 'function' || $0 === 'keyword'))(into[j].kind)) $eq.collections.listSet(into, j, $eq.withPatch(into[j], { kind: 'plain' }));
                        if (command) branch = at + 1 | 0;
                        if (opened.length > 0) $eq.collections.listRemoveAt(opened, opened.length - 1 | 0);
                        inValue = opened.length > 0 && opened[opened.length - 1];
                    } else if (inValue) continue; else if (c === ';') {
                        command = before !== ';';
                        listed = false;
                        if (!command) branch = at + 1 | 0;
                    } else if (c === '`') {
                        quoted = !quoted;
                        command = quoted;
                    } else if (c === '|' || c === '&' && !((before === '>' || before === '<')) && next !== '>') command = true; else if (c === '{' && $eq.text.isWhiteSpace(next)) command = true; else if (c === '[') command = false; else if ((c === '<' || c === '>')) file = true;
                }
                if (!inValue && document === CurlyBraceLanguage.stateNormal && token.length === 2 && CurlyBraceLanguage.startsAt(line, token.start, '<<')) document = ShellLanguage.documentAt(line, token.end);
                continue;
            }
            if (token.kind === 'comment') continue;
            if (token.kind !== 'plain' || inValue || file || glued && !ShellLanguage.startsAWord(line, token.start)) {
                if (!file && !(valued && glued)) command = false;
                file = false;
                continue;
            }
            let word = line.slice(token.start, token.end);
            let kind: $CodeTokenKindValue = 'plain';
            if (token.end < line.length && (line[token.end] === '=' || CurlyBraceLanguage.startsAt(line, token.end, '+=')) && word[0] !== '-') {
                $eq.collections.listSet(into, at, $eq.withPatch(token, { kind: 'parameter' }));
                valued = true;
                continue;
            }
            if (word[0] === '-' && word.length > 1) kind = 'property'; else if (named || command && token.end < line.length && line[token.end] === '[') kind = 'parameter'; else if ((word === 'true' || word === 'false')) kind = 'constant'; else if (listed && word === 'in' || word === 'esac' && branch === at) kind = 'keyword'; else if (command) kind = ShellLanguage.flow.has(word) || ShellLanguage.own.has(word) ? 'keyword' : 'function';
            if (kind !== 'plain') $eq.collections.listSet(into, at, $eq.withPatch(token, { kind: kind }));
            if (word === 'in') branch = at + 1 | 0;
            let runs = command && kind === 'keyword' && ShellLanguage.flow.has(word);
            listed = listed ? word !== 'in' : runs && ((word === 'for' || word === 'case') || word === 'select');
            named = runs && (word === 'for' || word === 'select');
            command = runs && !(((((((word === 'fi' || word === 'done') || word === 'esac') || word === 'for') || word === 'case') || word === 'select') || word === 'in'));
        }
        if (document !== CurlyBraceLanguage.stateNormal) return document;
        return opened.length > 0 && opened[0] ? ShellLanguage.stateList : CurlyBraceLanguage.stateNormal;
    }

    static startsAWord(line: string, start: number) {
        return ShellLanguage.endsAWord(line[start - 1 | 0]) && (($0) => !((($0 === '"' || $0 === '\'') || $0 === '}')))(line[start - 1 | 0]);
    }

    static documentAt(line: string, index: number) {
        let tabs = index < line.length && line[index] === '-';
        let start = CurlyBraceLanguage.pastSpace(line, tabs ? index + 1 | 0 : index);
        let end = start;
        while (end < line.length && ((($0) => (($0 === '"' || $0 === '\'') || $0 === '\\'))(line[end]) || !ShellLanguage.endsAWord(line[end]))) end = end + 1 | 0;
        let word = line.slice(start, end);
        let plain = word.includes('"') || word.includes('\'') || word.includes('\\');
        if (plain) word = $eq.text.replace($eq.text.replace($eq.text.replace(word, '"', '', 'ordinal'), '\'', '', 'ordinal'), '\\', '', 'ordinal');
        return word.length === 0 ? 0 : ((CurlyBraceLanguage.stateRawString + Math.imul(CodeDelimiter$keyOf(word), ShellLanguage.documentUnit) | 0) + (tabs ? 2 : 0) | 0) + (plain ? 1 : 0) | 0;
    }

    static closes(line: string, state: number) {
        let document = state - CurlyBraceLanguage.stateRawString | 0;
        let word = document % ShellLanguage.documentUnit >= 2 ? $eq.text.trimStart(line, '\t') : line;
        return word.length > 0 && CodeDelimiter$keyOf(word) === Math.trunc(document / ShellLanguage.documentUnit);
    }

    opensBlock(before: string) {
        before = $eq.text.trimEnd($eq.text.trimEnd(before), '\\');
        let tokens = this.written(before);
        if (tokens.length === 0) return false;
        let last = before.slice(tokens[tokens.length - 1].start, tokens[tokens.length - 1].end);
        if (tokens[tokens.length - 1].kind === 'keyword') return (((last === 'then' || last === 'do') || last === 'else') || last === 'in');
        if (tokens[tokens.length - 1].kind !== 'punctuation') return false;
        return (($0) => ($0 === '{' || $0 === '('))(last[last.length - 1]) || last[last.length - 1] === ')' && !before.includes('(');
    }

    closesBlock(after: string) {
        if (after.length === 0) return false;
        let word = after.slice(0, CurlyBraceLanguage.wordCharsEnd(after, 0));
        return (($0) => ($0 === '}' || $0 === ')'))(after[0]) || ((((word === 'fi' || word === 'done') || word === 'esac') || word === 'else') || word === 'elif');
    }

    endsBlock(before: string) {
        if (!$eq.text.contains(before, ';;', 'ordinal')) return false;
        let tokens = this.written(before);
        if (tokens.length === 0 || !$eq.text.endsWith(before.slice(0, tokens[tokens.length - 1].end), ';;', 'ordinal')) return false;
        let open = 0;
        for (const token of $eq.collections.listWalk(tokens)) {
            if (token.kind !== 'punctuation') continue;
            for (let i = token.start; i < token.end; i = i + 1 | 0) {
                if (before[i] === '(') open = open + 1 | 0; else if (before[i] === ')' && (open = open - 1 | 0) < 0) return false;
            }
        }
        return true;
    }

    written(line: string) {
        let tokens: CodeToken[] = [];
        this.tokenize(line, CodeState.start, tokens);
        if (tokens.length > 0 && tokens[tokens.length - 1].kind === 'comment') $eq.collections.listRemoveAt(tokens, tokens.length - 1 | 0);
        return tokens;
    }

    toJSON() {
        return $eq.json(this);
    }

    toString(): string {
        return 'eQuantic.UI.Code.ShellLanguage';
    }
}

