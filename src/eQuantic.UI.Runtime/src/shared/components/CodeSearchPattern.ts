import { TimeSpan } from "../runtime-exports";
import { toLower as $eq$text$toLower } from "../../utils/casing";
import { timeSpan as $eq$time$timeSpan } from "../../utils/datetime";
import { is as $eq$exceptions$is, typeInitialization as $eq$exceptions$typeInitialization } from "../../utils/exceptions";
import { listAdd as $eq$collections$listAdd, listClear as $eq$collections$listClear } from "../../utils/list-version";
import { stringBuilder as $eq$text$stringBuilder } from "../../utils/string-builder";
import { indexOf as $eq$text$indexOf } from "../../utils/string-search";
import { CodeDocument } from "./CodeDocument";
import { CodePosition } from "./CodePosition";
import { CodeRange } from "./CodeRange";
import { CodeRewrite } from "./CodeRewrite";
import { CodeSearch } from "./CodeSearch";
import { Regex } from "../../utils/regex";
import { RegexMatch } from "../../utils/regex";

export class CodeSearchPattern {
    constructor(search: CodeSearch) {
        this._search = null!;
        this._regex = null;
        this._acrossLines = false;
        this.error = null;
        this._search = search;
        if (search.text.length === 0) return;
        this._acrossLines = search.isRegex ? CodeSearchPattern.crossesLines(search.text) : search.text.includes('\n');
        if (!search.isRegex && !this._acrossLines) return;
        let options = 512;
        if (!search.matchCase) options = options | 1;
        if (this._acrossLines) options = options | 2;
        let pattern = search.isRegex ? search.text : Regex.escape(search.text);
        try {
            this._regex = new Regex(pattern, options, CodeSearchPattern.limit);
            if (search.wholeWord) this._regex = CodeSearchPattern.whole(pattern, options) ?? this._regex;
        } catch ($e: any) {
            let refused = $e;
            if ($eq$exceptions$is($e, 'System.ArgumentException')) {
                this.error = refused.message;
            } else if ($eq$exceptions$is($e, 'System.NotSupportedException')) {
                this.error = refused.message;
            } else {
                throw $e;
            }
        }
    }

    _search!: CodeSearch;
    _regex!: Regex | null;
    _acrossLines!: boolean;
    error!: string | null;
    static edge: string = '(?!(?<=[\\p{L}\\p{Nd}_])[\\p{L}\\p{Nd}_])';
    static $slots: any = null;
    static $failure: any = null;

    static $init(): any {
        if (CodeSearchPattern.$slots === null) {
            if (CodeSearchPattern.$failure !== null) throw CodeSearchPattern.$failure;
            let $slots: any = CodeSearchPattern.$slots = {};
            try {
                $slots.limit = $eq$time$timeSpan.zero;
                $slots.limit = $eq$time$timeSpan.fromSeconds(1n);
            } catch ($error) {
                CodeSearchPattern.$slots = null;
                throw CodeSearchPattern.$failure = $eq$exceptions$typeInitialization('eQuantic.UI.Code.CodeSearchPattern', $error);
            }
        }
        return CodeSearchPattern.$slots;
    }

    static get limit(): TimeSpan {
        return CodeSearchPattern.$init().limit;
    }

    static set limit(value: TimeSpan) {
        CodeSearchPattern.$init().limit = value;
    }

    static whole(pattern: string, options: number) {
        try {
            return new Regex(CodeSearchPattern.edge + '(?:' + pattern + ')' + CodeSearchPattern.edge, options, CodeSearchPattern.limit);
        } catch ($e: any) {
            if ($eq$exceptions$is($e, 'System.ArgumentException')) {
                return null;
            } else if ($eq$exceptions$is($e, 'System.NotSupportedException')) {
                return null;
            } else {
                throw $e;
            }
        }
    }

    in(document: CodeDocument) {
        let matches: CodeRange[] = [];
        this.walk(document, (range, _) => $eq$collections$listAdd(matches, range));
        if (!(this.error == null)) $eq$collections$listClear(matches);
        return matches;
    }

    rewrites(document: CodeDocument, replacement: string) {
        let rewrites: CodeRewrite[] = [];
        let written = this._search.isRegex ? CodeSearchPattern.unescaped(replacement) : replacement;
        this.walk(document, (range, match) => $eq$collections$listAdd(rewrites, new CodeRewrite(range, this._search.isRegex && !(match == null) ? match.result(written) : written)));
        if (!(this.error == null)) $eq$collections$listClear(rewrites);
        return rewrites;
    }

    walk(document: CodeDocument, found: (arg1: CodeRange, arg2: RegexMatch | null) => void) {
        if (this._search.text.length === 0) return;
        if (this._regex == null) {
            if (this.error == null) this.walkText(document, found);
            return;
        }
        this.error = null;
        try {
            if (this._acrossLines) this.walkWhole(document, this._regex, found); else this.walkLines(document, this._regex, found);
        } catch ($e: any) {
            let late = $e;
            if ($eq$exceptions$is($e, 'System.TimeoutException')) {
                this.error = late.message;
            } else {
                throw $e;
            }
        }
    }

    walkText(document: CodeDocument, found: (arg1: CodeRange, arg2: RegexMatch | null) => void) {
        let pin = this._search.matchCase ? this._search.text : $eq$text$toLower(this._search.text, true);
        for (let line = 0; line < document.lineCount; line = line + 1 | 0) {
            let raw = document.line(line);
            let text = this._search.matchCase ? raw : $eq$text$toLower(raw, true);
            let at = $eq$text$indexOf(text, pin, 'ordinal');
            while (at >= 0) {
                let next = this.report(document, line, at, line, at + pin.length | 0, null, found) ? at + pin.length | 0 : at + 1 | 0;
                at = next <= text.length ? $eq$text$indexOf(text, pin, next, 'ordinal') : -1;
            }
        }
    }

    walkLines(document: CodeDocument, regex: Regex, found: (arg1: CodeRange, arg2: RegexMatch | null) => void) {
        for (let line = 0; line < document.lineCount; line = line + 1 | 0) for (const match of regex.matches(document.line(line))) this.report(document, line, match.index, line, match.index + match.length | 0, match, found);
    }

    walkWhole(document: CodeDocument, regex: Regex, found: (arg1: CodeRange, arg2: RegexMatch | null) => void) {
        let line = 0;
        let lineStart = 0;
        for (const match of regex.matches(document.text)) {
            while (match.index > (lineStart + document.line(line).length | 0)) {
                lineStart = lineStart + (document.line(line).length + 1 | 0) | 0;
                line = line + 1 | 0;
            }
            let startLine = line;
            let startColumn = match.index - lineStart | 0;
            let end = match.index + match.length | 0;
            while (end > (lineStart + document.line(line).length | 0)) {
                lineStart = lineStart + (document.line(line).length + 1 | 0) | 0;
                line = line + 1 | 0;
            }
            this.report(document, startLine, startColumn, line, end - lineStart | 0, match, found);
        }
    }

    report(document: CodeDocument, startLine: number, startColumn: number, endLine: number, endColumn: number, match: RegexMatch | null, found: (arg1: CodeRange, arg2: RegexMatch | null) => void) {
        let range = new CodeRange(new CodePosition(startLine, startColumn), new CodePosition(endLine, endColumn));
        if (this._search.wholeWord && document.cutsWord(range)) return false;
        found(range, match);
        return true;
    }

    static crossesLines(pattern: string) {
        for (let i = 0; i < pattern.length; i = i + 1 | 0) {
            if (pattern[i] === '\n') return true;
            if (pattern[i] !== '\\') continue;
            i = i + 1 | 0;
            if (i < pattern.length && (($0) => ((($0 === '\n' || $0 === 'n') || $0 === 'r') || $0 === 'W'))(pattern[i])) return true;
        }
        return false;
    }

    static unescaped(replacement: string) {
        if (!replacement.includes('\\')) return replacement;
        let written = $eq$text$stringBuilder();
        for (let i = 0; i < replacement.length; i = i + 1 | 0) {
            let escaped = replacement[i] === '\\' && (i + 1 | 0) < replacement.length ? (() => { const $s = replacement[i + 1 | 0]; if ($s === 'n') return '\n'; if ($s === 't') return '\t'; if ($s === '\\') return '\\'; return null; })() : null;
            if (escaped == null) {
                written.append(replacement[i]);
                continue;
            }
            written.append(escaped);
            i = i + 1 | 0;
        }
        return written.toString();
    }

    toString(): string {
        return 'eQuantic.UI.Code.CodeSearchPattern';
    }
}

