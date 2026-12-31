import { $eq } from "../runtime-exports";
import { CodeBracketLayer } from "./CodeBracketLayer";
import { CodeDocument } from "./CodeDocument";
import { CodeLaidLine } from "./CodeLaidLine";
import { CodePosition } from "./CodePosition";
import { CodeSemanticLayer } from "./CodeSemanticLayer";
import { CodeState } from "./CodeState";
import { CodeToken } from "./CodeToken";
import { CodeTokenLayer$over } from "./CodeTokenLayer$over";

export class CodeHighlighter {
    constructor(language: any) {
        this._tokens = [];
        this._endStates = [];
        this._brackets = new CodeBracketLayer();
        this._laid = $eq.collections.dictionary<number, CodeLaidLine>();
        this._nothing = [];
        this._askedAt = CodePosition.$zero();
        this.language = language;
    }

    _tokens!: CodeToken[][];
    _endStates!: CodeState[];
    _brackets!: CodeBracketLayer;
    _laid!: any;
    _nothing!: CodeToken[];
    _askedIn: CodeDocument | null = null;
    _askedAt!: CodePosition;
    _answered: any = null;
    semantics: CodeSemanticLayer | null = null;
    language: any = null;
    languageChanged: (() => void) | null = null;

    useLanguage(language: any) {
        this.language = language;
        this.invalidate();
        this.semantics = null;
        this.languageChanged?.();
    }

    invalidate() {
        $eq.collections.listClear(this._tokens);
        $eq.collections.listClear(this._endStates);
        this._brackets.trimTo(0);
        this._laid.clear();
        this._askedIn = null;
    }

    languageAt(document: CodeDocument, position: CodePosition) {
        let at = document.clamp(position);
        let known: any; 
        if ((known = this._answered) != null && this._askedIn === document && $eq.equals(this._askedAt, at)) return known;
        let column = at.column;
        for (const token of $eq.collections.sequenceWalk(this.grammarFor(document, at.line))) if (token.start < column && column < token.end) column = token.end;
        let language = this.heldAt(document, at.line, column)[0];
        this._askedIn = document;
        this._askedAt = at;
        this._answered = language;
        return language;
    }

    languageOf(document: CodeDocument, line: number) {
        let before = this.stateBefore(document, line);
        if (before.inside == null) {
            let words = this.grammarFor(document, line);
            return !$eq.equals(before, CodeState.start) || $eq.collections.count(words) === 0 || (($0) => ($0 != null && $0.inside == null && $0.inner == null))(this._endStates[line]) ? this.language : this.heldAt(document, line, $eq.collections.item(words, 0).end)[0];
        }
        let text = document.line(line);
        let end = document.indentOf(line).length;
        while (end < text.length && !$eq.text.isWhiteSpace(text[end])) end = end + 1 | 0;
        let first = this.heldAt(document, line, 0);
        let after = this.heldAt(document, line, end);
        return after[1] < first[1] ? after[0] : first[0];
    }

    stateOf(document: CodeDocument, line: number, language: any) {
        let state = this.stateBefore(document, line);
        let at = this.language;
        for (let inside: any; at !== language && (inside = state.inside) != null;) {
            at = inside;
            state = state.inner ?? CodeState.start;
        }
        return at === language ? state : CodeState.start;
    }

    heldAt(document: CodeDocument, line: number, column: number): [any, number] {
        let state = this.stateBefore(document, line);
        if (column === document.line(line).length && column > 0) state = this.stateBefore(document, line + 1 | 0); else if (column > 0) state = this.language.tokenize(document.line(line).slice(0, column), state, []);
        let language = this.language;
        let depth = 0;
        for (let inside: any; (inside = state.inside) != null && (column === 0 || !(state.inner == null));) {
            language = inside;
            depth = depth + 1 | 0;
            state = state.inner ?? CodeState.start;
        }
        return [language, depth];
    }

    stateBefore(document: CodeDocument, line: number) {
        if (line === 0) return CodeState.start;
        this.ensureThrough(document, line - 1 | 0);
        return this._endStates[line - 1 | 0];
    }

    tokensFor(document: CodeDocument, line: number, colorBrackets: boolean = false) {
        let grammar = this.grammarFor(document, line);
        let names = this.semantics?.of(line) ?? this._nothing;
        let brackets = colorBrackets ? this._brackets.of(this, document, line) : this._nothing;
        if ($eq.collections.count(names) === 0 && $eq.collections.count(brackets) === 0) return grammar;
        let kept!: CodeLaidLine; 
        { const $0 = this._laid; ($0.has(line) ? ((kept = $0.get(line)), true) : ((kept = null!), false)); }
        if (!(kept == null) && kept.isOf(grammar, names, brackets)) return kept.tokens;
        let tokens = CodeTokenLayer$over(CodeTokenLayer$over(grammar, names), brackets);
        if (!(kept == null) && $eq.linq.sequenceEqual(kept.tokens, tokens, true)) tokens = kept.tokens;
        $eq.mapSet(this._laid, line, new CodeLaidLine(grammar, names, brackets, tokens));
        return tokens;
    }

    grammarFor(document: CodeDocument, line: number) {
        if (line < 0 || line >= document.lineCount) return [];
        this.ensureThrough(document, line);
        return this._tokens[line];
    }

    lineChanged(document: CodeDocument, line: number, linesInserted: number = 0, linesRemoved: number = 0) {
        this._brackets.trimTo(line);
        this._askedIn = null;
        if (linesInserted !== linesRemoved) {
            this.trimTo(line);
            return document.lineCount - 1 | 0;
        }
        if (line >= this._tokens.length) return line;
        let last = Math.min(line + linesInserted | 0, this._tokens.length - 1 | 0);
        let before = this._endStates[last];
        for (let rewritten = line; rewritten <= last; rewritten = rewritten + 1 | 0) this.retokenize(document, rewritten);
        if ($eq.equals(this._endStates[last], before)) return last;
        for (let next = last + 1 | 0; next < this._tokens.length; next = next + 1 | 0) {
            let previous = this._endStates[next];
            this.retokenize(document, next);
            if ($eq.equals(this._endStates[next], previous)) return next;
        }
        return this._tokens.length - 1 | 0;
    }

    ensureThrough(document: CodeDocument, line: number) {
        while (this._tokens.length <= line && this._tokens.length < document.lineCount) {
            let index = this._tokens.length;
            let state = index === 0 ? CodeState.start : this._endStates[index - 1 | 0];
            let tokens: CodeToken[] = [];
            let endState = this.language.tokenize(document.line(index), state, tokens);
            $eq.collections.listAdd(this._tokens, tokens);
            $eq.collections.listAdd(this._endStates, endState);
        }
    }

    retokenize(document: CodeDocument, line: number) {
        let state = line === 0 ? CodeState.start : this._endStates[line - 1 | 0];
        let tokens: CodeToken[] = [];
        $eq.collections.listSet(this._endStates, line, this.language.tokenize(document.line(line), state, tokens));
        $eq.collections.listSet(this._tokens, line, tokens);
    }

    trimTo(line: number) {
        if (line >= this._tokens.length) return;
        $eq.collections.listRemoveRange(this._tokens, line, this._tokens.length - line | 0);
        $eq.collections.listRemoveRange(this._endStates, line, this._endStates.length - line | 0);
    }

    toString(): string {
        return 'eQuantic.UI.Code.CodeHighlighter';
    }
}

