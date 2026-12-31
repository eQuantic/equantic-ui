import { $CodeTokenKindValue } from "../runtime-exports";
import { CodeDocument } from "./CodeDocument";
import { CodeLanguageRules } from "./CodeLanguageRules";
import { CodeToken } from "./CodeToken";
import { typeInitialization as $eq$exceptions$typeInitialization } from "../../utils/exceptions";
import { hashSetOf as $eq$collections$hashSetOf } from "../../utils/hash-set";
import { toArray as $eq$linq$toArray } from "../../utils/linq";
import { removeAt as $eq$collections$listRemoveAt } from "../../utils/list";
import { listAdd as $eq$collections$listAdd, listSet as $eq$collections$listSet } from "../../utils/list-version";
import { held as $eq$held } from "../../utils/marks";
import * as $eq$query from "../../utils/query";
import { indexOf as $eq$text$indexOf } from "../../utils/string-search";
import { withPatch as $eq$withPatch } from "../../utils/with-patch";

export class PythonLanguage {
    static $interfaces = ['eQuantic.UI.Code.ICodeLanguage'];

    constructor() {
        this.rules = (() => { let $n0: CodeLanguageRules; return ($n0 = new CodeLanguageRules(), $n0.lineComment = '#', $n0.indentAfter = $eq$held([':', '(', '[', '{'], '<>z__ReadOnlyArray`1[System.Char]'), $n0.outdentOn = $eq$held([')', ']', '}'], '<>z__ReadOnlyArray`1[System.Char]'), $n0.indentWidth = 4, $n0); })();
    }

    rules!: CodeLanguageRules;
    static normal: number = 0;
    static tripleDouble: number = 1;
    static tripleSingle: number = 2;

    get name(): string {
        return 'Python';
    }

    get keywords(): string[] {
        return PythonLanguage.words;
    }

    static $slots: any = null;
    static $failure: any = null;

    static $init(): any {
        if (PythonLanguage.$slots === null) {
            if (PythonLanguage.$failure !== null) throw PythonLanguage.$failure;
            let $slots: any = PythonLanguage.$slots = {};
            try {
                $slots.reserved = null;
                $slots.builtins = null;
                $slots.constants = null;
                $slots.words = null;
                $slots.reserved = $eq$collections$hashSetOf<string>(['and', 'as', 'assert', 'async', 'await', 'break', 'class', 'continue', 'def', 'del', 'elif', 'else', 'except', 'finally', 'for', 'from', 'global', 'if', 'import', 'in', 'is', 'lambda', 'match', 'nonlocal', 'not', 'or', 'pass', 'raise', 'return', 'try', 'while', 'with', 'yield']);
                $slots.builtins = $eq$collections$hashSetOf<string>(['bool', 'bytes', 'dict', 'float', 'frozenset', 'int', 'list', 'object', 'set', 'str', 'tuple', 'type']);
                $slots.constants = $eq$collections$hashSetOf<string>(['True', 'False', 'None', 'self', 'cls']);
                $slots.words = $eq$linq$toArray($eq$query.concat($eq$query.concat(PythonLanguage.reserved, PythonLanguage.builtins), PythonLanguage.constants));
            } catch ($error) {
                PythonLanguage.$slots = null;
                throw PythonLanguage.$failure = $eq$exceptions$typeInitialization('eQuantic.UI.Code.PythonLanguage', $error);
            }
        }
        return PythonLanguage.$slots;
    }

    static get reserved(): Set<string> {
        return PythonLanguage.$init().reserved;
    }

    static set reserved(value: Set<string>) {
        PythonLanguage.$init().reserved = value;
    }

    static get builtins(): Set<string> {
        return PythonLanguage.$init().builtins;
    }

    static set builtins(value: Set<string>) {
        PythonLanguage.$init().builtins = value;
    }

    static get constants(): Set<string> {
        return PythonLanguage.$init().constants;
    }

    static set constants(value: Set<string>) {
        PythonLanguage.$init().constants = value;
    }

    static get words(): string[] {
        return PythonLanguage.$init().words;
    }

    static set words(value: string[]) {
        PythonLanguage.$init().words = value;
    }

    tokenize(line: string, state: number, into: CodeToken[]) {
        let i = 0;
        if (state !== PythonLanguage.normal) {
            let marker = state === PythonLanguage.tripleDouble ? '"""' : '\'\'\'';
            let close = $eq$text$indexOf(line, marker, 'ordinal');
            if (close < 0) {
                PythonLanguage.add(into, 0, line.length, 'string');
                return state;
            }
            PythonLanguage.add(into, 0, close + 3 | 0, 'string');
            i = close + 3 | 0;
        }
        while (i < line.length) {
            let c = line[i];
            if (PythonLanguage.isPythonWhiteSpace(c)) {
                i = i + 1 | 0;
                continue;
            }
            if (c === '#') {
                PythonLanguage.add(into, i, line.length - i | 0, 'comment');
                return PythonLanguage.normal;
            }
            if (PythonLanguage.tripleAt(line, i, '"') || PythonLanguage.tripleAt(line, i, '\'')) {
                let quote = line[i];
                let marker = quote === '"' ? '"""' : '\'\'\'';
                let close = $eq$text$indexOf(line, marker, i + 3 | 0, 'ordinal');
                if (close < 0) {
                    PythonLanguage.add(into, i, line.length - i | 0, 'string');
                    return quote === '"' ? PythonLanguage.tripleDouble : PythonLanguage.tripleSingle;
                }
                PythonLanguage.add(into, i, (close + 3 | 0) - i | 0, 'string');
                i = close + 3 | 0;
                continue;
            }
            if (c === '"' || c === '\'') {
                let start = i;
                if (i > 0 && 'fFrRbBuU'.indexOf(line[i - 1 | 0]) >= 0) start = i - 1 | 0;
                if (start < i && into.length > 0 && into[into.length - 1].end === i) $eq$collections$listRemoveAt(into, into.length - 1 | 0);
                let end = PythonLanguage.scanQuoted(line, i + 1 | 0, c);
                PythonLanguage.add(into, start, (end < 0 ? line.length : end) - start | 0, 'string');
                i = end < 0 ? line.length : end;
                continue;
            }
            if ((/^\p{Nd}$/u.test(c))) {
                let end = i;
                while (end < line.length && ((/^[\p{L}\p{Nd}]$/u.test(line[end])) || line[end] === '.' || line[end] === '_')) end = end + 1 | 0;
                PythonLanguage.add(into, i, end - i | 0, 'number');
                i = end;
                continue;
            }
            if (c === '@') {
                let end = i + 1 | 0;
                while (end < line.length && (CodeDocument.isWordChar(line[end]) || line[end] === '.')) end = end + 1 | 0;
                PythonLanguage.add(into, i, end - i | 0, 'attribute');
                i = end;
                continue;
            }
            if ((/^\p{L}$/u.test(c)) || c === '_') {
                let start = i;
                while (i < line.length && CodeDocument.isWordChar(line[i])) i = i + 1 | 0;
                let word = line.slice(start, i);
                let kind: $CodeTokenKindValue = PythonLanguage.reserved.has(word) ? 'keyword' : PythonLanguage.constants.has(word) ? 'constant' : PythonLanguage.builtins.has(word) ? 'type' : PythonLanguage.nextNonSpace(line, i) === '(' ? 'function' : (/^\p{Lu}$/u.test(word[0])) ? 'type' : 'plain';
                PythonLanguage.add(into, start, i - start | 0, kind);
                continue;
            }
            PythonLanguage.add(into, i, 1, '()[]{},:.'.indexOf(c) >= 0 ? 'punctuation' : 'operator');
            i = i + 1 | 0;
        }
        return PythonLanguage.normal;
    }

    static tripleAt(line: string, i: number, quote: string) {
        return (i + 2 | 0) < line.length && line[i] === quote && line[i + 1 | 0] === quote && line[i + 2 | 0] === quote;
    }

    static scanQuoted(line: string, from: number, quote: string) {
        for (let i = from; i < line.length; i = i + 1 | 0) {
            if (line[i] === '\\') {
                i = i + 1 | 0;
                continue;
            }
            if (line[i] === quote) return i + 1 | 0;
        }
        return -1;
    }

    static isPythonWhiteSpace(c: string) {
        return ((((c === ' ' || c === '\t') || c === '\u000C') || c === '\n') || c === '\r');
    }

    static nextNonSpace(line: string, from: number) {
        for (let i = from; i < line.length; i = i + 1 | 0) if (!PythonLanguage.isPythonWhiteSpace(line[i])) return line[i];
        return '\u0000';
    }

    static add(into: CodeToken[], start: number, length: number, kind: $CodeTokenKindValue) {
        if (length <= 0) return;
        if (into.length > 0 && into[into.length - 1].kind === kind && into[into.length - 1].end === start) {
            $eq$collections$listSet(into, into.length - 1, $eq$withPatch(into[into.length - 1], { length: into[into.length - 1].length + length | 0 }));
            return;
        }
        $eq$collections$listAdd(into, new CodeToken(start, length, kind));
    }

    toString(): string {
        return 'eQuantic.UI.Code.PythonLanguage';
    }
}

