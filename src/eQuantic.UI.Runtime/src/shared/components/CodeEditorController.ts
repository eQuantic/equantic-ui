import { $CodeCommandValue, $CodeDirectionValue, $CodeMotionValue, $eq, $KeyboardConventionValue, $PointerPhaseValue, KeyChord, Point, Rect, ScrollRequest, TextReading } from "../runtime-exports";
import { CodeActions } from "./CodeActions";
import { CodeCaret } from "./CodeCaret";
import { CodeChange } from "./CodeChange";
import { CodeCompletion } from "./CodeCompletion";
import { CodeDefinitions } from "./CodeDefinitions";
import { CodeDiagnostics } from "./CodeDiagnostics";
import { CodeDocument } from "./CodeDocument";
import { CodeDocumentEdit } from "./CodeDocumentEdit";
import { CodeEdit } from "./CodeEdit";
import { CodeEditSet } from "./CodeEditSet";
import { CodeFind } from "./CodeFind";
import { CodeFolding } from "./CodeFolding";
import { CodeFormatting } from "./CodeFormatting";
import { CodeGoTo } from "./CodeGoTo";
import { CodeGrid } from "./CodeGrid";
import { CodeHighlighter } from "./CodeHighlighter";
import { CodeHistory } from "./CodeHistory";
import { CodeHoverSession } from "./CodeHoverSession";
import { CodeIndentGuides } from "./CodeIndentGuides";
import { CodeInlayHints } from "./CodeInlayHints";
import { CodeJumpList } from "./CodeJumpList";
import { CodeKeyBinding } from "./CodeKeyBinding";
import { CodeKeymap } from "./CodeKeymap";
import { CodeLanguageRules } from "./CodeLanguageRules";
import { CodeLanguages } from "./CodeLanguages";
import { CodeLineAdvances } from "./CodeLineAdvances";
import { CodeLineCells } from "./CodeLineCells";
import { CodeLocation } from "./CodeLocation";
import { CodeOccurrences } from "./CodeOccurrences";
import { CodePinnedScopes } from "./CodePinnedScopes";
import { CodePosition } from "./CodePosition";
import { CodeRange } from "./CodeRange";
import { CodeReferences } from "./CodeReferences";
import { CodeRename } from "./CodeRename";
import { CodeRows } from "./CodeRows";
import { CodeSearch } from "./CodeSearch";
import { CodeSearchPattern } from "./CodeSearchPattern";
import { CodeSemanticTokens } from "./CodeSemanticTokens";
import { CodeShift } from "./CodeShift";
import { CodeShifts } from "./CodeShifts";
import { CodeSignatureHelpSession } from "./CodeSignatureHelpSession";
import { CodeSnippet } from "./CodeSnippet";
import { CodeSnippetExpansion } from "./CodeSnippetExpansion";
import { CodeSnippetPlace } from "./CodeSnippetPlace";
import { CodeSnippetSession } from "./CodeSnippetSession";
import { CodeSnippetStop } from "./CodeSnippetStop";
import { CodeStep } from "./CodeStep";
import { CodeSymbols } from "./CodeSymbols";
import { CodeTextEdit } from "./CodeTextEdit";
import { FocusNode } from "./FocusNode";

export class CodeEditorController {
    constructor(text: string = '', language: any = null) {
        this._document = null!;
        this._selection = CodeRange.$zero();
        this._readOnly = false;
        this._others = [];
        this.highlighter = null!;
        this.history = new CodeHistory();
        this.completion = null!;
        this.diagnostics = null!;
        this.hover = null!;
        this.signatureHelp = null!;
        this.snippet = null!;
        this.symbols = null!;
        this.definitions = null!;
        this.references = null!;
        this.goTo = null!;
        this.jumpList = null!;
        this.folding = null!;
        this.find = null!;
        this.occurrences = null!;
        this.rename = null!;
        this.actions = null!;
        this.formatting = null!;
        this.semanticTokens = null!;
        this.inlayHints = null!;
        this.pinnedScopes = null!;
        this.openRequested = null;
        this.editRequested = null;
        this._view = new Rect();
        this._scrollVersion = 0;
        this.verticalScroll = null;
        this.horizontalScroll = null;
        this.scrollRequested = null;
        this.pendingChord = null;
        this.keyBindings = [];
        this.singleLine = false;
        this.tabMovesFocus = false;
        this.changed = null;
        this.selectionChanged = null;
        this.pasted = null;
        this._desiredAdvance = -1;
        this._cells = $eq.collections.dictionary<number, CodeLineCells>();
        this._advances = $eq.collections.dictionary<number, CodeLineAdvances>();
        this._widths = null;
        this._widthsTabs = 0;
        this._widest = 0;
        this._guides = null;
        this._guidesLanguage = null;
        this._grid = CodeGrid.default;
        this._rowsFromFolds = true;
        this._dragging = false;
        this._linkPress = -1;
        this._revealVersion = 0;
        this.focusNode = new FocusNode();
        this._composition = null;
        this._compositionReplaced = '';
        this._compositionSelection = CodeRange.$zero();
        this._step = null;
        this._stepMoved = false;
        this._ahead = null;
        this._unheard = [];
        this._raising = false;
        this._unheardMoved = false;
        this._copied = null;
        this._copiedText = '';
        this._wholeLineCopy = null;
        this._occurrence = null;
        this._column = null;
        this._document = CodeDocument.fromText(text);
        this._selection = new CodeRange(CodePosition.start);
        this.highlighter = new CodeHighlighter(language ?? CodeLanguages.plainText);
        this.completion = new CodeCompletion(this);
        this.diagnostics = new CodeDiagnostics(this);
        this.hover = new CodeHoverSession(this);
        this.signatureHelp = new CodeSignatureHelpSession(this);
        this.snippet = new CodeSnippetSession(this);
        this.symbols = new CodeSymbols(this);
        this.definitions = new CodeDefinitions(this);
        this.references = new CodeReferences(this);
        this.goTo = new CodeGoTo(this);
        this.jumpList = new CodeJumpList(this);
        this.folding = new CodeFolding(this);
        this.find = new CodeFind(this);
        this.occurrences = new CodeOccurrences(this);
        this.rename = new CodeRename(this);
        this.actions = new CodeActions(this);
        this.formatting = new CodeFormatting(this);
        this.semanticTokens = new CodeSemanticTokens(this);
        this.inlayHints = new CodeInlayHints(this);
        this.pinnedScopes = new CodePinnedScopes(this);
        this.folding.check();
        this.focusNode.changed = $eq.delegates.combine(this.focusNode.changed, $eq.delegates.bound(this, this.keyboardMoved));
    }

    _document!: CodeDocument;
    _selection!: CodeRange;
    _readOnly!: boolean;
    _others!: CodeCaret[];
    highlighter!: CodeHighlighter;
    history!: CodeHistory;
    completion!: CodeCompletion;
    diagnostics!: CodeDiagnostics;
    hover!: CodeHoverSession;
    signatureHelp!: CodeSignatureHelpSession;
    snippet!: CodeSnippetSession;
    symbols!: CodeSymbols;
    definitions!: CodeDefinitions;
    references!: CodeReferences;
    goTo!: CodeGoTo;
    jumpList!: CodeJumpList;
    folding!: CodeFolding;
    find!: CodeFind;
    occurrences!: CodeOccurrences;
    rename!: CodeRename;
    actions!: CodeActions;
    formatting!: CodeFormatting;
    semanticTokens!: CodeSemanticTokens;
    inlayHints!: CodeInlayHints;
    pinnedScopes!: CodePinnedScopes;
    openRequested!: ((codeLocation: CodeLocation) => void) | null;
    editRequested!: ((value: CodeDocumentEdit[]) => void) | null;
    _view!: Rect;
    _scrollVersion!: number;
    verticalScroll!: ScrollRequest | null;
    horizontalScroll!: ScrollRequest | null;
    scrollRequested!: (() => void) | null;
    pendingChord!: KeyChord | null;
    keyBindings!: CodeKeyBinding[];
    singleLine!: boolean;
    tabMovesFocus!: boolean;
    changed!: ((codeChange: CodeChange) => void) | null;
    selectionChanged!: ((codeRange: CodeRange) => void) | null;
    pasted!: (() => void) | null;
    _desiredAdvance!: number;
    _cells!: any;
    _advances!: any;
    _widths!: number[] | null;
    _widthsTabs!: number;
    _widest!: number;
    _guides!: CodeIndentGuides | null;
    _guidesLanguage!: any;
    _grid!: CodeGrid;
    _rowsFromFolds!: boolean;
    _dragging!: boolean;
    _linkPress!: number;
    _revealVersion!: number;
    focusNode!: FocusNode;
    _composition!: CodeRange | null;
    _compositionReplaced!: string;
    _compositionSelection!: CodeRange;
    _step!: CodeEdit[] | null;
    _stepMoved!: boolean;
    _ahead!: CodePosition | null;
    _unheard!: CodeChange[];
    _raising!: boolean;
    _unheardMoved!: boolean;
    _copied!: string[] | null;
    _copiedText!: string;
    _wholeLineCopy!: string | null;
    _occurrence!: string | null;
    _column!: CodeCaret | null;
    static caretWidth: number = 2;
    static readingLines: number = 10;
    static editPerMatch: number = 1000;

    get document(): CodeDocument {
        return this._document;
    }

    set document(value: CodeDocument) {
        this.completion.dismiss();
        this._document = value;
        this.inlayHints.forget();
        this.pinnedScopes.forget();
        this._widths = null;
        this._selection = new CodeRange(this._document.clamp(this._selection.focus));
        $eq.collections.listClear(this._others);
        this._composition = null;
        this.highlighter.invalidate();
        this.history.clear();
        this.diagnostics.reset();
        this.goTo.reset();
        this._revealVersion = this._revealVersion + 1 | 0;
        this.raise(new CodeChange($eq.held([], 'eQuantic.UI.Code.CodeEdit[]'), true), false);
        this.jumpList.reset();
    }

    get selection(): CodeRange {
        return this._selection;
    }

    set selection(value: CodeRange) {
        let had = this._others.length > 0;
        $eq.collections.listClear(this._others);
        this.select(value, false, had);
    }

    get selections(): CodeRange[] {
        let all = ($eq.collections.listCapacity(this._others.length + 1 | 0), [this._selection]);
        for (const other of $eq.collections.listWalk(this._others)) $eq.collections.listAdd(all, other.selection);
        return all;
    }

    set selections(value: CodeRange[]) {
        if ($eq.collections.count(value) === 0) return;
        $eq.collections.listClear(this._others);
        for (let i = 1; i < $eq.collections.count(value); i = i + 1 | 0) $eq.collections.listAdd(this._others, new CodeCaret(this.onElementEdges($eq.collections.item(value, i)), -1));
        this._occurrence = null;
        this.placed(new CodeCaret($eq.collections.item(value, 0), -1));
    }

    get caret(): CodePosition {
        return this._selection.focus;
    }

    get view(): Rect {
        return this._view;
    }

    set view(value: Rect) {
        let scrolled = value.x !== this._view.x || value.y !== this._view.y;
        let shows = value.y !== this._view.y || value.height !== this._view.height;
        this._view = value;
        if (scrolled) this.definitions.clearLink();
        if (shows) this.inlayHints.viewed();
    }

    get rules(): CodeLanguageRules {
        return this.highlighter.language.rules;
    }

    get readOnly(): boolean {
        return this._readOnly;
    }

    set readOnly(value: boolean) {
        this._readOnly = value;
        if (!value) return;
        this.completion.dismiss();
        this.actions.dismiss();
    }

    get widestLine(): number {
        let tabSize = this.rules.indentWidth;
        if (this._widths == null || this._widthsTabs !== tabSize) {
            this._widths = ($eq.collections.listCapacity(this._document.lineCount), []);
            for (let line = 0; line < this._document.lineCount; line = line + 1 | 0) $eq.collections.listAdd(this._widths, CodeLineCells.widthOf(this._document.line(line), tabSize));
            this._widthsTabs = tabSize;
            this._widest = CodeEditorController.widest(this._widths);
        }
        return Math.max(this._widest, this.inlayHints.widest(this._widths));
    }

    get indentGuides(): CodeIndentGuides {
        let language = this.highlighter.language;
        let kept: any; 
        if ((kept = this._guides) != null && kept.document === this._document && this._guidesLanguage === language) return kept;
        let guides = new CodeIndentGuides(this._document, language);
        this._guides = guides;
        this._guidesLanguage = language;
        return guides;
    }

    get grid(): CodeGrid {
        return this._grid;
    }

    set grid(value: CodeGrid) {
        let hid = this._rowsFromFolds;
        let folds: any; 
        this._rowsFromFolds = value.rows == null || (folds = this.folding.rows) != null && (value.rows === folds);
        this._grid = this._rowsFromFolds ? $eq.withPatch(value, { rows: this.folding.rows }) : value;
        if (this._rowsFromFolds && !hid) this.folding.check();
    }

    get hidesFolds(): boolean {
        return this._rowsFromFolds && this.folding.enabled;
    }

    get carets(): Rect[] {
        let carets = ($eq.collections.listCapacity(this._others.length + 1 | 0), [this.caretRect(this.caret)]);
        for (const other of $eq.collections.listWalk(this._others)) $eq.collections.listAdd(carets, this.caretRect(other.selection.focus));
        return carets;
    }

    get revealVersion(): number {
        return this._revealVersion;
    }

    get reading(): TextReading {
        const offsetOf = (position: CodePosition) => {
            if (position.line < first) return 0;
            if (position.line > last) return text.length;
            let offset = position.column;
            for (let line = first; line < position.line; line = line + 1 | 0) offset = offset + (lines[line - first | 0].length + 1 | 0) | 0;
            return offset;
        };
        let anchor = this._document.clamp(this._selection.anchor);
        let focus = this._document.clamp(this._selection.focus);
        let first = Math.max(0, focus.line - CodeEditorController.readingLines | 0);
        let last = Math.min(this._document.lineCount - 1 | 0, focus.line + CodeEditorController.readingLines | 0);
        let lines: string[] = ($eq.collections.listCapacity((last - first | 0) + 1 | 0), []);
        for (let line = first; line <= last; line = line + 1 | 0) $eq.collections.listAdd(lines, this._document.line(line));
        let text = $eq.text.join('\n', lines);
        return new TextReading(text, offsetOf(anchor), offsetOf(focus));
    }

    get composition(): CodeRange | null {
        return this._composition;
    }

    get languageAtCaret(): any {
        return this.highlighter.languageAt(this._document, this.caret);
    }

    get rulesAtCaret(): CodeLanguageRules {
        return this.languageAtCaret.rules;
    }

    get hasOtherCarets(): boolean {
        return this._others.length > 0;
    }

    select(value: CodeRange, keepCell: boolean, moved: boolean = false) {
        if (!keepCell) this._desiredAdvance = -1;
        let next = this.onElementEdges(value);
        if ($eq.equals(next, this._selection) && !moved) return;
        this._occurrence = null;
        this._selection = next;
        this._revealVersion = this._revealVersion + 1 | 0;
        if (!(this._step == null)) {
            this._stepMoved = true;
            return;
        }
        this.history.break();
        this.selectionChanged?.(next);
    }

    merge() {
        if (this._others.length === 0) return;
        let carets = [...$eq.collections.listCopy(this._others), new CodeCaret(this._selection, this._desiredAdvance)];
        let primary = carets.length - 1 | 0;
        let order: number[] = [];
        for (let i = 0; i < carets.length; i = i + 1 | 0) $eq.collections.listAdd(order, i);
        $eq.collections.listSortBy(order, (a: number, b: number) => carets[a].selection.start.compareTo(carets[b].selection.start), 'System.Comparison`1[System.Int32]');
        let merged: CodeCaret[] = [];
        let primaryAt = -1;
        for (const i of $eq.collections.listWalk(order)) {
            let caret = carets[i];
            if (merged.length > 0) {
                let last = merged[merged.length - 1].selection;
                let next = caret.selection;
                let meets = last.isEmpty || next.isEmpty ? CodePosition.opLessOrEqual(next.start, last.end) : CodePosition.opLessThan(next.start, last.end);
                if (meets) {
                    let end = CodePosition.opGreaterThan(next.end, last.end) ? next.end : last.end;
                    let keeps = i === primary ? next : (merged.length - 1 | 0) === primaryAt ? last : next;
                    let backwards = CodePosition.opLessThan(keeps.focus, keeps.anchor);
                    let range = backwards ? new CodeRange(end, last.start) : new CodeRange(last.start, end);
                    $eq.collections.listSet(merged, merged.length - 1, new CodeCaret(range, i === primary ? caret.advance : merged[merged.length - 1].advance));
                    if (i === primary) primaryAt = merged.length - 1 | 0;
                    continue;
                }
            }
            if (i === primary) primaryAt = merged.length;
            $eq.collections.listAdd(merged, caret);
        }
        $eq.collections.listClear(this._others);
        for (let i = 0; i < merged.length; i = i + 1 | 0) {
            if (i === primaryAt) {
                this._selection = merged[i].selection;
                this._desiredAdvance = merged[i].advance;
            } else $eq.collections.listAdd(this._others, merged[i]);
        }
    }

    onElementEdges(value: CodeRange) {
        let anchor = this._document.clamp(value.anchor);
        let focus = this._document.clamp(value.focus);
        let backwards = !$eq.equals(new CodeRange(anchor, focus).start, anchor);
        return $eq.equals(anchor, focus) ? new CodeRange(this.boundary(anchor, false)) : new CodeRange(this.boundary(anchor, backwards), this.boundary(focus, !backwards));
    }

    requestOpen(place: CodeLocation) {
        return this.openRequested?.(place);
    }

    write(edits: CodeEditSet, written: () => void) {
        if (this.readOnly) return false;
        this.rewrite(edits.here);
        written();
        if ($eq.collections.count(edits.elsewhere) > 0) this.editRequested?.(edits.elsewhere);
        return true;
    }

    revealInCenter(position: CodePosition) {
        return this.center(position, false);
    }

    revealInCenterIfOutsideView(position: CodePosition) {
        return this.center(position, true);
    }

    revealNearTopIfOutsideView(position: CodePosition) {
        let caret = this.caretRect(this._document.clamp(position));
        let top: number | null = null;
        if (this._view.height > 0) {
            if (this.inView(caret, position)) return;
            let gap = Math.max(this.pinnedScopes.heightOver(position.line), Math.max(Math.fround(5 * this.grid.cell.height), Math.fround(this._view.height * Math.fround(0.2))));
            top = Math.max(0, Math.max(Math.fround(Math.fround(caret.y + caret.height) - this._view.height), Math.fround(caret.y - gap)));
        }
        this.scroll(top, this.across(caret));
    }

    center(position: CodePosition, onlyOutside: boolean) {
        let caret = this.caretRect(this._document.clamp(position));
        let top: number | null = null;
        if (this._view.height > 0) {
            if (onlyOutside && this.inView(caret, position)) return;
            top = Math.max(0, Math.fround(Math.fround(caret.y + Math.fround(caret.height / 2)) - Math.fround(this._view.height / 2)));
        }
        this.scroll(top, this.across(caret));
    }

    inView(caret: Rect, position: CodePosition) {
        return caret.y >= Math.fround(this._view.y + this.pinnedScopes.heightOver(position.line)) && Math.fround(caret.y + caret.height) <= Math.fround(this._view.y + this._view.height);
    }

    revealUnder(position: CodePosition, over: number) {
        let caret = this.caretRect(this._document.clamp(position));
        this.scroll(this._view.height > 0 ? Math.max(0, Math.fround(caret.y - over)) : null, this.across(caret));
    }

    across(caret: Rect) {
        if (this._view.width <= 0) return null;
        if (caret.x < this._view.x) return caret.x;
        if (Math.fround(caret.x + caret.width) > Math.fround(this._view.x + this._view.width)) return Math.fround(Math.fround(caret.x + caret.width) - this._view.width);
        return null;
    }

    holdingTheCaretsLine(change: () => void) {
        let height = Math.fround(this.caretRect(this.caret).y - this._view.y);
        change();
        if (this._view.height > 0) this.scroll(Math.max(0, Math.fround(this.caretRect(this.caret).y - height)), null);
    }

    scrollTo(view: Rect) {
        return this.scroll(view.height > 0 ? view.y : null, view.width > 0 ? view.x : null);
    }

    scroll(top: number | null, left: number | null) {
        if (top == null && left == null) return;
        this._scrollVersion = this._scrollVersion + 1 | 0;
        let down: any; 
        if ((down = top) != null) this.verticalScroll = $eq.withPatch(new ScrollRequest(this._scrollVersion), { offset: down });
        let across: any; 
        if ((across = left) != null) this.horizontalScroll = $eq.withPatch(new ScrollRequest(this._scrollVersion), { offset: across });
        this.scrollRequested?.();
    }

    admitted(text: string) {
        return this.singleLine ? $eq.text.replace($eq.text.replace(text, '\r', '', 'ordinal'), '\n', '', 'ordinal') : text;
    }

    widthsChanged(line: number, linesInserted: number, linesRemoved: number) {
        if (this._widths == null) return;
        let old = this._widths;
        let gone = Math.min(linesRemoved + 1 | 0, old.length - line | 0);
        let lostTheWidest = false;
        for (let i = line; i < (line + gone | 0); i = i + 1 | 0) if (old[i] >= this._widest) lostTheWidest = true;
        if (linesInserted === linesRemoved && gone === (linesRemoved + 1 | 0)) {
            let widestHere = 0;
            for (let i = line; i <= (line + linesInserted | 0); i = i + 1 | 0) {
                let width = CodeLineCells.widthOf(this._document.line(i), this._widthsTabs);
                $eq.collections.listSet(old, i, width);
                if (width > widestHere) widestHere = width;
            }
            if (lostTheWidest && widestHere < this._widest) this._widest = CodeEditorController.widest(old); else if (widestHere > this._widest) this._widest = widestHere;
            return;
        }
        let next: number[] = ($eq.collections.listCapacity(((old.length - gone | 0) + linesInserted | 0) + 1 | 0), []);
        for (let i = 0; i < line; i = i + 1 | 0) $eq.collections.listAdd(next, old[i]);
        let measuredWidest = 0;
        for (let i = line; i <= (line + linesInserted | 0); i = i + 1 | 0) {
            let width = CodeLineCells.widthOf(this._document.line(i), this._widthsTabs);
            if (width > measuredWidest) measuredWidest = width;
            $eq.collections.listAdd(next, width);
        }
        for (let i = line + gone | 0; i < old.length; i = i + 1 | 0) $eq.collections.listAdd(next, old[i]);
        this._widths = next;
        if (lostTheWidest) this._widest = CodeEditorController.widest(next); else if (measuredWidest > this._widest) this._widest = measuredWidest;
    }

    static widest(widths: number[]) {
        let widest = 0;
        for (const width of $eq.collections.listWalk(widths)) if (width > widest) widest = width;
        return widest;
    }

    cellsOf(line: number) {
        let text = this._document.line(line);
        let tabSize = this.rules.indentWidth;
        let hints = this.inlayHints.on(line);
        let cells!: CodeLineCells; 
        if ((($0) => ($0.has(line) ? ((cells = $0.get(line)), true) : ((cells = null!), false)))(this._cells) && cells.text === text && cells.tabSize === tabSize && CodeInlayHints.same(cells.hints, hints)) return cells;
        cells = new CodeLineCells(text, tabSize, hints);
        $eq.mapSet(this._cells, line, cells);
        return cells;
    }

    advancesOf(line: number, measure: (value: string) => number) {
        let cells = this.cellsOf(line);
        let advances!: CodeLineAdvances; 
        if ((($0) => ($0.has(line) ? ((advances = $0.get(line)), true) : ((advances = null!), false)))(this._advances) && advances.text === cells.text && advances.measure === measure) return advances;
        advances = new CodeLineAdvances(cells, measure);
        $eq.mapSet(this._advances, line, advances);
        return advances;
    }

    advanceOf(line: number, column: number) {
        let measure: any; 
        return (measure = this.grid.measure) != null ? this.advancesOf(line, measure).of(column) : Math.fround(this.cellsOf(line).cellOf(column));
    }

    columnAtAdvance(line: number, advance: number) {
        let measure: any; 
        return (measure = this.grid.measure) != null ? this.advancesOf(line, measure).columnAt(advance) : this.cellsOf(line).columnAt(advance);
    }

    advanceAtX(x: number) {
        return this.grid.measure == null ? Math.fround(Math.fround(x - this.grid.origin.x) / this.grid.cell.width) : Math.fround(x - this.grid.origin.x);
    }

    xAtAdvance(advance: number) {
        return this.grid.measure == null ? Math.fround(this.grid.origin.x + Math.fround(advance * this.grid.cell.width)) : Math.fround(this.grid.origin.x + advance);
    }

    widthOf(line: number) {
        return this.advanceOf(line, this._document.line(line).length);
    }

    topOf(line: number) {
        return Math.fround(this.grid.origin.y + Math.fround(Math.fround(this.grid.rowOf(line)) * this.grid.cell.height));
    }

    before(position: CodePosition) {
        let here = this._document.clamp(position);
        if (here.column > 0) return $eq.withPatch(here, { column: this.cellsOf(here.line).previous(here.column) });
        if (here.line === 0) return CodePosition.start;
        return new CodePosition(here.line - 1 | 0, this._document.line(here.line - 1 | 0).length);
    }

    boundary(position: CodePosition, after: boolean) {
        let cells = this.cellsOf(position.line);
        if (position.column <= 0 || position.column >= cells.text.length) return position;
        let element = cells.elementAt(cells.indexOf(position.column));
        if (element.start === position.column) return position;
        return $eq.withPatch(position, { column: after ? element.end : element.start });
    }

    after(position: CodePosition) {
        let here = this._document.clamp(position);
        if (here.column < this._document.line(here.line).length) return $eq.withPatch(here, { column: this.cellsOf(here.line).next(here.column) });
        if (here.line === (this._document.lineCount - 1 | 0)) return here;
        return new CodePosition(here.line + 1 | 0, 0);
    }

    foldsChanged() {
        if (!this._rowsFromFolds) return;
        let before = this._grid.rows;
        this._grid = $eq.withPatch(this._grid, { rows: this.folding.rows });
        this.keepTheTopLine(before);
        this.inlayHints.viewed();
    }

    keepTheTopLine(before: CodeRows | null) {
        if (this._view.height <= 0) return;
        let origin = this._grid.origin.y;
        let lineHeight = this._grid.cell.height;
        if (lineHeight <= 0) return;
        let topRow = $eq.num.saturate(Math.floor(Math.fround(Math.max(0, Math.fround(this._view.y - origin)) / lineHeight)));
        let within = Math.fround(Math.fround(this._view.y - origin) - Math.fround(Math.fround(topRow) * lineHeight));
        let line = before?.lineAtRow(topRow) ?? Math.min(topRow, this._document.lineCount - 1 | 0);
        let row = this._grid.rows?.rowOf(line) ?? line;
        let top = Math.max(0, Math.fround(Math.fround(origin + Math.fround(Math.fround(row) * lineHeight)) + within));
        if (Math.abs(Math.fround(top - this._view.y)) < 0.5) return;
        this.scroll(top, null);
    }

    selectionBandsIn(first: number, last: number) {
        let bands: Rect[] = [];
        for (const selection of $eq.collections.sequenceWalk(this.selectionsIn(first, last))) this.bandsOf(selection, first, last, bands);
        return bands;
    }

    selectionsIn(first: number, last: number) {
        let all: CodeRange[] = [];
        let placed = false;
        for (const other of $eq.collections.listWalk(this._others)) {
            if (!placed && CodePosition.opLessThan(this._selection.start, other.selection.start)) {
                if (CodeEditorController.reaches(this._selection, first, last)) $eq.collections.listAdd(all, this._selection);
                placed = true;
            }
            if (CodeEditorController.reaches(other.selection, first, last)) $eq.collections.listAdd(all, other.selection);
        }
        if (!placed && CodeEditorController.reaches(this._selection, first, last)) $eq.collections.listAdd(all, this._selection);
        return all;
    }

    caretLinesIn(first: number, last: number) {
        let lines: number[] = [];
        for (const selection of $eq.collections.sequenceWalk(this.selectionsIn(first, last))) {
            let line = selection.focus.line;
            if (line < first || line > last || lines.length > 0 && lines[lines.length - 1] === line) continue;
            $eq.collections.listAdd(lines, line);
        }
        return lines;
    }

    static reaches(selection: CodeRange, first: number, last: number) {
        return selection.end.line >= first && selection.start.line <= last;
    }

    bandsOf(selection: CodeRange, first: number, last: number, bands: Rect[]) {
        if (selection.isEmpty) return;
        let start = selection.start;
        let end = selection.end;
        for (let line = Math.max(start.line, first); line <= Math.min(end.line, last); line = line + 1 | 0) {
            let from = line === start.line ? start.column : 0;
            let rows: any; 
            if ((rows = this.grid.rows) != null && !rows.isVisible(line)) continue;
            let fromAdvance = this.grid.measure == null ? Math.fround(this.cellsOf(line).startOf(from)) : this.advanceOf(line, from);
            let toAdvance = line === end.line ? this.grid.measure == null ? Math.fround(this.cellsOf(line).endOf(end.column)) : this.advanceOf(line, end.column) : this.grid.measure == null ? Math.fround(this.cellsOf(line).width + 1 | 0) : Math.fround(this.advanceOf(line, this._document.line(line).length) + this.grid.cell.width);
            if (toAdvance <= fromAdvance) continue;
            let width = this.grid.measure == null ? Math.fround(Math.fround(toAdvance - fromAdvance) * this.grid.cell.width) : Math.fround(toAdvance - fromAdvance);
            $eq.collections.listAdd(bands, new Rect(this.xAtAdvance(fromAdvance), this.topOf(line), width, this.grid.cell.height));
        }
    }

    leaveCode() {
        this.rename.dismiss();
        this.completion.dismiss();
        this.hover.dismiss();
        this.signatureHelp.dismiss();
        if (!(this.composition == null)) this.setComposition('');
    }

    caretRect(position: CodePosition) {
        return new Rect(this.xAtAdvance(this.advanceOf(position.line, position.column)), this.topOf(position.line), CodeEditorController.caretWidth, this.grid.cell.height);
    }

    positionAt(point: Point) {
        let rows = this.grid.rows?.rowCount ?? this._document.lineCount;
        if (point.y >= Math.fround(this.grid.origin.y + Math.fround(Math.fround(rows) * this.grid.cell.height))) return this._document.end;
        let target = this._document.clamp(new CodePosition(Math.max(0, this.grid.lineAt(point.y)), 0)).line;
        return new CodePosition(target, this.columnAtAdvance(target, this.advanceAtX(point.x)));
    }

    characterAt(point: Point) {
        let rows = this.grid.rows?.rowCount ?? this._document.lineCount;
        if (point.x < this.grid.origin.x || point.y < this.grid.origin.y) return null;
        let row = $eq.num.saturate(Math.floor(Math.fround(Math.fround(point.y - this.grid.origin.y) / this.grid.cell.height)));
        if (row >= rows) return null;
        let map: any; 
        if ((map = this.grid.rows) != null && map.rowAt(row).kind !== 'line') return null;
        let line = this.grid.lineAt(point.y);
        if (line < 0 || line >= this._document.lineCount) return null;
        let advance = this.advanceAtX(point.x);
        let measure: any; 
        let column = (measure = this.grid.measure) != null ? this.advancesOf(line, measure).columnUnder(advance) : this.cellsOf(line).columnUnder(advance);
        return column < 0 ? null : new CodePosition(line, column);
    }

    handleKey(key: string, modifiers: number, convention: $KeyboardConventionValue, clipboard: any, unmodified: string | null = null) {
        if (!CodeKeymap.isModifierKey(key)) {
            this.definitions.clearLink();
            if (this.unsay() && key === 'Escape' && modifiers === 0) return true;
        }
        if (this.actions.key(key, modifiers)) return true;
        return this.goTo.isOpen ? this.goTo.key(key, modifiers) : CodeKeymap.handle(this, key, modifiers, convention, clipboard, unmodified);
    }

    claimsEscape(convention: $KeyboardConventionValue) {
        return !(this.goTo.notFound == null) || !(this.rename.refusal == null) || !(this.actions.nothingAt == null) || this.actions.takesKeys || this.goTo.isOpen || CodeKeymap.claims(this, KeyChord.escape, convention);
    }

    unsay() {
        let found = this.goTo.unsay();
        let refused = this.rename.unsay();
        return this.actions.unsay() || refused || found;
    }

    execute(command: $CodeCommandValue, clipboard: any = null) {
        switch (command) {
            case 'cursorLeft':
                return this.step('character', 'backward', false);
            case 'cursorLeftSelect':
                return this.step('character', 'backward', true);
            case 'cursorRight':
                return this.step('character', 'forward', false);
            case 'cursorRightSelect':
                return this.step('character', 'forward', true);
            case 'cursorUp':
                return this.step('line', 'backward', false);
            case 'cursorUpSelect':
                return this.step('line', 'backward', true);
            case 'cursorDown':
                return this.step('line', 'forward', false);
            case 'cursorDownSelect':
                return this.step('line', 'forward', true);
            case 'cursorWordLeft':
                return this.step('word', 'backward', false);
            case 'cursorWordLeftSelect':
                return this.step('word', 'backward', true);
            case 'cursorWordRight':
                return this.step('word', 'forward', false);
            case 'cursorWordRightSelect':
                return this.step('word', 'forward', true);
            case 'cursorLineStart':
                return this.step('lineBoundary', 'backward', false);
            case 'cursorLineStartSelect':
                return this.step('lineBoundary', 'backward', true);
            case 'cursorLineEnd':
                return this.step('lineBoundary', 'forward', false);
            case 'cursorLineEndSelect':
                return this.step('lineBoundary', 'forward', true);
            case 'cursorDocumentStart':
                return this.step('documentBoundary', 'backward', false);
            case 'cursorDocumentStartSelect':
                return this.step('documentBoundary', 'backward', true);
            case 'cursorDocumentEnd':
                return this.step('documentBoundary', 'forward', false);
            case 'cursorDocumentEndSelect':
                return this.step('documentBoundary', 'forward', true);
            case 'cursorPageUp':
                return this.step('page', 'backward', false);
            case 'cursorPageUpSelect':
                return this.step('page', 'backward', true);
            case 'cursorPageDown':
                return this.step('page', 'forward', false);
            case 'cursorPageDownSelect':
                return this.step('page', 'forward', true);
            case 'selectAll':
                this.selectAll();
                return true;
            case 'newLine':
                return this.insertNewLine();
            case 'deleteLeft':
                return this.deleteBackward('character');
            case 'deleteRight':
                return this.deleteForward('character');
            case 'deleteWordLeft':
                return this.deleteBackward('word');
            case 'deleteWordRight':
                return this.deleteForward('word');
            case 'deleteToLineStart':
                return this.deleteBackward('lineBoundary');
            case 'indent':
                return !this.readOnly && !this.tabMovesFocus && this.indent();
            case 'outdent':
                return !this.readOnly && !this.tabMovesFocus && this.outdent();
            case 'toggleLineComment':
                return this.toggleLineComment();
            case 'undo':
                return this.undo();
            case 'redo':
                return this.redo();
            case 'moveLinesUp':
                return this.moveLines('backward');
            case 'moveLinesDown':
                return this.moveLines('forward');
            case 'copyLinesUp':
                return this.copyLines('backward');
            case 'copyLinesDown':
                return this.copyLines('forward');
            case 'deleteLines':
                return this.deleteLines();
            case 'joinLines':
                return this.joinLines();
            case 'sortLinesAscending':
                return this.sortLines(false);
            case 'sortLinesDescending':
                return this.sortLines(true);
            case 'insertLineAbove':
                return this.insertLine('backward');
            case 'insertLineBelow':
                return this.insertLine('forward');
            case 'addCursorAbove':
                return this.addCursor('backward');
            case 'addCursorBelow':
                return this.addCursor('forward');
            case 'addNextOccurrence':
                return this.addNextOccurrence();
            case 'selectAllOccurrences':
                return this.selectAllOccurrences();
            case 'removeSecondaryCursors':
                return this.droppingAnUnshownList(this.removeSecondaryCursors());
            case 'nextTabStop':
                return !this.readOnly && !this.tabMovesFocus && this.snippet.next();
            case 'previousTabStop':
                return !this.readOnly && !this.tabMovesFocus && this.snippet.previous();
            case 'leaveSnippet':
                return this.droppingAnUnshownList(this.snippet.leave());
            case 'goToLine':
                if (!this.goTo.hasField) return false;
                this.goTo.open('line');
                return true;
            case 'goToSymbol':
                if (!this.goTo.hasField) return false;
                this.goTo.open('symbol');
                return true;
            case 'find':
                if (!this.find.hasBar) return false;
                this.find.open();
                return true;
            case 'findReplace':
                if (!this.find.hasBar || this.readOnly) return false;
                this.find.open(true);
                return true;
            case 'findNext':
                if (!this.find.hasSomethingToLookFor) return false;
                this.find.next();
                return true;
            case 'findPrevious':
                if (!this.find.hasSomethingToLookFor) return false;
                this.find.previous();
                return true;
            case 'toggleFindMatchCase':
                return this.lookFor($eq.withPatch(this.find.search, { matchCase: !this.find.search.matchCase }));
            case 'toggleFindWholeWord':
                return this.lookFor($eq.withPatch(this.find.search, { wholeWord: !this.find.search.wholeWord }));
            case 'toggleFindRegex':
                return this.lookFor($eq.withPatch(this.find.search, { isRegex: !this.find.search.isRegex }));
            case 'replaceOne':
                if (!this.find.isReplacing) return false;
                this.find.replace();
                return true;
            case 'replaceAll':
                if (!this.find.isReplacing) return false;
                this.find.replaceAll();
                return true;
            case 'selectAllMatches':
                return this.find.isOpen && this.find.selectAll();
            case 'rename':
                return this.rename.start();
            case 'showActions':
                return this.actions.show();
            case 'formatDocument':
                return this.formatting.format();
            case 'formatSelection':
                return this.formatting.formatSelection();
            case 'navigateBack':
                return this.jumpList.back();
            case 'navigateForward':
                return this.jumpList.forward();
            case 'goToDefinition':
                return this.goTo.definition('definition');
            case 'goToDeclaration':
                return this.goTo.definition('declaration');
            case 'goToTypeDefinition':
                return this.goTo.definition('typeDefinition');
            case 'goToImplementation':
                return this.goTo.definition('implementation');
            case 'findReferences':
                return this.goTo.references();
            case 'nextReference':
                return this.goTo.nextPlace();
            case 'previousReference':
                return this.goTo.previousPlace();
            case 'fold':
                return this.hidesFolds && this.folding.fold(this._selection.focus.line);
            case 'unfold':
                return this.hidesFolds && this.folding.unfold(this._selection.focus.line);
            case 'foldRecursively':
                return this.hidesFolds && this.folding.foldRecursively(this._selection.focus.line);
            case 'unfoldRecursively':
                return this.hidesFolds && this.folding.unfoldRecursively(this._selection.focus.line);
            case 'toggleFold':
                return this.hidesFolds && this.folding.toggle(this._selection.focus.line);
            case 'foldAll':
                return this.hidesFolds && this.folding.foldAll();
            case 'unfoldAll':
                return this.hidesFolds && this.folding.unfoldAll();
            case 'copy':
                if (clipboard == null) return false;
                clipboard.write(this.copyText());
                return true;
            case 'cut':
                if (clipboard == null) return false;
                clipboard.write(this.copyText());
                this.cut();
                return true;
            case 'paste':
                if (clipboard == null) return false;
                this.pasteFromAsync(clipboard);
                return true;
            case 'completionShow':
                return this.completion.invoke();
            case 'completionNext':
                return this.completion.takesKeys && this.completion.move(1);
            case 'completionPrevious':
                return this.completion.takesKeys && this.completion.move(-1);
            case 'completionNextPage':
                return this.completion.takesKeys && this.completion.movePage(1);
            case 'completionPreviousPage':
                return this.completion.takesKeys && this.completion.movePage(-1);
            case 'completionAccept':
                return this.completion.takesKeys && this.completion.accept();
            case 'completionAcceptChangingText':
                return this.completion.takesKeys && this.completion.acceptChangesText && this.completion.accept();
            case 'completionHide':
                return this.completion.takesKeys && this.completion.dismiss();
            case 'signatureHelpShow':
                return this.signatureHelp.invoke();
            case 'signatureHelpNext':
                return !this.hover.isOpen && this.signatureHelp.takesKeys && this.signatureHelp.move(1);
            case 'signatureHelpPrevious':
                return !this.hover.isOpen && this.signatureHelp.takesKeys && this.signatureHelp.move(-1);
            case 'signatureHelpHide':
                return this.droppingAnUnshownList(this.signatureHelp.isDrawn && this.signatureHelp.dismiss());
            case 'hoverShow':
                return this.hover.showAt(this.caret);
            case 'hoverHide':
                return this.droppingAnUnshownList(this.hover.isDrawn && this.hover.dismiss());
            case 'problemNext':
                return !(this.diagnostics.next(false) == null);
            case 'problemPrevious':
                return !(this.diagnostics.next(true) == null);
            case 'releaseKeyboard':
                this.completion.dismiss();
                this.tabMovesFocus = true;
                return false;
            default:
                return false;
        }
    }

    droppingAnUnshownList(closed: boolean) {
        if (closed && !this.completion.isOpen) this.completion.dismiss();
        return closed;
    }

    canExecute(command: $CodeCommandValue) {
        return (() => {let help: any;  const $s = command; if (($s === 'none' || $s === 'releaseKeyboard')) return false; if ((($s === 'newLine' || $s === 'cut') || $s === 'paste')) return !this.readOnly; if ((($s === 'deleteLeft' || $s === 'deleteWordLeft') || $s === 'deleteToLineStart')) return !this.readOnly && (this._others.length > 0 || !this._selection.isEmpty || !$eq.equals(this.caret, CodePosition.start)); if (($s === 'deleteRight' || $s === 'deleteWordRight')) return !this.readOnly && (this._others.length > 0 || !this._selection.isEmpty || !$eq.equals(this.caret, this._document.end)); if ($s === 'toggleLineComment') return !this.readOnly && CodeEditorController.hasComment(this.highlighter.languageOf(this._document, this.caret.line).rules); if (($s === 'indent' || $s === 'outdent')) return !this.readOnly && !this.tabMovesFocus; if ($s === 'undo') return !this.readOnly && this.history.canUndo; if ($s === 'redo') return !this.readOnly && this.history.canRedo; if ($s === 'completionShow') return !this.readOnly && $eq.collections.count(this.completion.providers) > 0; if (((($s === 'completionNext' || $s === 'completionPrevious') || $s === 'completionNextPage') || $s === 'completionPreviousPage')) return this.completion.takesKeys && $eq.collections.count(this.completion.items) > 1; if (($s === 'completionAccept' || $s === 'completionHide')) return this.completion.takesKeys; if ($s === 'completionAcceptChangingText') return this.completion.takesKeys && this.completion.acceptChangesText; if ($s === 'signatureHelpShow') return $eq.collections.count(this.signatureHelp.providers) > 0; if (($s === 'signatureHelpNext' || $s === 'signatureHelpPrevious')) return !this.hover.isOpen && this.signatureHelp.takesKeys && (help = this.signatureHelp.help) != null && $eq.collections.count(help.signatures) > 1; if ($s === 'signatureHelpHide') return this.signatureHelp.takesKeys; if ($s === 'hoverShow') return this.hover.canShowAt(this.caret); if ($s === 'hoverHide') return this.hover.takesKeys; if (($s === 'problemNext' || $s === 'problemPrevious')) return $eq.collections.count(this.diagnostics.items) > 0; if ($s === 'moveLinesUp') return !this.readOnly && (this._others.length > 0 || this.selectedLines()[0] > 0); if ($s === 'moveLinesDown') return !this.readOnly && (this._others.length > 0 || this._selection.end.line < (this._document.lineCount - 1 | 0)); if (((($s === 'copyLinesUp' || $s === 'copyLinesDown') || $s === 'insertLineAbove') || $s === 'insertLineBelow')) return !this.readOnly; if ($s === 'deleteLines') return !this.readOnly && (this._document.lineCount > 1 || this._document.line(0).length > 0); if ($s === 'joinLines') return !this.readOnly && (this._others.length > 0 || this.canJoin()); if ($s === 'removeSecondaryCursors') return this._others.length > 0; if ($s === 'nextTabStop') return !this.readOnly && !this.tabMovesFocus && this.snippet.isActive; if ($s === 'previousTabStop') return !this.readOnly && !this.tabMovesFocus && this.snippet.hasPrevious; if ($s === 'leaveSnippet') return this.snippet.isActive; if ($s === 'find') return this.find.hasBar; if ($s === 'findReplace') return this.find.hasBar && !this.readOnly; if (($s === 'findNext' || $s === 'findPrevious')) return this.find.hasSomethingToLookFor; if ((($s === 'toggleFindMatchCase' || $s === 'toggleFindWholeWord') || $s === 'toggleFindRegex')) return this.find.isOpen; if (($s === 'replaceOne' || $s === 'replaceAll')) return this.find.isReplacing; if ($s === 'selectAllMatches') return this.find.isOpen && $eq.collections.count(this.find.matches) > 0; if ($s === 'rename') return this.rename.canStart; if ($s === 'showActions') return this.actions.canShow; if (($s === 'formatDocument' || $s === 'formatSelection')) return this.formatting.canFormat; if (($s === 'goToLine' || $s === 'goToSymbol')) return this.goTo.hasField; if ($s === 'navigateBack') return this.jumpList.canGoBack; if ($s === 'navigateForward') return this.jumpList.canGoForward; if (((($s === 'goToDefinition' || $s === 'goToDeclaration') || $s === 'goToTypeDefinition') || $s === 'goToImplementation')) return $eq.collections.count(this.definitions.providers) > 0; if ($s === 'findReferences') return $eq.collections.count(this.references.providers) > 0; if (($s === 'nextReference' || $s === 'previousReference')) return $eq.collections.count(this.goTo.places) > 0; if ($s === 'fold') return this.hidesFolds && this.folding.canFold(this._selection.focus.line); if ($s === 'unfold') return this.hidesFolds && this.folding.canUnfold(this._selection.focus.line); if ((($s === 'foldRecursively' || $s === 'unfoldRecursively') || $s === 'toggleFold')) return this.hidesFolds && this.folding.canToggle(this._selection.focus.line); if ($s === 'foldAll') return this.hidesFolds && this.folding.any(false); if ($s === 'unfoldAll') return this.hidesFolds && this.folding.any(true); if ($s === 'sortLinesAscending') return !this.readOnly && (this._others.length > 0 || this.unsorted(false)); if ($s === 'sortLinesDescending') return !this.readOnly && (this._others.length > 0 || this.unsorted(true)); return true; })();
    }

    unsorted(descending: boolean) {
        let [first, last] = this.selectedLines();
        return !this.linesInOrder(first, last, descending);
    }

    canJoin() {
        let [first, last] = this.joinedLines();
        return last > first || first < (this._document.lineCount - 1 | 0);
    }

    joinedLines(): [number, number] {
        return [this._selection.start.line, this._selection.end.line];
    }

    step(motion: $CodeMotionValue, direction: $CodeDirectionValue, extend: boolean) {
        this.move(motion, direction, extend);
        return true;
    }

    handleText(text: string) {
        if (this.goTo.isOpen) {
            this.goTo.type(text);
            return true;
        }
        text = this.admitted(text);
        if (this.readOnly || text.length === 0) return false;
        this.tabMovesFocus = false;
        let committing = !(this._composition == null);
        this.endComposition();
        if (text.length === 1 && this.completion.acceptsOn(text[0])) this.completion.accept();
        let typed = false;
        let starts = $eq.text.textElementStarts(text);
        for (let i = 0; i < starts.length; i = i + 1 | 0) {
            let end = (i + 1 | 0) < starts.length ? starts[i + 1 | 0] : text.length;
            let element = $eq.text.substring(text, starts[i], end - starts[i] | 0);
            typed = $eq.logic.or(typed, element.length === 1 ? this.type(element[0]) : this.atEveryCaret(() => this.edit(this._selection, element, true)));
        }
        if (committing) this.history.break();
        if (typed) {
            this.completion.typed(text[text.length - 1 | 0]);
            this.signatureHelp.typed(text[text.length - 1 | 0]);
        }
        return typed;
    }

    setComposition(text: string) {
        if (this.readOnly || this.goTo.isOpen && text.length > 0) return false;
        text = this.admitted(text);
        let current: any; 
        if (!((current = this._composition) != null)) {
            if (text.length === 0) return false;
            this.history.break();
            this._compositionSelection = this._selection;
            let over = new CodeRange(this._document.clamp(this._selection.start), this._document.clamp(this._selection.end));
            this._compositionReplaced = this._document.textIn(over);
            this._composition = this.replaceUnrecorded(over, text);
            return true;
        }
        if (text.length === 0) {
            this.replaceUnrecorded(current, this._compositionReplaced);
            this._composition = null;
            this._selection = new CodeRange(this._document.clamp(this._compositionSelection.anchor), this._document.clamp(this._compositionSelection.focus));
            this._revealVersion = this._revealVersion + 1 | 0;
            this.selectionChanged?.(this._selection);
            return true;
        }
        this._composition = this.replaceUnrecorded(current, text);
        return true;
    }

    endComposition() {
        let current: any; 
        if (!((current = this._composition) != null)) return;
        this.replaceUnrecorded(current, this._compositionReplaced);
        this._composition = null;
        this._selection = new CodeRange(this._document.clamp(this._compositionSelection.anchor), this._document.clamp(this._compositionSelection.focus));
    }

    replaceUnrecorded(range: CodeRange, text: string) {
        let ordered = new CodeRange(this._document.clamp(range.start), this._document.clamp(range.end));
        let removed = this._document.textIn(ordered);
        let before = this._selection;
        let caret!: CodePosition; 
        let next = this._document.replace(ordered, text, { get v() { return caret; }, set v($v) { caret = $v; } });
        this._document = next;
        this._selection = new CodeRange(caret);
        this._revealVersion = this._revealVersion + 1 | 0;
        this._desiredAdvance = -1;
        let edit = new CodeEdit(ordered, removed, next.textIn(new CodeRange(ordered.start, caret)), before, this._selection, false);
        this.took(edit);
        if (this._others.length > 0) this.carryOthers(edit);
        this.raise(new CodeChange($eq.held([edit], '<>z__ReadOnlySingleElementList`1[eQuantic.UI.Code.CodeEdit]')));
        return new CodeRange(ordered.start, caret);
    }

    keyboardMoved() {
        if (!this.focusNode.hasFocus) {
            this.keyboardLeft();
            return;
        }
        this.history.break();
        this.tabMovesFocus = false;
        this.rename.codeFocusChanged(true);
        this.actions.codeFocusChanged(true);
    }

    keyboardLeft() {
        this.history.break();
        this.tabMovesFocus = false;
        this.rename.codeFocusChanged(false);
        this.actions.codeFocusChanged(false);
        this.completion.dismiss();
        this.hover.dismiss();
        this.signatureHelp.dismiss();
        this.unsay();
        this.definitions.clearLink();
        this._linkPress = -1;
        this.pendingChord = null;
        if (!(this._composition == null)) this.setComposition('');
        this._dragging = false;
    }

    handlePointer(phase: $PointerPhaseValue, position: Point, modifiers: number, clicks: number) {
        switch (phase) {
            case 'down':
                {
                    this.goTo.dismiss();
                    this.rename.dismiss();
                    this.actions.leave();
                    this.unsay();
                    this.hover.dismiss();
                    this.pendingChord = null;
                    if (this.onPlaceholder(position)) return false;
                    let at = this.positionAt(position);
                    this._linkPress = clicks === 1 && CodeDefinitions.follows(modifiers) && $eq.collections.count(this.definitions.providers) > 0 && !(this.characterAt(position) == null) ? at.line : -1;
                    let alt = (modifiers & 2) !== 0;
                    if (alt && clicks < 2 && (modifiers & 1) !== 0) {
                        let anchor = this._selection.anchor;
                        this._column = new CodeCaret(new CodeRange(anchor), this.advanceOf(anchor.line, anchor.column));
                        this.selectColumn(at.line, this.advanceAtX(position.x));
                        this._dragging = true;
                        return true;
                    }
                    if (alt && clicks < 2) {
                        this.toggleCaret(at);
                        this._dragging = true;
                        return true;
                    }
                    if (alt && clicks === 2) {
                        $eq.collections.listAdd(this._others, new CodeCaret(this._selection, this._desiredAdvance));
                        this.placed(new CodeCaret(this.wordRange(at), -1));
                        return true;
                    }
                    if (clicks >= 3) this.selectLine(at.line); else if (clicks === 2) this.selectWord(at); else if ((modifiers & 1) !== 0) this.selection = new CodeRange(this._selection.anchor, at); else this.selection = new CodeRange(at);
                    this._dragging = clicks < 2;
                    return true;
                }
            case 'move':
                {
                    if (!this._dragging || this.onPlaceholder(position)) return false;
                    let at = this.positionAt(position);
                    if (!(this._column == null)) {
                        this.selectColumn(at.line, this.advanceAtX(position.x));
                        return true;
                    }
                    if ($eq.equals(at, this._selection.focus)) return false;
                    this._linkPress = -1;
                    this.select(new CodeRange(this._selection.anchor, at), false);
                    return true;
                }
            case 'up':
            case 'cancel':
                {
                    this._dragging = false;
                    this._column = null;
                    let press = this._linkPress;
                    this._linkPress = -1;
                    if (phase === 'up' && press >= 0 && this.positionAt(position).line === press) {
                        this.definitions.clearLink();
                        this.goTo.followLink();
                    }
                    return false;
                }
            case 'hover':
                {
                    let character = this.characterAt(position);
                    this.hover.pointerAt(character);
                    this.definitions.pointerAt(character, modifiers);
                    return false;
                }
            case 'exit':
                this.hover.pointerLeft();
                this.definitions.clearLink();
                return false;
            default:
                return false;
        }
    }

    cursorAt(position: Point) {
        return this.definitions.onLink(this.characterAt(position)) ? 'pointer' : 'text';
    }

    onPlaceholder(point: Point) {
        let rows: any; 
        if (!((rows = this.grid.rows) != null)) return false;
        let row = $eq.num.saturate(Math.floor(Math.fround(Math.fround(point.y - this.grid.origin.y) / this.grid.cell.height)));
        return row >= 0 && row < rows.rowCount && rows.rowAt(row).kind === 'placeholder';
    }

    apply(range: CodeRange, text: string) {
        return this.edit(range, text, false);
    }

    edit(range: CodeRange, text: string, typed: boolean, after: CodeRange | null = null) {
        if (this.readOnly) return false;
        if (this.singleLine && (text.includes('\n') || text.includes('\r'))) return false;
        let ordered = new CodeRange(this._document.clamp(range.start), this._document.clamp(range.end));
        let removed = this._document.textIn(ordered);
        if (removed.length === 0 && text.length === 0) return false;
        let before = this._selection;
        let found = this._step == null ? this.selections : [];
        let caret!: CodePosition; 
        let next = this._document.replace(ordered, text, { get v() { return caret; }, set v($v) { caret = $v; } });
        this._document = next;
        let left: any; 
        this._selection = (left = after) != null ? this.onElementEdges(left) : new CodeRange(caret);
        this._revealVersion = this._revealVersion + 1 | 0;
        let edit = new CodeEdit(ordered, removed, next.textIn(new CodeRange(ordered.start, caret)), before, this._selection, typed);
        this.took(edit);
        this._desiredAdvance = -1;
        let step: any; 
        if ((step = this._step) != null) $eq.collections.listAdd(step, edit); else {
            if (this._others.length > 0) this.carryOthers(edit);
            this.history.record(new CodeStep($eq.held([edit], '<>z__ReadOnlySingleElementList`1[eQuantic.UI.Code.CodeEdit]'), found, this.selections));
            this.raise(new CodeChange($eq.held([edit], '<>z__ReadOnlySingleElementList`1[eQuantic.UI.Code.CodeEdit]')));
        }
        return true;
    }

    carryOthers(edit: CodeEdit) {
        let shift = new CodeShift(edit);
        for (let i = 0; i < this._others.length; i = i + 1 | 0) $eq.collections.listSet(this._others, i, $eq.withPatch(this._others[i], { selection: shift.carry(this._others[i].selection) }));
        this.merge();
    }

    asOneStep(edits: () => boolean) {
        if (!(this._step == null)) return edits();
        let step: CodeEdit[] = [];
        let before = this._selection;
        let found = this.selections;
        this._step = step;
        this._stepMoved = false;
        try {
            return edits() || step.length > 0;
        } finally {
            this._step = null;
            this.history.record(new CodeStep($eq.held(step, 'System.Collections.Generic.List`1[eQuantic.UI.Code.CodeEdit]'), found, this.selections));
            if (this._stepMoved) this.history.break();
            if (step.length > 0) this.raise(new CodeChange($eq.held(this.heard(step, before), 'System.Collections.Generic.List`1[eQuantic.UI.Code.CodeEdit]'))); else if (this._stepMoved) this.selectionChanged?.(this._selection);
        }
    }

    atEveryCaret(command: () => boolean) {
        if (this._others.length === 0) return command();
        let primary: any; 
        let carets = this.caretsInOrder({ get v() { return primary; }, set v($v) { primary = $v; } });
        let units: CodeCaret[][] = [];
        for (const caret of $eq.collections.listWalk(carets)) $eq.collections.listAdd(units, [caret]);
        return this.atEvery(units, primary, 0, (unit: number) => {
            this._selection = units[unit][0].selection;
            this._desiredAdvance = units[unit][0].advance;
            let made = command();
            return [made, [new CodeCaret(this._selection, this._desiredAdvance)]];
        });
    }

    atEveryBlock(lines: (value: CodeRange) => [number, number], touching: boolean, command: (value: CodeCaret[]) => CodeCaret[] | null) {
        let primary: any; 
        let carets = this.caretsInOrder({ get v() { return primary; }, set v($v) { primary = $v; } });
        let units: CodeCaret[][] = [];
        let last = -1;
        let primaryUnit = 0;
        let primaryIndex = 0;
        for (let i = 0; i < carets.length; i = i + 1 | 0) {
            let taken = lines(carets[i].selection);
            if (units.length > 0 && taken[0] <= (last + (touching ? 1 : 0) | 0)) $eq.collections.listAdd(units[units.length - 1], carets[i]); else $eq.collections.listAdd(units, [carets[i]]);
            if (taken[1] > last) last = taken[1];
            if (i === primary) {
                primaryUnit = units.length - 1 | 0;
                primaryIndex = units[units.length - 1].length - 1 | 0;
            }
        }
        return this.atEvery(units, primaryUnit, primaryIndex, (unit: number) => {
            let left = command(units[unit]);
            return left == null ? [false, units[unit]] : [true, left];
        });
    }

    static blockLines(carets: CodeCaret[]): [number, number] {
        let first = 2147483647;
        let last = -1;
        for (const caret of $eq.collections.listWalk(carets)) {
            let taken = CodeEditorController.selectedLinesOf(caret.selection);
            if (taken[0] < first) first = taken[0];
            if (taken[1] > last) last = taken[1];
        }
        return [first, last];
    }

    caretsInOrder(primary: { v: number }) {
        let carets: CodeCaret[] = $eq.collections.listCopy(this._others);
        primary.v = 0;
        while (primary.v < carets.length && CodePosition.opLessThan(carets[primary.v].selection.start, this._selection.start)) primary.v = primary.v + 1 | 0;
        $eq.collections.listInsert(carets, primary.v, new CodeCaret(this._selection, this._desiredAdvance));
        return carets;
    }

    atEvery(units: CodeCaret[][], primaryUnit: number, primaryIndex: number, run: (value: number) => [boolean, CodeCaret[]]) {
        return this.asOneStep(() => {
            $eq.collections.listClear(this._others);
            let step = this._step!;
            let count = units.length;
            let left: CodeCaret[][] = [];
            let from: number[] = [];
            let to: number[] = [];
            for (let unit = 0; unit < count; unit = unit + 1 | 0) {
                $eq.collections.listAdd(left, units[unit]);
                $eq.collections.listAdd(from, 0);
                $eq.collections.listAdd(to, 0);
            }
            let any = false;
            let reached = false;
            let earliest = CodePosition.start;
            try {
                for (let unit = count - 1 | 0; unit >= 0; unit = unit - 1 | 0) {
                    $eq.collections.listSet(from, unit, step.length);
                    $eq.collections.listSet(to, unit, step.length);
                    let carets = units[unit];
                    if (reached && CodePosition.opLessThan(earliest, carets[carets.length - 1].selection.end)) {
                        let carried: CodeCaret[] = [];
                        let shifts: CodeShift[] = [];
                        for (const edit of $eq.collections.listWalk(step)) $eq.collections.listAdd(shifts, new CodeShift(edit));
                        for (const caret of $eq.collections.listWalk(carets)) {
                            let range = caret.selection;
                            for (const shift of $eq.collections.listWalk(shifts)) range = shift.carry(range);
                            $eq.collections.listAdd(carried, new CodeCaret(range, -1));
                        }
                        $eq.collections.listSet(left, unit, carried);
                        continue;
                    }
                    this._ahead = (unit + 1 | 0) < count ? left[unit + 1 | 0][0].selection.start : null;
                    let [made, placed] = run(unit);
                    any = any || made;
                    $eq.collections.listSet(left, unit, placed);
                    $eq.collections.listSet(to, unit, step.length);
                    for (let i = from[unit]; i < to[unit]; i = i + 1 | 0) {
                        if (reached && CodePosition.opGreaterOrEqual(step[i].range.start, earliest)) continue;
                        earliest = step[i].range.start;
                        reached = true;
                    }
                }
            } finally {
                this._ahead = null;
            }
            this.place(left, from, to, primaryUnit, primaryIndex);
            return any;
        });
    }

    place(left: CodeCaret[][], from: number[], to: number[], primaryUnit: number, primaryIndex: number) {
        let step = this._step!;
        let placed: CodeCaret[] = [];
        let primary = CodeCaret.$zero();
        let shifted = -1;
        let lines = 0;
        let columns = 0;
        for (let unit = 0; unit < left.length; unit = unit + 1 | 0) {
            let carets = left[unit];
            for (let i = 0; i < carets.length; i = i + 1 | 0) {
                let anchor = carets[i].selection.anchor;
                let focus = carets[i].selection.focus;
                let caret = $eq.withPatch(carets[i], { selection: new CodeRange(new CodePosition(anchor.line + lines | 0, anchor.column + (anchor.line === shifted ? columns : 0) | 0), new CodePosition(focus.line + lines | 0, focus.column + (focus.line === shifted ? columns : 0) | 0)) });
                if (unit === primaryUnit && i === (primaryIndex < carets.length ? primaryIndex : 0)) primary = caret; else $eq.collections.listAdd(placed, caret);
            }
            if ((unit + 1 | 0) === left.length) break;
            let probe = left[unit + 1 | 0][0].selection.start;
            let image = probe;
            for (let i = from[unit]; i < to[unit]; i = i + 1 | 0) image = step[i].carry(new CodeRange(image)).start;
            columns = (image.column - probe.column | 0) + (image.line === shifted ? columns : 0) | 0;
            lines = lines + (image.line - probe.line | 0) | 0;
            shifted = probe.line;
        }
        this._selection = this.onElementEdges(primary.selection);
        this._desiredAdvance = primary.advance;
        $eq.collections.listClear(this._others);
        for (const caret of $eq.collections.listWalk(placed)) $eq.collections.listAdd(this._others, $eq.withPatch(caret, { selection: this.onElementEdges(caret.selection) }));
        this.merge();
    }

    raise(change: CodeChange, moved: boolean = true) {
        $eq.collections.listAdd(this._unheard, change);
        this._unheardMoved = this._unheardMoved || moved;
        if (this._raising) return;
        this._raising = true;
        try {
            for (let i = 0; i < this._unheard.length; i = i + 1 | 0) this.changed?.(this._unheard[i]);
        } finally {
            $eq.collections.listClear(this._unheard);
            this._raising = false;
        }
        if (!this._unheardMoved) return;
        this._unheardMoved = false;
        this.selectionChanged?.(this._selection);
    }

    heard(made: CodeEdit[], before: CodeRange) {
        let heard: CodeEdit[] = [];
        for (const edit of $eq.collections.sequenceWalk(made)) $eq.collections.listAdd(heard, $eq.withPatch(edit, { selectionBefore: before, selectionAfter: this._selection }));
        return heard;
    }

    insert(text: string) {
        return this.atEveryCaret(() => this.edit(this._selection, text, false));
    }

    type(c: string) {
        return this.atEveryCaret(() => this.typeAtCaret(c));
    }

    typeAtCaret(c: string) {
        if (this.readOnly) return false;
        let language = this.languageAtCaret;
        let rules = this.rulesAtCaret;
        if (!this._selection.isEmpty) {
            for (const [open, close] of $eq.collections.sequenceWalk(rules.brackets)) {
                if (c !== open) continue;
                let text = this._document.textIn(this._selection);
                return this.edit(this._selection, open + text + close, true);
            }
            for (const quote of $eq.collections.sequenceWalk(rules.quotes)) {
                if (c !== quote) continue;
                let text = this._document.textIn(this._selection);
                return this.edit(this._selection, quote + text + quote, true);
            }
        }
        let line = this._document.line(this.caret.line);
        let after = this.caret.column < line.length ? line[this.caret.column] : '\u0000';
        for (const [, close] of $eq.collections.sequenceWalk(rules.brackets)) {
            if (c === close && after === close) {
                this.select(new CodeRange($eq.withPatch(this.caret, { column: this.caret.column + 1 | 0 })), false);
                return true;
            }
        }
        for (const quote of $eq.collections.sequenceWalk(rules.quotes)) {
            if (c === quote && after === quote) {
                this.select(new CodeRange($eq.withPatch(this.caret, { column: this.caret.column + 1 | 0 })), false);
                return true;
            }
        }
        for (const [open, close] of $eq.collections.sequenceWalk(rules.brackets)) {
            if (c !== open) continue;
            if (after === '\u0000' || $eq.text.isWhiteSpace(after) || $eq.query.any(rules.brackets, (p) => p[1] === after)) {
                if (!this.edit(this._selection, `${open}${close}`, true)) return false;
                this.select(new CodeRange($eq.withPatch(this.caret, { column: this.caret.column - 1 | 0 })), false);
                return true;
            }
        }
        for (const quote of $eq.collections.sequenceWalk(rules.quotes)) {
            if (c !== quote) continue;
            let before = this.caret.column > 0 ? line[this.caret.column - 1 | 0] : '\u0000';
            if (CodeDocument.isWordChar(before) || CodeDocument.isWordChar(after)) break;
            if (after === '\u0000' || $eq.text.isWhiteSpace(after)) {
                if (!this.edit(this._selection, `${quote}${quote}`, true)) return false;
                this.select(new CodeRange($eq.withPatch(this.caret, { column: this.caret.column - 1 | 0 })), false);
                return true;
            }
        }
        if (this._selection.isEmpty && !CodeDocument.isWordChar(c)) {
            let head = line.slice(0, this.caret.column);
            let indent = head.length - $eq.text.trimStart(head).length | 0;
            if (indent > 0 && (CodeEditorController.closes(language, head.slice(indent), c) || CodeEditorController.closes(this.highlighter.language, head.slice(indent), c))) {
                let off = CodeEditorController.stepOff(head, rules);
                return this.edit(new CodeRange(new CodePosition(this.caret.line, 0), this.caret), head.slice(off) + c, true);
            }
        }
        return this.edit(this._selection, String(c), true);
    }

    static closes(language: any, head: string, c: string) {
        return !language.closesBlock(head) && language.closesBlock(head + c);
    }

    insertNewLine() {
        return this.atEveryCaret($eq.delegates.bound(this, this.newLineAtCaret));
    }

    newLineAtCaret() {
        if (this.readOnly) return false;
        let language = this.highlighter.languageOf(this._document, this.caret.line);
        let line = this._document.line(this.caret.line);
        let indent = this._document.indentOf(this.caret.line);
        let step = CodeEditorController.indentStep(language.rules);
        let before = line.slice(0, Math.min(this.caret.column, line.length));
        let afterCaret = this.caret.column < line.length ? $eq.text.trimStart(line.slice(this.caret.column)) : '';
        let mark = language.continues(before);
        if (mark == null) {
            if (this._selection.isEmpty && afterCaret.length === 0) return this.edit(new CodeRange(new CodePosition(this.caret.line, indent.length), this.caret), '', false);
            mark = language.continues(line) ?? '';
        }
        let opens = language.opensBlock(before);
        if (opens && language.closesBlock(afterCaret)) {
            if (!this.edit(this._selection, `\n${indent}${step}\n${indent}`, false)) return false;
            this.select(new CodeRange(new CodePosition(this.caret.line - 1 | 0, indent.length + step.length | 0)), false);
            return true;
        }
        let back = afterCaret.length === 0 && this._selection.isEmpty ? this.indentLeft(language, this.caret.line) : 0;
        let next = indent.slice(back) + (opens ? step : '');
        if (language.endsBlock(before)) next = next.slice(CodeEditorController.stepOff(next, language.rules));
        return back === 0 ? this.edit(this._selection, '\n' + next + mark, false) : this.edit(new CodeRange(new CodePosition(this.caret.line, 0), this.caret), before.slice(back) + '\n' + next + mark, false);
    }

    indentLeft(language: any, line: number) {
        const cellsOf = (at: number) => {
            return CodeLineCells.widthOf(this._document.indentOf(at), step);
        };
        let text = this._document.line(line);
        let indent = this._document.indentOf(line).length;
        if (indent === 0 || indent === text.length || !CodeDocument.isWordChar(text[indent]) || !language.closesBlock(text.slice(indent))) return 0;
        let above = line - 1 | 0;
        while (above >= 0 && $eq.text.trim(this._document.line(above)).length === 0) above = above - 1 | 0;
        if (above < 0 || this.highlighter.languageOf(this._document, above) !== language) return 0;
        let step = language.rules.indentWidth;
        let deep = cellsOf(above) + (language.opensBlock(this._document.line(above)) ? step : language.endsBlock(this._document.line(above)) ? -step | 0 : 0) | 0;
        return cellsOf(line) >= deep ? CodeEditorController.stepOff(text, language.rules) : 0;
    }

    static indentStep(rules: CodeLanguageRules) {
        return rules.insertSpaces ? ' '.repeat(rules.indentWidth) : '\t';
    }

    deleteBackward(motion: $CodeMotionValue = 'character') {
        return this.atEveryCaret(() => this.deleteBackwardAtCaret(motion));
    }

    deleteBackwardAtCaret(motion: $CodeMotionValue) {
        if (this.readOnly) return false;
        if (!this._selection.isEmpty) return this.edit(this._selection, '', false);
        if (motion === 'word') {
            let start = this.moveTo(this.caret, 'word', 'backward');
            return this.edit(new CodeRange(start, this.caret), '', false);
        }
        if (motion === 'lineBoundary' && this.caret.column > 0) return this.edit(new CodeRange($eq.withPatch(this.caret, { column: 0 }), this.caret), '', false);
        let rules = this.rulesAtCaret;
        let line = this._document.line(this.caret.line);
        let indent = this._document.indentOf(this.caret.line).length;
        if (this.caret.column > 0 && this.caret.column <= indent && rules.insertSpaces) {
            let width = rules.indentWidth;
            let cells = this.cellsOf(this.caret.line).withoutHints;
            let cell = cells.cellOf(this.caret.column);
            let stop = $eq.num.intRem(cell, width) === 0 ? cell - width | 0 : cell - $eq.num.intRem(cell, width) | 0;
            return this.edit(new CodeRange($eq.withPatch(this.caret, { column: cells.columnAt(Math.fround(stop)) }), this.caret), '', false);
        }
        if (this.caret.column > 0 && this.caret.column < line.length) {
            let before = line[this.caret.column - 1 | 0];
            let after = line[this.caret.column];
            let paired = $eq.query.any(rules.brackets, (p) => p[0] === before && p[1] === after) || rules.quotes.includes(before) && before === after;
            if (paired) {
                return this.edit(new CodeRange($eq.withPatch(this.caret, { column: this.caret.column - 1 | 0 }), $eq.withPatch(this.caret, { column: this.caret.column + 1 | 0 })), '', false);
            }
        }
        let previous = this.before(this.caret);
        return !$eq.equals(previous, this.caret) && this.edit(new CodeRange(previous, this.caret), '', false);
    }

    deleteForward(motion: $CodeMotionValue = 'character') {
        return this.atEveryCaret(() => this.deleteForwardAtCaret(motion));
    }

    deleteForwardAtCaret(motion: $CodeMotionValue) {
        if (this.readOnly) return false;
        if (!this._selection.isEmpty) return this.edit(this._selection, '', false);
        let to = motion === 'word' ? this.moveTo(this.caret, 'word', 'forward') : this.after(this.caret);
        let ahead: any; 
        if ((ahead = this._ahead) != null && CodePosition.opGreaterThan(to, ahead)) to = CodePosition.opLessThan(ahead, this.caret) ? this.caret : ahead;
        return !$eq.equals(to, this.caret) && this.edit(new CodeRange(this.caret, to), '', false);
    }

    indent() {
        if (this.readOnly) return false;
        if (!this._selection.isEmpty) return this.shiftLines(true);
        for (const other of $eq.collections.listWalk(this._others)) if (!other.selection.isEmpty) return this.shiftLines(true);
        return this.atEveryCaret($eq.delegates.bound(this, this.indentAtCaret));
    }

    indentAtCaret() {
        let rules = this.rulesAtCaret;
        if (!rules.insertSpaces) return this.edit(this._selection, '\t', false);
        let width = rules.indentWidth;
        let cell = this.cellsOf(this.caret.line).withoutHints.cellOf(this.caret.column);
        return this.edit(this._selection, ' '.repeat(width - $eq.num.intRem(cell, width) | 0), false);
    }

    outdent() {
        return !this.readOnly && this.shiftLines(false);
    }

    shiftLines(add: boolean) {
        this.atEveryBlock(CodeEditorController.selectedLinesOf, false, (carets) => this.shiftBlock(carets, add));
        return true;
    }

    shiftBlock(carets: CodeCaret[], add: boolean) {
        let [first, last] = CodeEditorController.blockLines(carets);
        let rules = this.highlighter.languageOf(this._document, first).rules;
        let step = CodeEditorController.indentStep(rules);
        let changes: number[] = [];
        let changed = false;
        for (let line = first; line <= last; line = line + 1 | 0) {
            let text = this._document.line(line);
            let change = add ? text.length === 0 ? 0 : step.length : CodeEditorController.stepOff(text, rules);
            $eq.collections.listAdd(changes, change);
            changed = changed || change > 0;
        }
        if (!changed) return null;
        for (let line = last; line >= first; line = line - 1 | 0) {
            let change = changes[line - first | 0];
            if (change === 0) continue;
            let start = new CodePosition(line, 0);
            if (add) this.edit(new CodeRange(start), step, false); else this.edit(new CodeRange(start, new CodePosition(line, change)), '', false);
        }
        let left: CodeCaret[] = [];
        for (const caret of $eq.collections.listWalk(carets)) {
            $eq.collections.listAdd(left, $eq.withPatch(caret, { selection: new CodeRange(CodeEditorController.shiftedBy(caret.selection.anchor, first, last, changes, add), CodeEditorController.shiftedBy(caret.selection.focus, first, last, changes, add)) }));
        }
        return left;
    }

    static shiftedBy(position: CodePosition, first: number, last: number, changes: number[], add: boolean) {
        if (position.line < first || position.line > last) return position;
        let change = changes[position.line - first | 0];
        return new CodePosition(position.line, add ? CodeEditorController.shifted(position.column, 0, 0, change) : CodeEditorController.shifted(position.column, 0, change, 0));
    }

    static shifted(column: number, at: number, removed: number, inserted: number) {
        return column <= at ? column : column < (at + removed | 0) ? at : (column - removed | 0) + inserted | 0;
    }

    static stepOff(text: string, rules: CodeLanguageRules) {
        if (text.length > 0 && text[0] === '\t') return 1;
        let off = 0;
        while (off < text.length && off < rules.indentWidth && text[off] === ' ') off = off + 1 | 0;
        return off;
    }

    toggleLineComment() {
        if (!this.canExecute('toggleLineComment')) return false;
        this.atEveryBlock(CodeEditorController.selectedLinesOf, false, $eq.delegates.bound(this, this.commentLines));
        return true;
    }

    static hasComment(rules: CodeLanguageRules) {
        return !(rules.lineComment == null) || !(rules.blockComment == null);
    }

    commentLines(carets: CodeCaret[]) {
        let [first, last] = CodeEditorController.blockLines(carets);
        let rules = this.highlighter.languageOf(this._document, first).rules;
        let page = this.rules;
        let around: any; 
        if (page.lineComment == null && (around = page.blockComment) != null && this.isWrapped(first, last, around[0], around[1])) rules = page;
        let marker: any; 
        if ((marker = rules.lineComment) != null) return this.commentBlock(carets, marker);
        let marks: any; 
        return (marks = rules.blockComment) != null ? this.wrapInComment(carets, first, last, marks[0], marks[1]) : null;
    }

    isWrapped(first: number, last: number, open: string, close: string) {
        let head = $eq.text.trim(this._document.line(first));
        return $eq.text.startsWith(head, open, 'ordinal') && $eq.text.endsWith($eq.text.trimEnd(this._document.line(last)), close, 'ordinal') && (first !== last || head.length >= (open.length + close.length | 0));
    }

    wrapInComment(carets: CodeCaret[], first: number, last: number, open: string, close: string) {
        const moved = (position: CodePosition): CodePosition => {
            let column = position.column;
            if (position.line === last && wrapped) column = CodeEditorController.shifted(column, end.column - closing | 0, closing, 0);
            if (position.line !== first) return $eq.withPatch(position, { column: column });
            if (!wrapped) return $eq.withPatch(position, { column: column < start.column ? column : column + opening | 0 });
            return $eq.withPatch(position, { column: CodeEditorController.shifted(column, start.column, opening, 0) });
        };
        let start = new CodePosition(first, this._document.indentOf(first).length);
        let end = new CodePosition(last, $eq.text.trimEnd(this._document.line(last)).length);
        if (CodePosition.opLessThan(end, start)) end = start;
        let head = this._document.line(first).slice(start.column);
        let tail = this._document.line(last).slice(0, end.column);
        let room = first === last ? end.column - start.column | 0 : 2147483647;
        let wrapped = this.isWrapped(first, last, open, close);
        let opening = open.length + 1 | 0;
        let closing = close.length + 1 | 0;
        if (wrapped) {
            if (head.length <= open.length || head[open.length] !== ' ') opening = opening - 1 | 0;
            if (room < (opening + closing | 0) || tail.length <= close.length || (($0) => $0[-(close.length + 1 | 0) + $0.length])(tail) !== ' ') closing = closing - 1 | 0;
            this.edit(new CodeRange($eq.withPatch(end, { column: end.column - closing | 0 }), end), '', false);
            this.edit(new CodeRange(start, $eq.withPatch(start, { column: start.column + opening | 0 })), '', false);
        } else {
            this.edit(new CodeRange(end), ' ' + close, false);
            this.edit(new CodeRange(start), open + ' ', false);
        }
        let left: CodeCaret[] = [];
        for (const caret of $eq.collections.listWalk(carets)) $eq.collections.listAdd(left, $eq.withPatch(caret, { selection: new CodeRange(moved(caret.selection.anchor), moved(caret.selection.focus)) }));
        return left;
    }

    commentBlock(carets: CodeCaret[], marker: string) {
        let [first, last] = CodeEditorController.blockLines(carets);
        let allCommented = true;
        for (let line = first; line <= last; line = line + 1 | 0) {
            let text = $eq.text.trimStart(this._document.line(line));
            if (text.length === 0) continue;
            if (!$eq.text.startsWith(text, marker, 'ordinal')) {
                allCommented = false;
                break;
            }
        }
        let ats: number[] = [];
        let removals: number[] = [];
        let insertions: number[] = [];
        for (let line = first; line <= last; line = line + 1 | 0) {
            let text = this._document.line(line);
            if (allCommented) {
                let at = $eq.text.indexOf(text, marker, 'ordinal');
                if (at < 0) {
                    $eq.collections.listAdd(ats, 0);
                    $eq.collections.listAdd(removals, 0);
                    $eq.collections.listAdd(insertions, 0);
                    continue;
                }
                let after = at + marker.length | 0;
                if (after < text.length && text[after] === ' ') after = after + 1 | 0;
                $eq.collections.listAdd(ats, at);
                $eq.collections.listAdd(removals, after - at | 0);
                $eq.collections.listAdd(insertions, 0);
            } else {
                $eq.collections.listAdd(ats, text.length === 0 ? 0 : this._document.indentOf(line).length);
                $eq.collections.listAdd(removals, 0);
                $eq.collections.listAdd(insertions, marker.length + 1 | 0);
            }
        }
        let changed = false;
        for (let line = last; line >= first; line = line - 1 | 0) {
            let index = line - first | 0;
            if (removals[index] === 0 && insertions[index] === 0) continue;
            changed = true;
            let at = new CodePosition(line, ats[index]);
            this.edit(new CodeRange(at, $eq.withPatch(at, { column: ats[index] + removals[index] | 0 })), insertions[index] > 0 ? marker + ' ' : '', false);
        }
        if (!changed) return null;
        let left: CodeCaret[] = [];
        for (const caret of $eq.collections.listWalk(carets)) {
            $eq.collections.listAdd(left, $eq.withPatch(caret, { selection: new CodeRange(CodeEditorController.commented(caret.selection.anchor, first, last, ats, removals, insertions), CodeEditorController.commented(caret.selection.focus, first, last, ats, removals, insertions)) }));
        }
        return left;
    }

    static commented(position: CodePosition, first: number, last: number, ats: number[], removals: number[], insertions: number[]) {
        if (position.line < first || position.line > last) return position;
        let index = position.line - first | 0;
        return new CodePosition(position.line, CodeEditorController.shifted(position.column, ats[index], removals[index], insertions[index]));
    }

    move(motion: $CodeMotionValue, direction: $CodeDirectionValue, extend: boolean = false, pageLines: number = 20) {
        return this.atEveryCaret(() => {
            this.moveCaret(motion, direction, extend, pageLines);
            return true;
        });
    }

    moveCaret(motion: $CodeMotionValue, direction: $CodeDirectionValue, extend: boolean, pageLines: number) {
        if (!extend && !this._selection.isEmpty && motion === 'character') {
            this.select(new CodeRange(direction === 'forward' ? this._selection.end : this._selection.start), false);
            return;
        }
        let target = this.moveTo(this.caret, motion, direction, pageLines);
        this.select(extend ? $eq.withPatch(this._selection, { focus: target }) : new CodeRange(target), (motion === 'line' || motion === 'page'));
    }

    moveTo(from: CodePosition, motion: $CodeMotionValue, direction: $CodeDirectionValue, pageLines: number = 20) {
        let forward = direction === 'forward';
        switch (motion) {
            case 'character':
                this._desiredAdvance = -1;
                return forward ? this.after(from) : this.before(from);
            case 'word':
                this._desiredAdvance = -1;
                return this.wordStep(from, forward);
            case 'line':
                {
                    if (this._desiredAdvance < 0) this._desiredAdvance = this.advanceOf(from.line, from.column);
                    let line = this.visibleLineFrom(from.line, forward ? 1 : -1);
                    return new CodePosition(line, this.columnAtAdvance(line, this._desiredAdvance));
                }
            case 'page':
                {
                    if (this._desiredAdvance < 0) this._desiredAdvance = this.advanceOf(from.line, from.column);
                    let line = this.visibleLineFrom(from.line, forward ? pageLines : -pageLines | 0);
                    return new CodePosition(line, this.columnAtAdvance(line, this._desiredAdvance));
                }
            case 'lineBoundary':
                this._desiredAdvance = -1;
                return forward ? this._document.lineEnd(from) : this._document.lineStart(from);
            default:
                this._desiredAdvance = -1;
                return forward ? this._document.end : CodePosition.start;
        }
    }

    visibleLineFrom(line: number, steps: number) {
        let last = this._document.lineCount - 1 | 0;
        let rows: any; 
        if (!((rows = this.grid.rows) != null)) return $eq.num.clamp(line + steps | 0, 0, last, 'int32');
        let direction = steps < 0 ? -1 : 1;
        let here = line;
        let left = $eq.num.abs(steps, 32);
        for (let next = line + direction | 0; left > 0 && next >= 0 && next <= last; next = next + direction | 0) {
            if (!rows.isVisible(next)) continue;
            here = next;
            left = left - 1 | 0;
        }
        return here;
    }

    wordStep(from: CodePosition, forward: boolean) {
        let here = this._document.clamp(from);
        let line = this._document.line(here.line);
        let cells = this.cellsOf(here.line);
        if (forward) {
            if (here.column >= line.length) return this.after(here);
            let i = here.column;
            if (CodeDocument.isWordChar(line[i])) while (i < line.length && CodeDocument.isWordChar(line[i])) i = cells.next(i); else if (!$eq.text.isWhiteSpace(line[i])) while (i < line.length && !CodeDocument.isWordChar(line[i]) && !$eq.text.isWhiteSpace(line[i])) i = cells.next(i);
            while (i < line.length && $eq.text.isWhiteSpace(line[i])) i = cells.next(i);
            return $eq.withPatch(here, { column: i });
        }
        if (here.column === 0) return this.before(here);
        let back = here.column;
        while (back > 0 && $eq.text.isWhiteSpace(line[cells.previous(back)])) back = cells.previous(back);
        if (back > 0 && CodeDocument.isWordChar(line[cells.previous(back)])) while (back > 0 && CodeDocument.isWordChar(line[cells.previous(back)])) back = cells.previous(back); else while (back > 0 && !CodeDocument.isWordChar(line[cells.previous(back)]) && !$eq.text.isWhiteSpace(line[cells.previous(back)])) back = cells.previous(back);
        return $eq.withPatch(here, { column: back });
    }

    selectAll() {
        return this.selection = new CodeRange(CodePosition.start, this._document.end);
    }

    selectWord(at: CodePosition) {
        return this.selection = this.wordRange(at);
    }

    wordRange(at: CodePosition) {
        let word = this._document.wordAt(at);
        if (word.isEmpty) return word;
        let cells = this.cellsOf(word.start.line);
        return new CodeRange($eq.withPatch(word.start, { column: cells.elementAt(cells.indexOf(word.start.column)).start }), $eq.withPatch(word.end, { column: cells.next(word.end.column - 1 | 0) }));
    }

    selectLine(line: number) {
        let last = $eq.num.clamp(line, 0, this._document.lineCount - 1 | 0, 'int32');
        this.selection = new CodeRange(new CodePosition(last, 0), (last + 1 | 0) < this._document.lineCount ? new CodePosition(last + 1 | 0, 0) : new CodePosition(last, this._document.line(last).length));
    }

    copyText() {
        if (this._others.length > 0) return this.copyEvery();
        this._copied = null;
        if (!this._selection.isEmpty) {
            this._wholeLineCopy = null;
            return this._document.textIn(this._selection);
        }
        let line = this._document.line(this.caret.line) + '\n';
        this._wholeLineCopy = line;
        return line;
    }

    copyEvery() {
        let carets = this.caretsInOrder({ v: undefined! as any });
        let lines = true;
        for (const caret of $eq.collections.listWalk(carets)) if (!caret.selection.isEmpty) lines = false;
        let pieces: string[] = [];
        for (const caret of $eq.collections.listWalk(carets)) $eq.collections.listAdd(pieces, lines ? this._document.line(caret.selection.focus.line) : this._document.textIn(caret.selection));
        let text = lines ? $eq.text.join('\n', pieces) + '\n' : $eq.text.join('\n', pieces);
        this._copied = pieces;
        this._copiedText = text;
        this._wholeLineCopy = lines ? text : null;
        return text;
    }

    cut() {
        if (this.goTo.isOpen) return '';
        let text = this.copyText();
        this.atEveryCaret(() => {
            if (this._selection.isEmpty) this.selectLine(this.caret.line);
            return this.edit(this._selection, '', false);
        });
        return text;
    }

    async pasteFromAsync(clipboard: any) {
        let pasted: any; 
        if ((($0) => !((($0 != null && $0.length > 0) && (pasted = $0, true))))(await clipboard.readAsync())) return;
        this.paste(pasted);
        this.pasted?.();
    }

    paste(text: string) {
        if (this.goTo.isOpen) {
            this.goTo.type(text);
            return true;
        }
        text = this.admitted(text);
        if (this.readOnly || text.length === 0) return false;
        this.tabMovesFocus = false;
        this.endComposition();
        if (this._others.length > 0) return this.pasteEvery(text);
        let normalized = CodeDocument.fromText(text).text;
        let line: any; 
        if (this._selection.isEmpty && (line = this._wholeLineCopy) != null && normalized === line) {
            let caret = this.caret;
            let lineStart = new CodePosition(caret.line, 0);
            if (!this.apply(new CodeRange(lineStart), normalized)) return false;
            this.selection = new CodeRange(new CodePosition(caret.line + 1 | 0, caret.column));
            return true;
        }
        return this.insert(text);
    }

    pasteEvery(text: string) {
        let primary: any; 
        let carets = this.caretsInOrder({ get v() { return primary; }, set v($v) { primary = $v; } });
        let normalized = CodeDocument.fromText(text).text;
        let pieces: string[] | null = null;
        let copied: any; 
        if ((copied = this._copied) != null && normalized === this._copiedText && copied.length === carets.length) pieces = copied; else {
            let body = normalized.endsWith('\n') ? normalized.slice(0, -1) : normalized;
            let lines = CodeDocument.fromText(body).lines;
            if ($eq.collections.count(lines) === carets.length) {
                pieces = [];
                for (const line of $eq.collections.sequenceWalk(lines)) $eq.collections.listAdd(pieces, line);
            }
        }
        let whole: any; 
        if (!(pieces == null) && (whole = this._wholeLineCopy) != null && normalized === whole) {
            let piece: any = $eq.collections.dictionary<CodeRange, string>(null, true);
            for (let i = 0; i < carets.length; i = i + 1 | 0) $eq.mapSet(piece, carets[i].selection, pieces[i]);
            return this.atEveryBlock(CodeEditorController.selectedLinesOf, false, (block) => {
                let first = CodeEditorController.blockLines(block)[0];
                let text = $eq.text.stringBuilder();
                for (const caret of $eq.collections.listWalk(block)) text.append($eq.mapGet(piece, caret.selection)).append('\n');
                this.edit(new CodeRange(new CodePosition(first, 0)), text.toString(), false);
                return CodeEditorController.movedBy(block, block.length);
            });
        }
        let units: CodeCaret[][] = [];
        for (const caret of $eq.collections.listWalk(carets)) $eq.collections.listAdd(units, [caret]);
        return this.atEvery(units, primary, 0, (unit: number) => {
            this._selection = units[unit][0].selection;
            this._desiredAdvance = -1;
            let text = pieces == null ? normalized : pieces[unit];
            return [this.edit(this._selection, text, false), [new CodeCaret(this._selection, -1)]];
        });
    }

    replaceAroundEveryCaret(before: number, after: number, text: string) {
        return this.atEveryCaret(() => {
            let range = this.aroundCaret(this.caret, before, after);
            if (this._document.textIn(range) !== text) return this.edit(range, text, false);
            this.select(new CodeRange(range.end), false);
            return true;
        });
    }

    insertSnippet(snippet: CodeSnippet) {
        return this.insertCopies(snippet, (selection) => selection);
    }

    insertSnippetAround(snippet: CodeSnippet, before: number, after: number): boolean {
        return this.insertCopies(snippet, (selection) => this.aroundCaret(selection.focus, before, after));
    }

    aroundCaret(caret: CodePosition, before: number, after: number) {
        let line = this._document.line(caret.line);
        return new CodeRange($eq.withPatch(caret, { column: Math.max(0, caret.column - before | 0) }), $eq.withPatch(caret, { column: Math.min(line.length, caret.column + after | 0) }));
    }

    insertCopies(snippet: CodeSnippet, at: (value: CodeRange) => CodeRange): boolean {
        if (this.readOnly) return false;
        let ranges: any = $eq.collections.dictionary<CodeRange, CodeRange>(null, true);
        let planned: any = $eq.collections.dictionary<CodeRange, CodeSnippetExpansion>(null, true);
        for (const caret of $eq.collections.listWalk(this.caretsInOrder({ v: undefined! as any }))) {
            let selection = caret.selection;
            let range = at(selection);
            $eq.mapSet(ranges, selection, range);
            let copy = CodeSnippetExpansion.of(snippet, (name: string) => this.snippetVariable(name, selection), this._document.indentOf(this._document.clamp(range.start).line), CodeEditorController.indentStep(this.highlighter.languageAt(this._document, range.start).rules));
            if (this.singleLine && (copy.text.includes('\n') || copy.text.includes('\r'))) return false;
            $eq.mapSet(planned, selection, copy);
        }
        this.snippet.end();
        let copies: CodeSnippetExpansion[] = [];
        let stops: CodeSnippetStop[] = [];
        let made = this.asOneStep(() => {
            this.atEveryCaret(() => {
                let range!: CodeRange; let copy!: CodeSnippetExpansion; 
                if (!(($0, $1) => ($0.has($1) ? ((range = $0.get($1)), true) : ((range = CodeRange.$zero()), false)))(ranges, this._selection) || !(($0, $1) => ($0.has($1) ? ((copy = $0.get($1)), true) : ((copy = null!), false)))(planned, this._selection)) return false;
                let start = this._document.clamp(range.start);
                $eq.collections.listAdd(copies, copy);
                let edited = this.edit(range, copy.text, false);
                this.select(new CodeRange(start), false, true);
                return edited;
            });
            $eq.collections.listReverse(copies);
            let primary: any; 
            let carets = this.caretsInOrder({ get v() { return primary; }, set v($v) { primary = $v; } });
            if (carets.length !== copies.length) return false;
            $eq.collections.addRange(stops, CodeEditorController.stopsOf(copies, carets, primary));
            this.placeSelections(stops[0].ranges);
            return true;
        });
        if (stops.length > 0 && !stops[0].final) this.snippet.start(stops);
        return made;
    }

    static stopsOf(copies: CodeSnippetExpansion[], carets: CodeCaret[], primary: number) {
        let byIndex: any = $eq.collections.dictionary<number, CodeSnippetStop>();
        for (let k = 0; k < copies.length; k = k + 1 | 0) {
            let start = carets[k].selection.start;
            for (const place of $eq.collections.sequenceWalk(copies[k].places)) {
                let stop!: CodeSnippetStop; 
                if (!(($0, $1) => ($0.has($1) ? ((stop = $0.get($1)), true) : ((stop = null!), false)))(byIndex, place.stop)) {
                    stop = new CodeSnippetStop(place.stop, place.stop === 0);
                    $eq.mapSet(byIndex, place.stop, stop);
                }
                if (stop.choices == null && !(place.choices == null)) stop.choices = place.choices;
                let range = new CodeRange(CodeSnippetPlace.at(start, place.start), CodeSnippetPlace.at(start, place.end));
                stop.add(range, place.enclosing, k === primary && !stop.hasPrimary);
            }
        }
        let order: number[] = $eq.collections.listCopy(byIndex.keys());
        $eq.collections.remove(order, 0);
        $eq.collections.listSort(order, $eq.collections.order('value', 'comparable'));
        let stops: CodeSnippetStop[] = [];
        for (const index of $eq.collections.listWalk(order)) $eq.collections.listAdd(stops, $eq.mapGet(byIndex, index));
        let final!: CodeSnippetStop; 
        if ((byIndex.has(0) ? ((final = byIndex.get(0)), true) : ((final = null!), false))) $eq.collections.listAdd(stops, final); else {
            let end = new CodeSnippetStop(0, true);
            for (let k = 0; k < copies.length; k = k + 1 | 0) end.add(new CodeRange(CodeSnippetPlace.at(carets[k].selection.start, copies[k].end)), [], k === primary);
            $eq.collections.listAdd(stops, end);
        }
        return stops;
    }

    placeSelections(ranges: CodeRange[]) {
        $eq.collections.listClear(this._others);
        for (let i = 1; i < $eq.collections.count(ranges); i = i + 1 | 0) $eq.collections.listAdd(this._others, new CodeCaret(this.onElementEdges($eq.collections.item(ranges, i)), -1));
        this.select($eq.collections.item(ranges, 0), false, true);
        this.merge();
    }

    snippetVariable(name: string, selection: CodeRange) {
        return (() => { const $s = name; if ($s === 'TM_SELECTED_TEXT') return this._document.textIn(selection); if ($s === 'TM_CURRENT_LINE') return this._document.line(selection.focus.line); if ($s === 'TM_CURRENT_WORD') return this._document.textIn(this.wordRange(selection.start)); if ($s === 'TM_LINE_INDEX') return $eq.text.plain(selection.focus.line, 'int32'); if ($s === 'TM_LINE_NUMBER') return $eq.text.plain((selection.focus.line + 1 | 0), 'int32'); return null; })();
    }

    replaceEvery(ranges: CodeRange[], text: string) {
        if (this.readOnly || $eq.collections.count(ranges) === 0) return false;
        return this.asOneStep(() => {
            this.placeSelections(ranges);
            return this.atEveryCaret(() => this.edit(this._selection, text, false));
        });
    }

    addCursor(direction: $CodeDirectionValue) {
        let carets = this.caretsInOrder({ v: undefined! as any });
        let up = direction === 'backward';
        let added: CodeCaret[] = [];
        for (const caret of $eq.collections.listWalk(carets)) {
            let from = caret.selection.focus;
            let line = this.visibleLineFrom(from.line, up ? -1 : 1);
            if (line === from.line) continue;
            let advance = caret.advance >= 0 ? caret.advance : this.advanceOf(from.line, from.column);
            $eq.collections.listAdd(added, new CodeCaret(new CodeRange(new CodePosition(line, this.columnAtAdvance(line, advance))), advance));
        }
        if (added.length === 0) return false;
        let primary = up ? added[0] : added[added.length - 1];
        $eq.collections.listClear(this._others);
        for (const caret of $eq.collections.listWalk(carets)) $eq.collections.listAdd(this._others, caret);
        for (const caret of $eq.collections.listWalk(added)) if (!$eq.equals(caret, primary)) $eq.collections.listAdd(this._others, caret);
        this.placed(primary);
        return true;
    }

    addNextOccurrence() {
        if (this._selection.isEmpty) {
            let at: any; 
            let carets = this.caretsInOrder({ get v() { return at; }, set v($v) { at = $v; } });
            let words: CodeCaret[] = [];
            for (const caret of $eq.collections.listWalk(carets)) $eq.collections.listAdd(words, caret.selection.isEmpty ? new CodeCaret(this.wordRange(caret.selection.focus), -1) : caret);
            let primary = words[at];
            if (primary.selection.isEmpty) return false;
            $eq.collections.listClear(this._others);
            for (let i = 0; i < words.length; i = i + 1 | 0) if (i !== at) $eq.collections.listAdd(this._others, words[i]);
            this.placed(primary);
            this._occurrence = this._document.textIn(primary.selection);
            return true;
        }
        let needle = this._document.textIn(this._selection);
        let whole = this._occurrence === needle;
        let matches = this.findAll(new CodeSearch(needle, true, whole));
        let taken: Set<CodeRange> = $eq.collections.hashSet<CodeRange>(true);
        for (const selection of $eq.collections.sequenceWalk(this.selections)) $eq.collections.setAdd(taken, new CodeRange(selection.start, selection.end));
        let next: CodeRange | null = null;
        for (const match of $eq.collections.sequenceWalk(matches)) {
            if (CodePosition.opLessThan(match.start, this._selection.end) || taken.has(match)) continue;
            next = match;
            break;
        }
        if (next == null) {
            for (const match of $eq.collections.sequenceWalk(matches)) {
                if (taken.has(match)) continue;
                next = match;
                break;
            }
        }
        let found: any; 
        if (!((found = next) != null)) return true;
        $eq.collections.listAdd(this._others, new CodeCaret(this._selection, this._desiredAdvance));
        this.placed(new CodeCaret(found, -1));
        this._occurrence = whole ? needle : null;
        return true;
    }

    selectAllOccurrences() {
        let target = this._selection.isEmpty ? this.wordRange(this.caret) : new CodeRange(this._selection.start, this._selection.end);
        if (target.isEmpty) return false;
        let needle = this._document.textIn(target);
        let whole = this._selection.isEmpty || this._occurrence === needle;
        let matches = this.findAll(new CodeSearch(needle, true, whole));
        if ($eq.collections.count(matches) === 0) return false;
        let primary = 0;
        for (let i = 0; i < $eq.collections.count(matches); i = i + 1 | 0) {
            if (!$eq.equals($eq.collections.item(matches, i), target)) continue;
            primary = i;
            break;
        }
        this.selectEach(matches, primary);
        this._occurrence = whole ? needle : null;
        return true;
    }

    selectEach(ranges: CodeRange[], primary: number) {
        $eq.collections.listClear(this._others);
        for (let i = 0; i < $eq.collections.count(ranges); i = i + 1 | 0) if (i !== primary) $eq.collections.listAdd(this._others, new CodeCaret($eq.collections.item(ranges, i), -1));
        this.placed(new CodeCaret($eq.collections.item(ranges, primary), -1));
    }

    removeSecondaryCursors() {
        if (this._others.length === 0) return false;
        $eq.collections.listClear(this._others);
        this.history.break();
        this._revealVersion = this._revealVersion + 1 | 0;
        this.selectionChanged?.(this._selection);
        return true;
    }

    placed(primary: CodeCaret) {
        this._selection = this.onElementEdges(primary.selection);
        this._desiredAdvance = primary.advance;
        this.merge();
        this.history.break();
        this._revealVersion = this._revealVersion + 1 | 0;
        this.selectionChanged?.(this._selection);
    }

    toggleCaret(at: CodePosition) {
        let primary: any; 
        let carets = this.caretsInOrder({ get v() { return primary; }, set v($v) { primary = $v; } });
        if (carets.length > 1) {
            for (let i = 0; i < carets.length; i = i + 1 | 0) {
                let selection = carets[i].selection;
                if (CodePosition.opLessThan(at, selection.start) || CodePosition.opLessThan(selection.end, at)) continue;
                $eq.collections.listRemoveAt(carets, i);
                let next = i === primary ? i > 0 ? i - 1 | 0 : 0 : primary > i ? primary - 1 | 0 : primary;
                $eq.collections.listClear(this._others);
                for (let k = 0; k < carets.length; k = k + 1 | 0) if (k !== next) $eq.collections.listAdd(this._others, carets[k]);
                this.placed(carets[next]);
                return;
            }
        }
        $eq.collections.listAdd(this._others, new CodeCaret(this._selection, this._desiredAdvance));
        this.placed(new CodeCaret(new CodeRange(at), -1));
    }

    selectColumn(line: number, advance: number) {
        let start: any; 
        if (!((start = this._column) != null)) return;
        let anchorLine = start.selection.anchor.line;
        let anchor = start.advance;
        let focus = this.grid.measure == null ? $eq.math.roundSingle(advance) : advance;
        let first = Math.min(anchorLine, line);
        let last = Math.max(anchorLine, line);
        let left = Math.min(anchor, focus);
        let reached = false;
        for (let at = first; at <= last; at = at + 1 | 0) { let rows: any; if ((!((rows = this.grid.rows) != null) || rows.isVisible(at)) && this.widthOf(at) >= left) reached = true; }
        let column: CodeCaret[] = [];
        let primary = -1;
        for (let at = first; at <= last; at = at + 1 | 0) {
            let rows: any; 
            if ((rows = this.grid.rows) != null && !rows.isVisible(at)) continue;
            if (reached && this.widthOf(at) < left) continue;
            if (at === line) primary = column.length;
            $eq.collections.listAdd(column, new CodeCaret(new CodeRange(new CodePosition(at, this.columnAtAdvance(at, anchor)), new CodePosition(at, this.columnAtAdvance(at, focus))), focus));
        }
        if (column.length === 0) return;
        if (primary < 0) primary = line >= anchorLine ? column.length - 1 | 0 : 0;
        $eq.collections.listClear(this._others);
        for (let i = 0; i < column.length; i = i + 1 | 0) if (i !== primary) $eq.collections.listAdd(this._others, column[i]);
        this.placed(column[primary]);
    }

    selectedLines(): [number, number] {
        return CodeEditorController.selectedLinesOf(this._selection);
    }

    static selectedLinesOf(range: CodeRange): [number, number] {
        let first = range.start.line;
        let last = range.end.line;
        if (last > first && range.end.column === 0) last = last - 1 | 0;
        return [first, last];
    }

    wholeLines(first: number, last: number) {
        return new CodeRange(new CodePosition(first, 0), new CodePosition(last, this._document.line(last).length));
    }

    linesOf(first: number, last: number) {
        let lines: string[] = [];
        for (let line = first; line <= last; line = line + 1 | 0) $eq.collections.listAdd(lines, this._document.line(line));
        return lines;
    }

    selectionMovedBy(lines: number) {
        return new CodeRange($eq.withPatch(this._selection.anchor, { line: this._selection.anchor.line + lines | 0 }), $eq.withPatch(this._selection.focus, { line: this._selection.focus.line + lines | 0 }));
    }

    moveLines(direction: $CodeDirectionValue) {
        if (this.readOnly) return false;
        this.endComposition();
        let up = direction === 'backward';
        return this.atEveryBlock(CodeEditorController.selectedLinesOf, true, (carets) => this.moveBlock(carets, up));
    }

    moveBlock(carets: CodeCaret[], up: boolean) {
        let [first, last] = CodeEditorController.blockLines(carets);
        if (up ? first === 0 : carets[carets.length - 1].selection.end.line === (this._document.lineCount - 1 | 0)) return null;
        if (up) {
            let passed = this._document.line(first - 1 | 0);
            let atEnd = (last + 1 | 0) === this._document.lineCount;
            let at = atEnd ? new CodePosition(last, this._document.line(last).length) : new CodePosition(last + 1 | 0, 0);
            let written = atEnd ? '\n' + passed : passed + '\n';
            this.edit(new CodeRange(at), written, false);
            this.edit(new CodeRange(new CodePosition(first - 1 | 0, 0), new CodePosition(first, 0)), '', false);
        } else {
            let below = this._document.line(last + 1 | 0);
            let taken = (last + 2 | 0) === this._document.lineCount ? new CodeRange(new CodePosition(last, this._document.line(last).length), new CodePosition(last + 1 | 0, below.length)) : new CodeRange(new CodePosition(last + 1 | 0, 0), new CodePosition(last + 2 | 0, 0));
            this.edit(taken, '', false);
            this.edit(new CodeRange(new CodePosition(first, 0)), below + '\n', false);
        }
        return CodeEditorController.movedBy(carets, up ? -1 : 1);
    }

    static movedBy(carets: CodeCaret[], lines: number) {
        let moved: CodeCaret[] = [];
        for (const caret of $eq.collections.listWalk(carets)) {
            let selection = caret.selection;
            $eq.collections.listAdd(moved, $eq.withPatch(caret, { selection: new CodeRange($eq.withPatch(selection.anchor, { line: selection.anchor.line + lines | 0 }), $eq.withPatch(selection.focus, { line: selection.focus.line + lines | 0 })) }));
        }
        return moved;
    }

    copyLines(direction: $CodeDirectionValue) {
        if (this.readOnly) return false;
        this.endComposition();
        let up = direction === 'backward';
        return this.atEveryBlock(CodeEditorController.selectedLinesOf, false, (carets) => {
            let [first, last] = CodeEditorController.blockLines(carets);
            let block = $eq.text.join('\n', this.linesOf(first, last));
            if (up) {
                this.edit(new CodeRange(new CodePosition(first, 0)), block + '\n', false);
                return carets;
            }
            this.edit(new CodeRange(new CodePosition(last, this._document.line(last).length)), '\n' + block, false);
            return CodeEditorController.movedBy(carets, (last - first | 0) + 1 | 0);
        });
    }

    deleteLines() {
        if (this.readOnly) return false;
        this.endComposition();
        return this.atEveryBlock(CodeEditorController.selectedLinesOf, false, (carets) => {
            let [first, last] = CodeEditorController.blockLines(carets);
            let column = carets[0].selection.focus.column;
            let left = null;
            if (last < (this._document.lineCount - 1 | 0)) {
                let next = this._document.line(last + 1 | 0);
                if (!this.edit(new CodeRange(new CodePosition(first, 0), new CodePosition(last + 1 | 0, 0)), '', false)) return null;
                left = new CodeRange(new CodePosition(first, Math.min(column, next.length)));
            } else if (first > 0) {
                let before = this._document.line(first - 1 | 0);
                if (!this.edit(new CodeRange(new CodePosition(first - 1 | 0, before.length), new CodePosition(last, this._document.line(last).length)), '', false)) return null;
                left = new CodeRange(new CodePosition(first - 1 | 0, Math.min(column, before.length)));
            } else {
                if (!this.edit(this.wholeLines(first, last), '', false)) return null;
                left = new CodeRange(CodePosition.start);
            }
            return [new CodeCaret(left, -1)];
        });
    }

    joinLines() {
        if (this.readOnly) return false;
        this.endComposition();
        return this.atEveryBlock(CodeEditorController.joinedLinesOf, false, (carets) => {
            this._selection = carets.length === 1 ? carets[0].selection : new CodeRange(carets[0].selection.start, carets[carets.length - 1].selection.end);
            return this.joinSelected() ? [new CodeCaret(this._selection, -1)] : null;
        });
    }

    static joinedLinesOf(range: CodeRange): [number, number] {
        return [range.start.line, range.end.line > range.start.line ? range.end.line : range.start.line + 1 | 0];
    }

    joinSelected() {
        let [first, last] = this.joinedLines();
        if (last === first) {
            if (first === (this._document.lineCount - 1 | 0)) return false;
            last = first + 1 | 0;
        }
        let parts = [this._document.line(first)];
        let length = parts[0].length;
        let met = 0;
        let end = -1;
        let cut = -1;
        let appended = false;
        for (let line = first + 1 | 0; line <= last; line = line + 1 | 0) {
            let text = this._document.line(line);
            let rest = $eq.text.trimStart(text, [' ', '\t']);
            if (rest.length === 0) {
                met = 0;
                continue;
            }
            let space = length > 0;
            let tail = parts[parts.length - 1 | 0];
            if (space && (($0) => ($0 === ' ' || $0 === '\t'))(tail[tail.length - 1])) {
                space = false;
                let kept = $eq.text.trimEnd(tail, [' ', '\t']);
                $eq.collections.listSet(parts, parts.length - 1 | 0, kept);
                length = length - (tail.length - kept.length | 0) | 0;
                $eq.collections.listAdd(parts, ' ');
                length = length + 1 | 0;
                if (!appended) cut = length - 1 | 0;
            }
            if (space) {
                $eq.collections.listAdd(parts, ' ');
                length = length + 1 | 0;
            }
            $eq.collections.listAdd(parts, rest);
            length = length + rest.length | 0;
            appended = true;
            met = rest.length + (space ? 1 : 0) | 0;
            if (line === this._selection.end.line) end = (length - rest.length | 0) + Math.max(0, this._selection.end.column - (text.length - rest.length | 0) | 0) | 0;
        }
        let joined = $eq.text.join('', parts);
        let after = null;
        if (this._selection.isEmpty) {
            after = new CodeRange(new CodePosition(first, joined.length - met | 0));
        } else if (this._selection.start.line === this._selection.end.line) {
            after = new CodeRange(new CodePosition(first, CodeEditorController.collapsed(this._selection.anchor.column, cut)), new CodePosition(first, CodeEditorController.collapsed(this._selection.focus.column, cut)));
        } else {
            let from = new CodePosition(first, CodeEditorController.collapsed(this._selection.start.column, cut));
            let to = new CodePosition(first, end < 0 ? joined.length : end);
            after = $eq.equals(this._selection.anchor, this._selection.start) ? new CodeRange(from, to) : new CodeRange(to, from);
        }
        return this.edit(this.wholeLines(first, last), joined, false, after);
    }

    static collapsed(column: number, cut: number) {
        return cut >= 0 && column > cut ? Math.min(column, cut + 1 | 0) : column;
    }

    sortLines(descending: boolean) {
        if (this.readOnly) return false;
        this.endComposition();
        return this.atEveryBlock(CodeEditorController.selectedLinesOf, false, (carets) => {
            let [first, last] = CodeEditorController.blockLines(carets);
            if (this.linesInOrder(first, last, descending)) return null;
            let sorted = this.linesOf(first, last);
            $eq.collections.listSortBy(sorted, (a: string, b: string) => descending ? CodeEditorController.compareLines(b, a) : CodeEditorController.compareLines(a, b), 'System.Comparison`1[System.String]');
            return this.edit(this.wholeLines(first, last), $eq.text.join('\n', sorted), false) ? carets : null;
        });
    }

    linesInOrder(first: number, last: number, descending: boolean) {
        for (let line = first; line < last; line = line + 1 | 0) {
            let order = CodeEditorController.compareLines(this._document.line(line), this._document.line(line + 1 | 0));
            if (descending ? order < 0 : order > 0) return false;
        }
        return true;
    }

    static compareLines(a: string, b: string) {
        let aside = $eq.text.compare(a, b, 'ordinalIgnoreCase');
        return aside !== 0 ? aside : $eq.text.compare(a, b, 'ordinal');
    }

    insertLine(direction: $CodeDirectionValue) {
        if (this.readOnly) return false;
        this.endComposition();
        return this.atEveryCaret(() => this.insertLineAtCaret(direction));
    }

    insertLineAtCaret(direction: $CodeDirectionValue) {
        let line = this.caret.line;
        let indent = this._document.indentOf(line);
        if (direction === 'backward') return this.edit(new CodeRange(new CodePosition(line, 0)), indent + '\n', false, new CodeRange(new CodePosition(line, indent.length)));
        let text = this._document.line(line);
        let language = this.highlighter.languageOf(this._document, line);
        let opened = indent + (language.opensBlock(text) ? CodeEditorController.indentStep(language.rules) : '');
        return this.edit(new CodeRange(new CodePosition(line, text.length)), '\n' + opened, false, new CodeRange(new CodePosition(line + 1 | 0, opened.length)));
    }

    undo() {
        if (this.readOnly) return false;
        this.endComposition();
        let selections!: CodeRange[]; let made!: CodeEdit[]; 
        if (this.history.undo(this._document, { get v() { return selections; }, set v($v) { selections = $v; } }, { get v() { return made; }, set v($v) { made = $v; } }) == null) return false;
        this.snippet.end();
        this.replay(made, selections);
        return true;
    }

    redo() {
        if (this.readOnly) return false;
        this.endComposition();
        let selections!: CodeRange[]; let made!: CodeEdit[]; 
        if (this.history.redo(this._document, { get v() { return selections; }, set v($v) { selections = $v; } }, { get v() { return made; }, set v($v) { made = $v; } }) == null) return false;
        this.snippet.end();
        this.replay(made, selections);
        return true;
    }

    replay(made: CodeEdit[], selections: CodeRange[]) {
        let before = this._selection;
        for (const edit of $eq.collections.sequenceWalk(made)) {
            this._document = this._document.replace(edit.range, edit.insertedText, { v: undefined! as any });
            this.took(edit);
        }
        this._selection = this.onElementEdges($eq.collections.item(selections, 0));
        $eq.collections.listClear(this._others);
        for (let i = 1; i < $eq.collections.count(selections); i = i + 1 | 0) $eq.collections.listAdd(this._others, new CodeCaret(this.onElementEdges($eq.collections.item(selections, i)), -1));
        this.merge();
        this._revealVersion = this._revealVersion + 1 | 0;
        this._desiredAdvance = -1;
        this.raise(new CodeChange($eq.held(this.heard(made, before), 'System.Collections.Generic.List`1[eQuantic.UI.Code.CodeEdit]')));
    }

    took(edit: CodeEdit) {
        let line = edit.range.start.line;
        let linesInserted = edit.insertedRange.end.line - line | 0;
        let linesRemoved = edit.range.end.line - line | 0;
        this.highlighter.lineChanged(this._document, line, linesInserted, linesRemoved);
        this.semanticTokens.carry(edit);
        this.inlayHints.carry(edit);
        this.pinnedScopes.carry(edit);
        this.widthsChanged(line, linesInserted, linesRemoved);
        this.diagnostics.carry(edit);
    }

    findAll(search: CodeSearch) {
        return new CodeSearchPattern(search).in(this._document);
    }

    findNext(search: CodeSearch, backward: boolean = false) {
        return this.nextOf(this.findAll(search), backward);
    }

    nextOf(matches: CodeRange[], backward: boolean = false) {
        if ($eq.collections.count(matches) === 0) return null;
        let low = 0;
        let high = $eq.collections.count(matches);
        if (backward) {
            while (low < high) {
                let middle = Math.trunc((low + high | 0) / 2);
                if (CodePosition.opLessOrEqual($eq.collections.item(matches, middle).end, this._selection.start)) low = middle + 1 | 0; else high = middle;
            }
            if (low > 0 && this.isAt($eq.collections.item(matches, low - 1 | 0))) low = low - 1 | 0;
            return low > 0 ? $eq.collections.item(matches, low - 1 | 0) : $eq.collections.item(matches, $eq.collections.count(matches) - 1 | 0);
        }
        while (low < high) {
            let middle = Math.trunc((low + high | 0) / 2);
            if (CodePosition.opLessThan($eq.collections.item(matches, middle).start, this._selection.end)) low = middle + 1 | 0; else high = middle;
        }
        if (low < $eq.collections.count(matches) && this.isAt($eq.collections.item(matches, low))) low = low + 1 | 0;
        return low < $eq.collections.count(matches) ? $eq.collections.item(matches, low) : $eq.collections.item(matches, 0);
    }

    isAt(match: CodeRange) {
        return match.isEmpty && this._selection.isEmpty && $eq.equals(match.start, this._selection.start);
    }

    rewrite(rewrites: CodeTextEdit[], everyCaret: boolean = false) {
        const written = () => {
            return this.asOneStep(() => {
                let any = false;
                if ($eq.collections.count(rewrites) > CodeEditorController.editPerMatch) any = this.edit(CodeEditorController.stretch(rewrites), this.rewritten(rewrites), false); else for (let i = $eq.collections.count(rewrites) - 1 | 0; i >= 0; i = i - 1 | 0) if (this.edit($eq.collections.item(rewrites, i).range, $eq.collections.item(rewrites, i).text, false)) any = true;
                if (!any) return false;
                $eq.collections.listClear(this._others);
                for (const other of $eq.collections.listWalk(others)) $eq.collections.listAdd(this._others, new CodeCaret(this.onElementEdges(other), -1));
                this.select(kept, false);
                this.merge();
                return true;
            });
        };
        if (this.readOnly || $eq.collections.count(rewrites) === 0) return false;
        let shifts = new CodeShifts(rewrites);
        let kept = CodeEditorController.carried(this._selection, shifts);
        let others: CodeRange[] = [];
        if (everyCaret) for (const other of $eq.collections.listWalk(this._others)) $eq.collections.listAdd(others, CodeEditorController.carried(other.selection, shifts));
        return everyCaret ? this.folding.keeping(rewrites, written) : written();
    }

    static carried(selection: CodeRange, shifts: CodeShifts) {
        let carried = shifts.carry(selection);
        return selection.isEmpty ? new CodeRange(carried.end) : carried;
    }

    lookFor(search: CodeSearch) {
        if (!this.find.isOpen) return false;
        this.find.search = search;
        return true;
    }

    static stretch(rewrites: CodeTextEdit[]) {
        return new CodeRange($eq.collections.item(rewrites, 0).range.start, $eq.collections.item(rewrites, $eq.collections.count(rewrites) - 1 | 0).range.end);
    }

    rewritten(rewrites: CodeTextEdit[]) {
        let text = $eq.text.stringBuilder();
        let from = $eq.collections.item(rewrites, 0).range.start;
        for (const rewrite of $eq.collections.sequenceWalk(rewrites)) {
            text.append(this._document.textIn(new CodeRange(from, rewrite.range.start)));
            text.append(rewrite.text);
            from = rewrite.range.end;
        }
        return text.toString();
    }

    bracketAtCaret(): [CodePosition, CodePosition] | null {
        let caret = this.caret;
        if (caret.column > 0) {
            let behind = $eq.withPatch(caret, { column: caret.column - 1 | 0 });
            let match: any; 
            if ((match = this.matchingBracket(behind)) != null) return [behind, match];
        }
        let ahead: any; 
        return (ahead = this.matchingBracket(caret)) != null ? [caret, ahead] : null;
    }

    matchingBracket(at: CodePosition) {
        let here = this._document.clamp(at);
        let line = this._document.line(here.line);
        if (here.column >= line.length) return null;
        let c = line[here.column];
        for (const [open, close] of $eq.collections.sequenceWalk(this.highlighter.languageAt(this._document, here).rules.brackets)) {
            if (c === open) return this.scanForBracket(here, open, close, true);
            if (c === close) return this.scanForBracket(here, close, open, false);
        }
        return null;
    }

    scanForBracket(from: CodePosition, same: string, other: string, forward: boolean) {
        let depth = 0;
        let line = from.line;
        let column = from.column;
        while (true) {
            let text = this._document.line(line);
            while (forward ? column < text.length : column >= 0) {
                if (column < text.length) {
                    let c = text[column];
                    if (c === same) depth = depth + 1 | 0; else if (c === other) {
                        depth = depth - 1 | 0;
                        if (depth === 0) return new CodePosition(line, column);
                    }
                }
                column = column + (forward ? 1 : -1) | 0;
            }
            line = line + (forward ? 1 : -1) | 0;
            if (line < 0 || line >= this._document.lineCount) return null;
            column = forward ? 0 : this._document.line(line).length - 1 | 0;
        }
    }

    toString(): string {
        return 'eQuantic.UI.Code.CodeEditorController';
    }
}

