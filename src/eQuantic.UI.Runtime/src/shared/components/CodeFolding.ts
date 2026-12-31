import { CodeChange } from "./CodeChange";
import { CodeCollapse } from "./CodeCollapse";
import { CodeDocument } from "./CodeDocument";
import { CodeEdit } from "./CodeEdit";
import { CodeEditorController } from "./CodeEditorController";
import { CodeFold } from "./CodeFold";
import { CodePosition } from "./CodePosition";
import { CodeRange } from "./CodeRange";
import { CodeRows } from "./CodeRows";
import { CodeShift } from "./CodeShift";
import { CodeShifts } from "./CodeShifts";
import { CodeTextEdit } from "./CodeTextEdit";
import { IndentationFoldProvider } from "./IndentationFoldProvider";
import { ProviderQuestion } from "./ProviderQuestion";
import { item as $eq$collections$item } from "../../utils/collections";
import { timeSpan as $eq$time$timeSpan, TimeSpan } from "../../utils/datetime";
import { boundDelegate as $eq$delegates$bound, combineDelegate as $eq$delegates$combine } from "../../utils/delegates";
import { equals as $eq$equals } from "../../utils/equals";
import { listCopy as $eq$collections$listCopy, getRange as $eq$collections$listGetRange, removeAt as $eq$collections$listRemoveAt, listSortBy as $eq$collections$listSortBy } from "../../utils/list";
import { listAdd as $eq$collections$listAdd, listSet as $eq$collections$listSet, listWalk as $eq$collections$listWalk, sequenceWalk as $eq$collections$sequenceWalk } from "../../utils/list-version";
import { trimEnd as $eq$text$trimEnd, trimStart as $eq$text$trimStart } from "../../utils/white-space";
import { withPatch as $eq$withPatch } from "../../utils/with-patch";

export class CodeFolding {
    constructor(editor: CodeEditorController) {
        this._editor = null!;
        this._regions = [];
        this._folded = [];
        this._rows = null;
        this._collapses = [];
        this._foldedRegions = [];
        this._carried = null;
        this._carriedFolded = [];
        this._question = null!;
        this.providers = [];
        this._enabled = true;
        this.delay = $eq$time$timeSpan.fromMilliseconds(200n);
        this.changed = null;
        this.failed = null;
        this._editor = editor;
        this._question = new ProviderQuestion((error) => this.failed?.(error));
        editor.changed = $eq$delegates$combine(editor.changed, $eq$delegates$bound(this, this.edited));
        editor.selectionChanged = $eq$delegates$combine(editor.selectionChanged, $eq$delegates$bound(this, this.selected));
    }

    _editor!: CodeEditorController;
    _regions!: CodeFold[];
    _folded!: boolean[];
    _rows!: CodeRows | null;
    _collapses!: CodeCollapse[];
    _foldedRegions!: CodeFold[];
    _carried!: CodeFold[] | null;
    _carriedFolded!: number[];
    _question!: ProviderQuestion;
    providers!: any[];
    _enabled!: boolean;
    delay!: TimeSpan;
    changed!: (() => void) | null;
    failed!: ((exception: Error) => void) | null;
    static lineEnd: number = 1048576;

    get enabled(): boolean {
        return this._enabled;
    }

    set enabled(value: boolean) {
        if (this._enabled === value) return;
        this._enabled = value;
        if (value) {
            this.check();
            return;
        }
        this._question.drop();
        this._regions = [];
        this._folded = [];
        this.apply();
    }

    get regions(): CodeFold[] {
        return this._regions;
    }

    get collapses(): CodeCollapse[] {
        return this._collapses;
    }

    get foldedRegions(): CodeFold[] {
        return this._foldedRegions;
    }

    get rows(): CodeRows | null {
        return this._rows;
    }

    regionsIn(first: number, last: number) {
        let from = this.firstAtOrAfter(first);
        let to = from;
        while (to < this._regions.length && this._regions[to].startLine <= last) to = to + 1 | 0;
        return $eq$collections$listGetRange(this._regions, from, to - from | 0);
    }

    isFolded(line: number) {
        let at = this.indexOf(line);
        return at >= 0 && this._folded[at];
    }

    isHidden(line: number) {
        return this.headerHiding(line) >= 0;
    }

    regionAt(line: number) {
        let at = this.innermost(line, null);
        return at >= 0 ? this._regions[at] : null;
    }

    check() {
        return this.ask($eq$time$timeSpan.zero);
    }

    fold(line: number) {
        return this.setInnermost(line, true);
    }

    unfold(line: number) {
        return this.setInnermost(line, false);
    }

    foldRecursively(line: number) {
        return this.setWithin(line, true);
    }

    unfoldRecursively(line: number) {
        return this.setWithin(line, false);
    }

    toggle(line: number) {
        let at = this.innermost(line, null);
        if (at < 0) return false;
        $eq$collections$listSet(this._folded, at, !this._folded[at]);
        this.folded();
        return true;
    }

    foldAll() {
        return this.setAll(true);
    }

    unfoldAll() {
        return this.setAll(false);
    }

    canFold(line: number) {
        return this.innermost(line, false) >= 0;
    }

    canUnfold(line: number) {
        return this.innermost(line, true) >= 0;
    }

    canToggle(line: number) {
        return this.innermost(line, null) >= 0;
    }

    any(folded: boolean) {
        for (const state of $eq$collections$listWalk(this._folded)) if (state === folded) return true;
        return false;
    }

    setInnermost(line: number, folded: boolean) {
        let at = this.innermost(line, !folded);
        if (at < 0) return false;
        $eq$collections$listSet(this._folded, at, folded);
        this.folded();
        return true;
    }

    setWithin(line: number, folded: boolean) {
        let at = this.innermost(line, null);
        if (at < 0) return false;
        let outer = this._regions[at];
        let changed = false;
        for (let i = at; i < this._regions.length && this._regions[i].startLine <= outer.endLine; i = i + 1 | 0) {
            if (this._regions[i].endLine > outer.endLine || this._folded[i] === folded) continue;
            $eq$collections$listSet(this._folded, i, folded);
            changed = true;
        }
        if (changed) this.folded();
        return changed;
    }

    setAll(folded: boolean) {
        let changed = false;
        for (let i = 0; i < this._folded.length; i = i + 1 | 0) {
            if (this._folded[i] === folded) continue;
            $eq$collections$listSet(this._folded, i, folded);
            changed = true;
        }
        if (changed) this.folded();
        return changed;
    }

    innermost(line: number, folded: boolean | null) {
        let found = -1;
        for (let i = 0; i < this._regions.length && this._regions[i].startLine <= line; i = i + 1 | 0) {
            if (line > this._regions[i].endLine) continue;
            let state: any; 
            if ((state = folded) != null && this._folded[i] !== state) continue;
            found = i;
        }
        return found;
    }

    static hides(region: CodeFold, lines: number[]) {
        for (const line of $eq$collections$listWalk(lines)) if (region.startLine < line && line <= region.endLine) return true;
        return false;
    }

    indexOf(line: number) {
        let at = this.firstAtOrAfter(line);
        return at < this._regions.length && this._regions[at].startLine === line ? at : -1;
    }

    firstAtOrAfter(line: number) {
        let low = 0;
        let high = this._regions.length;
        while (low < high) {
            let middle = low + Math.trunc((high - low | 0) / 2) | 0;
            if (this._regions[middle].startLine < line) low = middle + 1 | 0; else high = middle;
        }
        return low;
    }

    folded() {
        this.apply();
        let selections: CodeRange[] = $eq$collections$listCopy(this._editor.selections);
        let moved = false;
        for (let i = 0; i < selections.length; i = i + 1 | 0) {
            let anchor = this.outOfFolds(selections[i].anchor);
            let focus = this.outOfFolds(selections[i].focus);
            if ($eq$equals(anchor, selections[i].anchor) && $eq$equals(focus, selections[i].focus)) continue;
            $eq$collections$listSet(selections, i, new CodeRange(anchor, focus));
            moved = true;
        }
        if (moved) this._editor.selections = selections;
    }

    outOfFolds(position: CodePosition) {
        let header = this.headerHiding(position.line);
        return header < 0 ? position : new CodePosition(header, this._editor.document.line(header).length);
    }

    headerHiding(line: number) {
        for (let i = 0; i < this._regions.length; i = i + 1 | 0) if (this._folded[i] && this._regions[i].startLine < line && line <= this._regions[i].endLine) return this._regions[i].startLine;
        return -1;
    }

    apply() {
        this.rebuild();
        this._editor.foldsChanged();
        this.changed?.();
    }

    rebuild() {
        let collapses: CodeCollapse[] = [];
        let regions: CodeFold[] = [];
        let hiddenTo = -1;
        for (let i = 0; i < this._regions.length; i = i + 1 | 0) {
            let region = this._regions[i];
            if (!this._folded[i] || region.startLine < hiddenTo) continue;
            $eq$collections$listAdd(collapses, new CodeCollapse(region.startLine + 1 | 0, region.endLine, false));
            $eq$collections$listAdd(regions, region);
            hiddenTo = region.endLine + 1 | 0;
        }
        this._collapses = collapses;
        this._foldedRegions = regions;
        this._rows = collapses.length === 0 ? null : new CodeRows(this._editor.document.lineCount, [], collapses);
    }

    edited(change: CodeChange) {
        if (change.replaced) {
            this._regions = [];
            this._folded = [];
            this.apply();
            this.check();
            return;
        }
        let formatted: any; 
        if ((formatted = this._carried) != null) {
            this._carried = null;
            this.take(formatted, (line: number) => this._carriedFolded.includes(line));
            this.askAgain();
            return;
        }
        let shifts: CodeShift[] = [];
        let moved = false;
        for (const edit of $eq$collections$sequenceWalk(change.edits)) {
            let shift = new CodeShift(edit);
            $eq$collections$listAdd(shifts, shift);
            if (!CodeFolding.staysInItsLine(edit, shift)) moved = true;
        }
        if (moved) {
            this.carry(change.edits, shifts);
            this.apply();
        } else {
            let shown = false;
            for (const edit of $eq$collections$sequenceWalk(change.edits)) if (this.reveal(edit.range.start.line)) shown = true;
            if (shown) this.apply();
        }
        this.askAgain();
    }

    askAgain() {
        if (this._editor.hidesFolds) this.ask(this.delay); else this._question.drop();
    }

    static staysInItsLine(edit: CodeEdit, shift: CodeShift) {
        return edit.range.start.line === edit.range.end.line && shift.lines === 0;
    }

    carry(edits: CodeEdit[], shifts: CodeShift[]) {
        let regions: CodeFold[] = [];
        let folded: boolean[] = [];
        for (let i = 0; i < this._regions.length; i = i + 1 | 0) {
            let start = this._regions[i].startLine;
            let end = this._regions[i].endLine;
            let isFolded = this._folded[i];
            let kept = true;
            for (let at = 0; at < shifts.length; at = at + 1 | 0) {
                let edit = $eq$collections$item(edits, at);
                let from = edit.range.start.line;
                let to = edit.range.end.line;
                if (from > end) continue;
                if (to < start) {
                    start = start + shifts[at].lines | 0;
                    end = end + shifts[at].lines | 0;
                    continue;
                }
                if (isFolded && to > start) isFolded = false;
                let carried = shifts[at].carry(new CodeRange(new CodePosition(start, 0), new CodePosition(end, CodeFolding.lineEnd)));
                let header = new CodePosition(start, 0);
                if (from < start && (CodePosition.opGreaterThan(edit.range.end, header) || carried.start.column !== 0) || $eq$equals(edit.range.start, header) && to > start) {
                    kept = false;
                    break;
                }
                start = carried.start.line;
                end = carried.end.line;
            }
            if (!kept || end <= start) continue;
            $eq$collections$listAdd(regions, start === this._regions[i].startLine && end === this._regions[i].endLine ? this._regions[i] : $eq$withPatch(this._regions[i], { startLine: start, endLine: end }));
            $eq$collections$listAdd(folded, isFolded);
        }
        this._regions = regions;
        this._folded = folded;
    }

    keeping(rewrites: CodeTextEdit[], write: () => boolean) {
        this.carryThrough(rewrites);
        try {
            return write();
        } finally {
            this._carried = null;
        }
    }

    carryThrough(rewrites: CodeTextEdit[]) {
        let shifts = new CodeShifts(rewrites);
        let carried: CodeFold[] = [];
        this._carriedFolded = [];
        for (let i = 0; i < this._regions.length; i = i + 1 | 0) {
            let region = this._regions[i];
            let header = this._editor.document.line(region.startLine);
            let last = this._editor.document.line(region.endLine);
            let from = shifts.startOf(new CodePosition(region.startLine, header.length - $eq$text$trimStart(header).length | 0)).line;
            $eq$collections$listAdd(carried, $eq$withPatch(region, { startLine: from, endLine: shifts.endOf(new CodePosition(region.endLine, $eq$text$trimEnd(last).length)).line }));
            if (this._folded[i]) $eq$collections$listAdd(this._carriedFolded, from);
        }
        this._carried = carried;
    }

    selected(_: CodeRange) {
        let changed = false;
        for (const selection of $eq$collections$sequenceWalk(this._editor.selections)) {
            if (this.reveal(selection.anchor.line)) changed = true;
            if (this.reveal(selection.focus.line)) changed = true;
        }
        if (changed) this.apply();
    }

    reveal(line: number) {
        if (this._collapses.length === 0) return false;
        let changed = false;
        for (let i = 0; i < this._regions.length; i = i + 1 | 0) {
            if (!this._folded[i] || line <= this._regions[i].startLine || line > this._regions[i].endLine) continue;
            $eq$collections$listSet(this._folded, i, false);
            changed = true;
        }
        return changed;
    }

    ask(pause: TimeSpan) {
        this._question.drop();
        if (!this._enabled) return;
        this._question.start(pause, (number: number) => {
            let document = this._editor.document;
            let providers: any[] = $eq$collections$listCopy(this.providers);
            if (providers.length === 0) $eq$collections$listAdd(providers, new IndentationFoldProvider(this._editor.rules.indentWidth));
            this._question.every(number, providers, (provider, cancellation) => provider.foldsAsync(document, cancellation)!, (answers) => {
                let answered: any[] = [];
                for (const answer of $eq$collections$sequenceWalk(answers)) {
                    if (answer == null) return;
                    $eq$collections$listAdd(answered, answer);
                }
                this.answered(answered, document);
            });
        });
    }

    answered(answers: CodeFold[][], document: CodeDocument) {
        let all: CodeFold[] = [];
        for (const answer of $eq$collections$listWalk(answers)) for (const region of $eq$collections$sequenceWalk(answer)) if (region.startLine >= 0 && region.endLine < document.lineCount) $eq$collections$listAdd(all, region);
        this.take(all, $eq$delegates$bound(this, this.isFolded));
    }

    take(all: CodeFold[], wasFolded: (value: number) => boolean) {
        let blocked: number[] = [];
        for (const selection of $eq$collections$sequenceWalk(this._editor.selections)) {
            $eq$collections$listAdd(blocked, selection.anchor.line);
            $eq$collections$listAdd(blocked, selection.focus.line);
        }
        $eq$collections$listSortBy(all, (a, b) => a.startLine !== b.startLine ? Math.sign(a.startLine - b.startLine) : Math.sign(b.endLine - a.endLine), 'System.Comparison`1[eQuantic.UI.Code.CodeFold]');
        let regions: CodeFold[] = [];
        let folded: boolean[] = [];
        let open: CodeFold[] = [];
        for (const region of $eq$collections$listWalk(all)) {
            if (region.endLine <= region.startLine) continue;
            while (open.length > 0 && open[open.length - 1 | 0].endLine < region.startLine) $eq$collections$listRemoveAt(open, open.length - 1 | 0);
            if (open.length > 0) {
                let holding = open[open.length - 1 | 0];
                if (region.startLine === holding.startLine || region.endLine > holding.endLine) continue;
            }
            $eq$collections$listAdd(open, region);
            $eq$collections$listAdd(regions, region);
            $eq$collections$listAdd(folded, wasFolded(region.startLine) && !CodeFolding.hides(region, blocked));
        }
        this._regions = regions;
        this._folded = folded;
        this.apply();
    }

    toString(): string {
        return 'eQuantic.UI.Code.CodeFolding';
    }
}

