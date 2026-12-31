import { $eq } from "../runtime-exports";
import { CodeBracketLayer } from "./CodeBracketLayer";
import { CodeDocument } from "./CodeDocument";
import { CodeLaidLine } from "./CodeLaidLine";
import { CodeSemanticLayer } from "./CodeSemanticLayer";
import { CodeToken } from "./CodeToken";
import { CodeTokenLayer$over } from "./CodeTokenLayer$over";

export class CodeHighlighter {
    constructor(language: any) {
        this._tokens = [];
        this._endStates = [];
        this._brackets = new CodeBracketLayer();
        this._laid = $eq.collections.dictionary<number, CodeLaidLine>();
        this._nothing = [];
        this.language = language;
    }

    _tokens!: CodeToken[][];
    _endStates!: number[];
    _brackets!: CodeBracketLayer;
    _laid!: any;
    _nothing!: CodeToken[];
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
        if (linesInserted !== linesRemoved) {
            this.trimTo(line);
            return document.lineCount - 1 | 0;
        }
        if (line >= this._tokens.length) return line;
        let last = Math.min(line + linesInserted | 0, this._tokens.length - 1 | 0);
        let before = this._endStates[last];
        for (let rewritten = line; rewritten <= last; rewritten = rewritten + 1 | 0) this.retokenize(document, rewritten);
        if (this._endStates[last] === before) return last;
        for (let next = last + 1 | 0; next < this._tokens.length; next = next + 1 | 0) {
            let previous = this._endStates[next];
            this.retokenize(document, next);
            if (this._endStates[next] === previous) return next;
        }
        return this._tokens.length - 1 | 0;
    }

    ensureThrough(document: CodeDocument, line: number) {
        while (this._tokens.length <= line && this._tokens.length < document.lineCount) {
            let index = this._tokens.length;
            let state = index === 0 ? 0 : this._endStates[index - 1 | 0];
            let tokens: CodeToken[] = [];
            let endState = this.language.tokenize(document.line(index), state, tokens);
            $eq.collections.listAdd(this._tokens, tokens);
            $eq.collections.listAdd(this._endStates, endState);
        }
    }

    retokenize(document: CodeDocument, line: number) {
        let state = line === 0 ? 0 : this._endStates[line - 1 | 0];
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

