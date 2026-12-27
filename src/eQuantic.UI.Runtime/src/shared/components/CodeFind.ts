import { CodeDocument } from "./CodeDocument";
import { CodeEditorController } from "./CodeEditorController";
import { CodePosition } from "./CodePosition";
import { CodeRange } from "./CodeRange";
import { CodeSearch } from "./CodeSearch";
import { CodeSearchPattern } from "./CodeSearchPattern";
import { count as $eq$collections$count, item as $eq$collections$item } from "../../utils/collections";
import { equals as $eq$equals } from "../../utils/equals";
import { replace as $eq$text$replace } from "../../utils/string-search";
import { withPatch as $eq$withPatch } from "../../utils/with-patch";
import { Regex } from "../../utils/regex";

export class CodeFind {
    constructor(editor: CodeEditorController) {
        this._editor = null!;
        this._search = new CodeSearch('');
        this._pattern = new CodeSearchPattern(new CodeSearch(''));
        this._replacement = '';
        this._replacing = false;
        this._matches = [];
        this._matchedIn = null;
        this.hasBar = false;
        this.isOpen = false;
        this.changed = null;
        this.opened = null;
        this._editor = editor;
    }

    _editor!: CodeEditorController;
    _search!: CodeSearch;
    _pattern!: CodeSearchPattern;
    _replacement!: string;
    _replacing!: boolean;
    _matches!: CodeRange[];
    _matchedIn!: CodeDocument | null;
    hasBar!: boolean;
    isOpen!: boolean;
    changed!: (() => void) | null;
    opened!: (() => void) | null;

    get isReplacing(): boolean {
        return this.isOpen && this._replacing && !this._editor.readOnly;
    }

    set isReplacing(value: boolean) {
        if (value === this._replacing) return;
        this._replacing = value;
        this.changed?.();
    }

    get search(): CodeSearch {
        return this._search;
    }

    set search(value: CodeSearch) {
        if ($eq$equals(value, this._search)) return;
        this._search = value;
        this._pattern = new CodeSearchPattern(value);
        this._matchedIn = null;
        this.changed?.();
    }

    get replacement(): string {
        return this._replacement;
    }

    set replacement(value: string) {
        if (value === this._replacement) return;
        this._replacement = value;
        this.changed?.();
    }

    get matches(): CodeRange[] {
        if (this._editor.document !== this._matchedIn) {
            this._matches = this._pattern.in(this._editor.document);
            this._matchedIn = this._editor.document;
        }
        return this._matches;
    }

    get error(): string | null {
        this.matches;
        return this._pattern.error;
    }

    get current(): number {
        let matches = this.matches;
        let start = this._editor.selection.start;
        let low = 0;
        let high = $eq$collections$count(matches);
        while (low < high) {
            let middle = Math.trunc((low + high | 0) / 2);
            if (CodePosition.opLessThan($eq$collections$item(matches, middle).start, start)) low = middle + 1 | 0; else high = middle;
        }
        return low < $eq$collections$count(matches) && $eq$equals($eq$collections$item(matches, low).start, start) && $eq$equals($eq$collections$item(matches, low).end, this._editor.selection.end) ? low : -1;
    }

    get hasSomethingToLookFor(): boolean {
        return this._search.text.length > 0 || this.hasBar && CodeFind.seeds(this._editor.selection);
    }

    open(replacing: boolean = false) {
        if (replacing || !this.isOpen) this._replacing = replacing;
        this.isOpen = true;
        this._editor.leaveCode();
        this.seed();
        this.changed?.();
        this.opened?.();
    }

    close() {
        if (!this.isOpen) return false;
        this.isOpen = false;
        this._editor.focusNode.requestFocus();
        this.changed?.();
        return true;
    }

    next() {
        return this.step(false);
    }

    previous() {
        return this.step(true);
    }

    selectAll() {
        if ($eq$collections$count(this.matches) === 0) return false;
        this._editor.selectEach(this.matches, Math.max(0, this.current));
        this._editor.focusNode.requestFocus();
        this.changed?.();
        return true;
    }

    replace() {
        if (this._editor.readOnly) return false;
        let at = this.current;
        if (at < 0) return this.next();
        let rewrites = this._pattern.rewrites(this._editor.document, this._replacement);
        if (at >= rewrites.length) return false;
        this._editor.apply(rewrites[at].range, rewrites[at].text);
        if (!this.next()) this.changed?.();
        return true;
    }

    replaceAll() {
        if (this._editor.readOnly) return false;
        let rewrites = this._pattern.rewrites(this._editor.document, this._replacement);
        if (rewrites.length === 0 || !this._editor.rewrite(rewrites)) return false;
        this.changed?.();
        return true;
    }

    step(backward: boolean) {
        if (this._search.text.length === 0) this.seed();
        let found: any; 
        if (!((found = this._editor.nextOf(this.matches, backward)) != null)) return false;
        this._editor.selection = found;
        this.changed?.();
        return true;
    }

    static seeds(selection: CodeRange) {
        return !selection.isEmpty && selection.start.line === selection.end.line;
    }

    seed() {
        if (!CodeFind.seeds(this._editor.selection)) return;
        let text = this._editor.document.textIn(this._editor.selection);
        this.search = $eq$withPatch(this._search, { text: this._search.isRegex ? $eq$text$replace($eq$text$replace(Regex.escape(text), '\\ ', ' ', 'ordinal'), '\\#', '#', 'ordinal') : text });
    }

    toString(): string {
        return 'eQuantic.UI.Code.CodeFind';
    }
}

