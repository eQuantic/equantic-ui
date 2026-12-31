import { $eq } from "../runtime-exports";
import { CodeDelimiter$keyOf } from "./CodeDelimiter$keyOf";
import { CodeDocument } from "./CodeDocument";
import { CodeLanguageRules } from "./CodeLanguageRules";
import { CodeState } from "./CodeState";
import { CodeStringStart } from "./CodeStringStart";
import { CodeStringStop } from "./CodeStringStop";
import { CodeToken } from "./CodeToken";
import { CurlyBraceLanguage } from "./CurlyBraceLanguage";

export class SqlLanguage extends CurlyBraceLanguage {
    static $interfaces = ['eQuantic.UI.Code.ICodeLanguage'];

    constructor() {
        const $$$rules$SqlLanguage: CodeLanguageRules = (() => { let $n0: CodeLanguageRules; return ($n0 = new CodeLanguageRules(), $n0.lineComment = '--', $n0.blockComment = ['/*', '*/'], $n0.indentAfter = $eq.held(['('], '<>z__ReadOnlySingleElementList`1[System.Char]'), $n0.outdentOn = $eq.held([')'], '<>z__ReadOnlySingleElementList`1[System.Char]'), $n0.indentWidth = 2, $n0); })();
        const $$$reservedWords$SqlLanguage: Set<string> = $eq.collections.hashSetOf<string>(['add', 'all', 'alter', 'and', 'any', 'as', 'asc', 'authorization', 'begin', 'between', 'by', 'cascade', 'case', 'cast', 'check', 'close', 'collate', 'column', 'commit', 'constraint', 'create', 'cross', 'cube', 'cursor', 'database', 'declare', 'default', 'deferrable', 'deferred', 'delete', 'desc', 'describe', 'distinct', 'do', 'drop', 'each', 'else', 'elseif', 'elsif', 'end', 'escape', 'except', 'exception', 'exec', 'execute', 'exists', 'explain', 'fetch', 'filter', 'following', 'for', 'foreign', 'from', 'full', 'function', 'grant', 'group', 'grouping', 'having', 'if', 'ignore', 'ilike', 'in', 'index', 'inner', 'insert', 'instead', 'intersect', 'into', 'is', 'isolation', 'join', 'key', 'language', 'lateral', 'left', 'like', 'limit', 'loop', 'materialized', 'merge', 'minus', 'natural', 'next', 'no', 'not', 'nulls', 'of', 'offset', 'on', 'only', 'open', 'or', 'order', 'outer', 'over', 'partition', 'pragma', 'preceding', 'primary', 'procedure', 'raise', 'range', 'recursive', 'references', 'rename', 'replace', 'restrict', 'return', 'returning', 'returns', 'revoke', 'right', 'rollback', 'rollup', 'row', 'rows', 'savepoint', 'schema', 'select', 'sequence', 'set', 'sets', 'some', 'table', 'temporary', 'then', 'ties', 'to', 'top', 'transaction', 'trigger', 'truncate', 'unbounded', 'union', 'unique', 'update', 'use', 'using', 'values', 'view', 'when', 'where', 'while', 'window', 'with', 'without']);
        const $$$typeWords$SqlLanguage: Set<string> = $eq.collections.hashSetOf<string>(['bigint', 'bigserial', 'binary', 'bit', 'blob', 'bool', 'boolean', 'bytea', 'char', 'character', 'clob', 'date', 'datetime', 'datetime2', 'datetimeoffset', 'decimal', 'double', 'float', 'int', 'integer', 'interval', 'json', 'jsonb', 'mediumint', 'money', 'nchar', 'ntext', 'numeric', 'nvarchar', 'real', 'serial', 'smallint', 'smallserial', 'text', 'time', 'timestamp', 'timestamptz', 'tinyint', 'uniqueidentifier', 'uuid', 'varbinary', 'varchar', 'varying']);
        const $$$constantWords$SqlLanguage: Set<string> = $eq.collections.hashSetOf<string>(['current_date', 'current_time', 'current_timestamp', 'current_user', 'false', 'null', 'true']);
        super();
        if (this.$rules$SqlLanguage === undefined) this.$rules$SqlLanguage = $$$rules$SqlLanguage;
        if (this.$reservedWords$SqlLanguage === undefined) this.$reservedWords$SqlLanguage = $$$reservedWords$SqlLanguage;
        if (this.$typeWords$SqlLanguage === undefined) this.$typeWords$SqlLanguage = $$$typeWords$SqlLanguage;
        if (this.$constantWords$SqlLanguage === undefined) this.$constantWords$SqlLanguage = $$$constantWords$SqlLanguage;
    }

    declare $rules$SqlLanguage: CodeLanguageRules;
    declare $reservedWords$SqlLanguage: Set<string>;
    declare $typeWords$SqlLanguage: Set<string>;
    declare $constantWords$SqlLanguage: Set<string>;
    static stateEscaped: number = 5;

    get name(): string {
        return 'SQL';
    }

    get rules(): CodeLanguageRules {
        return this.$rules$SqlLanguage;
    }

    set rules(value: CodeLanguageRules) {
        this.$rules$SqlLanguage = value;
    }

    get nestsBlockComments(): boolean {
        return true;
    }

    get reservedWords(): Set<string> {
        return this.$reservedWords$SqlLanguage;
    }

    set reservedWords(value: Set<string>) {
        this.$reservedWords$SqlLanguage = value;
    }

    get typeWords(): Set<string> {
        return this.$typeWords$SqlLanguage;
    }

    set typeWords(value: Set<string>) {
        this.$typeWords$SqlLanguage = value;
    }

    get constantWords(): Set<string> {
        return this.$constantWords$SqlLanguage;
    }

    set constantWords(value: Set<string>) {
        this.$constantWords$SqlLanguage = value;
    }

    static $slots: any = null;
    static $failure: any = null;

    static $init(): any {
        if (SqlLanguage.$slots === null) {
            if (SqlLanguage.$failure !== null) throw SqlLanguage.$failure;
            let $slots: any = SqlLanguage.$slots = {};
            try {
                $slots.clause = null;
                $slots.clauses = null;
                $slots.starts = null;
                $slots.clause = $eq.collections.hashSetOf<string>(['delete', 'from', 'group', 'having', 'insert', 'merge', 'order', 'returning', 'select', 'set', 'update', 'values', 'where', 'with']);
                $slots.clauses = $eq.collections.hashSetOf<string>(['from', 'group by', 'having', 'order by', 'returning', 'select', 'select distinct', 'set', 'values', 'where', 'with']);
                $slots.starts = $eq.collections.hashSetOf<string>(['select', 'select distinct', 'with']);
            } catch ($error) {
                SqlLanguage.$slots = null;
                throw SqlLanguage.$failure = $eq.exceptions.typeInitialization('eQuantic.UI.Code.SqlLanguage', $error);
            }
        }
        return SqlLanguage.$slots;
    }

    static get clause(): Set<string> {
        return SqlLanguage.$init().clause;
    }

    static set clause(value: Set<string>) {
        SqlLanguage.$init().clause = value;
    }

    static get clauses(): Set<string> {
        return SqlLanguage.$init().clauses;
    }

    static set clauses(value: Set<string>) {
        SqlLanguage.$init().clauses = value;
    }

    static get starts(): Set<string> {
        return SqlLanguage.$init().starts;
    }

    static set starts(value: Set<string>) {
        SqlLanguage.$init().starts = value;
    }

    stringAt(line: string, index: number) {
        let c = line[index];
        if (c === '\'') return new CodeStringStart(index + 1 | 0, CurlyBraceLanguage.stateSingleQuoted);
        if (c === '$') {
            let past = SqlLanguage.dollarsEnd(line, index);
            if (past < 0 || $eq.text.indexOf(line, line.slice(index, past), past, 'ordinal') < 0) return null;
            return new CodeStringStart(past, SqlLanguage.betweenDollars(line.slice(index, past)));
        }
        if (!CurlyBraceLanguage.repeats(line, index + 1 | 0, '\'', 1) || index > 0 && CodeDocument.isWordChar(line[index - 1 | 0])) return null;
        return (($0) => ((($0 === 'E' || $0 === 'N') || $0 === 'B') || $0 === 'X'))($eq.text.toUpper(c, true)) ? new CodeStringStart(index + 2 | 0, (c === 'e' || c === 'E') ? SqlLanguage.stateEscaped : CurlyBraceLanguage.stateSingleQuoted) : null;
    }

    stringStop(line: string, from: number, state: number, _expressions: boolean) {
        if (state < CurlyBraceLanguage.stateRawString) return state === SqlLanguage.stateEscaped ? this.scanQuoted(line, from, '\'', state, false) : SqlLanguage.closesAt($eq.text.indexOfChar(line, '\'', from), 1);
        for (let i = $eq.text.indexOfChar(line, '$', from); i >= 0; i = (i + 1 | 0) < line.length ? $eq.text.indexOfChar(line, '$', i + 1 | 0) : -1) {
            let past = SqlLanguage.dollarsEnd(line, i);
            if (past > 0 && SqlLanguage.betweenDollars(line.slice(i, past)) === state) return SqlLanguage.closesAt(i, past - i | 0);
        }
        return null;
    }

    static closesAt(index: number, length: number) {
        return index < 0 ? null : new CodeStringStop(index, index + length | 0, 'closes');
    }

    static betweenDollars(mark: string) {
        return CurlyBraceLanguage.stateRawString + CodeDelimiter$keyOf(mark) | 0;
    }

    static dollarsEnd(line: string, index: number) {
        let end = CurlyBraceLanguage.wordCharsEnd(line, index + 1 | 0);
        return end < line.length && line[end] === '$' ? end + 1 | 0 : -1;
    }

    spansLines(_line: string, _state: number) {
        return true;
    }

    wordEnd(line: string, index: number) {
        let c = line[index];
        let next = (index + 1 | 0) < line.length ? line[index + 1 | 0] : '\u0000';
        if (c === '"') {
            let close: any; 
            return (($0) => (($0 >= 0 && true) && (close = $0, true)))($eq.text.indexOfChar(line, '"', index + 1 | 0)) ? close + 1 | 0 : index;
        }
        if (c === '`') return CurlyBraceLanguage.quotedNameEnd(line, index);
        if (c === '[' && ((/^\p{L}$/u.test(next)) || next === '_') && !(index > 0 && (CodeDocument.isWordChar(line[index - 1 | 0]) || (($0) => ($0 === ']' || $0 === ')'))(line[index - 1 | 0])))) {
            let end: any; 
            return (($0) => (($0 >= 0 && true) && (end = $0, true)))($eq.text.indexOfChar(line, ']', index + 1 | 0)) ? end + 1 | 0 : index;
        }
        if (c === '?') return (next === '|' || next === '&') ? index : index + 1 | 0;
        if (c === '@') return CurlyBraceLanguage.wordCharsEnd(line, next === '@' ? index + 2 | 0 : index + 1 | 0);
        if (c === '$') return /^[0-9]$/.test(next) ? CurlyBraceLanguage.wordCharsEnd(line, index + 1 | 0) : Math.max(SqlLanguage.dollarsEnd(line, index), index);
        if (c === ':') return ((/^\p{L}$/u.test(next)) || next === '_') && !(index > 0 && (line[index - 1 | 0] === ':' || CodeDocument.isWordChar(line[index - 1 | 0]))) ? CurlyBraceLanguage.wordCharsEnd(line, index + 1 | 0) : index;
        return super.wordEnd(line, index);
    }

    wordKind(word: string, line: string, afterIndex: number) {
        if ((($0) => (($0 === '"' || $0 === '`') || $0 === '['))(word[0])) return 'property';
        if (word[word.length - 1] === '$') return 'punctuation';
        if ((($0) => ((($0 === '@' || $0 === '$') || $0 === ':') || $0 === '?'))(word[0])) return 'parameter';
        let start = afterIndex - word.length | 0;
        let called = CurlyBraceLanguage.nextNonSpace(line, afterIndex) === '(';
        if (start === 0 || line[start - 1 | 0] !== '.') {
            let lower = $eq.text.toLower(word, true);
            if (this.reservedWords.has(lower)) return 'keyword';
            if (this.constantWords.has(lower)) return 'constant';
            if (this.typeWords.has(lower)) return 'type';
        }
        return called ? 'function' : 'plain';
    }

    opensBlock(before: string, state: CodeState) {
        let tokens: CodeToken[] = [];
        this.tokenize(before, state, tokens);
        while (tokens.length > 0 && tokens[tokens.length - 1].kind === 'comment') $eq.collections.listRemoveAt(tokens, tokens.length - 1 | 0);
        if (tokens.length === 0) return false;
        let last = $eq.text.toLower(before.slice(tokens[tokens.length - 1].start, tokens[tokens.length - 1].end), true);
        if (last[last.length - 1] === '(') return tokens[tokens.length - 1].kind === 'punctuation';
        if (tokens[tokens.length - 1].kind !== 'keyword') return false;
        if (((((((last === 'begin' || last === 'then') || last === 'else') || last === 'loop') || last === 'case') || last === 'do') || last === 'declare')) return true;
        return SqlLanguage.clauses.has($eq.text.toLower(before.slice(tokens[0].start, tokens[tokens.length - 1].end), true));
    }

    closesBlock(after: string) {
        if (after.startsWith(')')) return true;
        let word = $eq.text.toLower(after.slice(0, CurlyBraceLanguage.wordCharsEnd(after, 0)), true);
        if (((word === 'end' || word === 'elsif') || word === 'elseif')) return true;
        let line = $eq.text.toLower($eq.text.trimEnd(after), true);
        return line === 'else' || SqlLanguage.clauses.has(line) && !SqlLanguage.starts.has(line);
    }

    blocksOf(line: string, closing: string) {
        let tokens: CodeToken[] = [];
        this.tokenize(line, CodeState.start, tokens);
        let words = $eq.linq.toArray($eq.query.select($eq.query.where(tokens, (token) => token.kind === 'keyword'), (token) => $eq.text.toLower(line.slice(token.start, token.end), true)));
        if (words.length === 0 || $eq.text.startsWith(line.slice(CurlyBraceLanguage.pastSpace(line, 0)), '--', 'ordinal')) return 0;
        let first = words[0];
        let word = $eq.text.toLower(closing.slice(0, CurlyBraceLanguage.wordCharsEnd(closing, 0)), true);
        if (!((((word === 'end' || word === 'else') || word === 'elsif') || word === 'elseif'))) return SqlLanguage.clause.has(first) ? 1 : 0;
        if (word !== 'end' && first === 'when') return 1;
        let blocks = first === 'if' || first === 'while' && words.includes('do') ? 1 : 0;
        for (let i = 0; i < words.length; i = i + 1 | 0) {
            if (words[i] === 'end') blocks = blocks - 1 | 0; else if ((($0) => (($0 === 'begin' || $0 === 'case') || $0 === 'loop'))(words[i]) && (i === 0 || words[i - 1 | 0] !== 'end')) blocks = blocks + 1 | 0;
        }
        return blocks;
    }

    toJSON() {
        return $eq.json(this);
    }

    toString(): string {
        return 'eQuantic.UI.Code.SqlLanguage';
    }
}

