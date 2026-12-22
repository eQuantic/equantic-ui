import { $eq, CancellationToken, CancellationTokenSource, TimeSpan } from "../runtime-exports";
import { CodeChange } from "./CodeChange";
import { CodeCollapse } from "./CodeCollapse";
import { CodeDocument } from "./CodeDocument";
import { CodeEditorController } from "./CodeEditorController";
import { CodeFold } from "./CodeFold";
import { CodePosition } from "./CodePosition";
import { CodeRange } from "./CodeRange";
import { CodeRows } from "./CodeRows";
import { CodeShift } from "./CodeShift";
import { CodeTextEdit } from "./CodeTextEdit";
import { IndentationFoldProvider } from "./IndentationFoldProvider";
import { ProviderRequest$cancel } from "./ProviderRequest$cancel";
import { UiThread$run } from "./UiThread$run";

export class CodeFolding {
    constructor(editor: CodeEditorController) {
        this._editor = null!;
        this._regions = [];
        this._folded = [];
        this._rows = null;
        this._collapses = [];
        this._carried = null;
        this._carriedFolded = [];
        this._generation = 0;
        this._request = null;
        this.providers = [];
        this._enabled = true;
        this.delay = $eq.time.timeSpan.fromMilliseconds(200n);
        this.changed = null;
        this.failed = null;
        this._editor = editor;
        editor.changed = $eq.delegates.combine(editor.changed, $eq.delegates.bound(this, this.edited));
        editor.selectionChanged = $eq.delegates.combine(editor.selectionChanged, $eq.delegates.bound(this, this.selected));
    }

    _editor!: CodeEditorController;
    _regions!: CodeFold[];
    _folded!: boolean[];
    _rows!: CodeRows | null;
    _collapses!: CodeCollapse[];
    _carried!: CodeFold[] | null;
    _carriedFolded!: number[];
    _generation!: number;
    _request!: CancellationTokenSource | null;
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
        this._generation = this._generation + 1 | 0;
        ProviderRequest$cancel(this._request, this.failed);
        this._request = null;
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

    get rows(): CodeRows | null {
        return this._rows;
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
        return this.ask(false);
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
        $eq.collections.listSet(this._folded, at, !this._folded[at]);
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
        for (const state of $eq.collections.listWalk(this._folded)) if (state === folded) return true;
        return false;
    }

    setInnermost(line: number, folded: boolean) {
        let at = this.innermost(line, !folded);
        if (at < 0) return false;
        $eq.collections.listSet(this._folded, at, folded);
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
            $eq.collections.listSet(this._folded, i, folded);
            changed = true;
        }
        if (changed) this.folded();
        return changed;
    }

    setAll(folded: boolean) {
        let changed = false;
        for (let i = 0; i < this._folded.length; i = i + 1 | 0) {
            if (this._folded[i] === folded) continue;
            $eq.collections.listSet(this._folded, i, folded);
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
        for (const line of $eq.collections.listWalk(lines)) if (region.startLine < line && line <= region.endLine) return true;
        return false;
    }

    indexOf(line: number) {
        let low = 0;
        let high = this._regions.length - 1 | 0;
        while (low <= high) {
            let middle = low + Math.trunc((high - low | 0) / 2) | 0;
            let header = this._regions[middle].startLine;
            if (header === line) return middle;
            if (header < line) low = middle + 1 | 0; else high = middle - 1 | 0;
        }
        return -1;
    }

    folded() {
        this.apply();
        let selections: CodeRange[] = $eq.collections.listCopy(this._editor.selections);
        let moved = false;
        for (let i = 0; i < selections.length; i = i + 1 | 0) {
            let anchor = this.outOfFolds(selections[i].anchor);
            let focus = this.outOfFolds(selections[i].focus);
            if ($eq.equals(anchor, selections[i].anchor) && $eq.equals(focus, selections[i].focus)) continue;
            $eq.collections.listSet(selections, i, new CodeRange(anchor, focus));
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
        let hiddenTo = -1;
        for (let i = 0; i < this._regions.length; i = i + 1 | 0) {
            let region = this._regions[i];
            if (!this._folded[i] || region.startLine < hiddenTo) continue;
            $eq.collections.listAdd(collapses, new CodeCollapse(region.startLine + 1 | 0, region.endLine, false));
            hiddenTo = region.endLine + 1 | 0;
        }
        this._collapses = collapses;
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
        let regions: CodeFold[] = [];
        let folded: boolean[] = [];
        let shifts: CodeShift[] = [];
        for (const edit of $eq.collections.sequenceWalk(change.edits)) $eq.collections.listAdd(shifts, new CodeShift(edit));
        for (let i = 0; i < this._regions.length; i = i + 1 | 0) {
            let region = this._regions[i];
            let isFolded = this._folded[i];
            let kept = true;
            for (let at = 0; at < shifts.length; at = at + 1 | 0) {
                let edit = $eq.collections.item(change.edits, at);
                let from = edit.range.start.line;
                let to = edit.range.end.line;
                if (isFolded && from <= region.endLine && to > region.startLine) isFolded = false;
                let carried = shifts[at].carry(new CodeRange(new CodePosition(region.startLine, 0), new CodePosition(region.endLine, CodeFolding.lineEnd)));
                let header = new CodePosition(region.startLine, 0);
                if (from < region.startLine && to >= region.startLine && (CodePosition.opGreaterThan(edit.range.end, header) || carried.start.column !== 0) || $eq.equals(edit.range.start, header) && to > region.startLine) {
                    kept = false;
                    break;
                }
                region = $eq.withPatch(region, { startLine: carried.start.line, endLine: carried.end.line });
            }
            if (!kept || region.endLine <= region.startLine) continue;
            $eq.collections.listAdd(regions, region);
            $eq.collections.listAdd(folded, isFolded);
        }
        this._regions = regions;
        this._folded = folded;
        this.apply();
        this.askAgain();
    }

    askAgain() {
        if (this._editor.hidesFolds) this.ask(true); else {
            this._generation = this._generation + 1 | 0;
            ProviderRequest$cancel(this._request, this.failed);
            this._request = null;
        }
    }

    keeping(rewrites: CodeTextEdit[], write: () => boolean) {
        this.carry(rewrites);
        try {
            return write();
        } finally {
            this._carried = null;
        }
    }

    carry(rewrites: CodeTextEdit[]) {
        let added = [0];
        for (const rewrite of $eq.collections.sequenceWalk(rewrites)) $eq.collections.listAdd(added, ((added[added.length - 1 | 0] + CodeDocument.fromText(rewrite.text).lineCount | 0) - 1 | 0) - (rewrite.range.end.line - rewrite.range.start.line | 0) | 0);
        let carried: CodeFold[] = [];
        this._carriedFolded = [];
        for (let i = 0; i < this._regions.length; i = i + 1 | 0) {
            let region = this._regions[i];
            let header = this._editor.document.line(region.startLine);
            let last = this._editor.document.line(region.endLine);
            let from = CodeFolding.lineOf(new CodePosition(region.startLine, header.length - $eq.text.trimStart(header).length | 0), rewrites, added, false);
            $eq.collections.listAdd(carried, $eq.withPatch(region, { startLine: from, endLine: CodeFolding.lineOf(new CodePosition(region.endLine, $eq.text.trimEnd(last).length), rewrites, added, true) }));
            if (this._folded[i]) $eq.collections.listAdd(this._carriedFolded, from);
        }
        this._carried = carried;
    }

    static lineOf(position: CodePosition, rewrites: CodeTextEdit[], added: number[], end: boolean) {
        let low = 0;
        let high = $eq.collections.count(rewrites);
        while (low < high) {
            let middle = low + Math.trunc((high - low | 0) / 2) | 0;
            let range = $eq.collections.item(rewrites, middle).range;
            if (CodePosition.opLessThan(range.end, position) || $eq.equals(range.end, position) && !(end && range.isEmpty)) low = middle + 1 | 0; else high = middle;
        }
        if (low === $eq.collections.count(rewrites) || CodePosition.opGreaterOrEqual($eq.collections.item(rewrites, low).range.start, position)) return position.line + added[low] | 0;
        let over = $eq.collections.item(rewrites, low).range;
        return end ? over.end.line + added[low + 1 | 0] | 0 : over.start.line + added[low] | 0;
    }

    selected(_: CodeRange) {
        let changed = false;
        for (const selection of $eq.collections.sequenceWalk(this._editor.selections)) {
            if (this.reveal(selection.anchor.line)) changed = true;
            if (this.reveal(selection.focus.line)) changed = true;
        }
        if (changed) this.apply();
    }

    reveal(line: number) {
        let changed = false;
        for (let i = 0; i < this._regions.length; i = i + 1 | 0) {
            if (!this._folded[i] || line <= this._regions[i].startLine || line > this._regions[i].endLine) continue;
            $eq.collections.listSet(this._folded, i, false);
            changed = true;
        }
        return changed;
    }

    async ask(wait: boolean) {
        let generation = this._generation = this._generation + 1 | 0;
        ProviderRequest$cancel(this._request, this.failed);
        this._request = null;
        if (!this._enabled) return;
        let request = $eq.cancellation.source();
        this._request = request;
        if (wait && (this.delay.compareTo($eq.time.timeSpan.zero) > 0)) {
            let waited = true;
            try {
                await $eq.task.delay(this.delay, request.token);
            } catch ($e: any) {
                if ($eq.exceptions.is($e, 'System.OperationCanceledException')) {
                    waited = false;
                } else {
                    throw $e;
                }
            }
            UiThread$run(() => {
                if (waited && generation === this._generation) this.askEvery(generation, request.token);
            });
            return;
        }
        await this.askEvery(generation, request.token);
    }

    async askEvery(generation: number, cancellation: CancellationToken) {
        let document = this._editor.document;
        let providers: any[] = $eq.collections.listCopy(this.providers);
        if (providers.length === 0) $eq.collections.listAdd(providers, new IndentationFoldProvider(this._editor.rules.indentWidth));
        let asked: any[] = [];
        for (const provider of $eq.collections.listWalk(providers)) $eq.collections.listAdd(asked, this.askOne(provider, document, cancellation));
        let answers: any[] = [];
        for (const one of $eq.collections.listWalk(asked)) {
            let answer: any; 
            if (!((answer = (await one)) != null)) return;
            $eq.collections.listAdd(answers, answer);
        }
        UiThread$run(() => {
            if (generation !== this._generation) return;
            this.answered(answers, document);
        });
    }

    async askOne(provider: any, document: CodeDocument, cancellation: CancellationToken) {
        try {
            return await provider.foldsAsync(document, cancellation);
        } catch ($e: any) {
            let error = $e;
            if ($eq.exceptions.is($e, 'System.OperationCanceledException') && $eq.exceptions.filter(() => cancellation.isCancellationRequested)) {
                return null;
            } else {
                UiThread$run(() => this.failed?.(error));
                return null;
            }
        }
    }

    answered(answers: CodeFold[][], document: CodeDocument) {
        let all: CodeFold[] = [];
        for (const answer of $eq.collections.listWalk(answers)) for (const region of $eq.collections.sequenceWalk(answer)) if (region.startLine >= 0 && region.endLine < document.lineCount) $eq.collections.listAdd(all, region);
        this.take(all, $eq.delegates.bound(this, this.isFolded));
    }

    take(all: CodeFold[], wasFolded: (value: number) => boolean) {
        let blocked: number[] = [];
        for (const selection of $eq.collections.sequenceWalk(this._editor.selections)) {
            $eq.collections.listAdd(blocked, selection.anchor.line);
            $eq.collections.listAdd(blocked, selection.focus.line);
        }
        $eq.collections.listSortBy(all, (a, b) => a.startLine !== b.startLine ? Math.sign(a.startLine - b.startLine) : Math.sign(b.endLine - a.endLine), 'System.Comparison`1[eQuantic.UI.Code.CodeFold]');
        let regions: CodeFold[] = [];
        let folded: boolean[] = [];
        let open: CodeFold[] = [];
        for (const region of $eq.collections.listWalk(all)) {
            if (region.endLine <= region.startLine) continue;
            while (open.length > 0 && open[open.length - 1 | 0].endLine < region.startLine) $eq.collections.listRemoveAt(open, open.length - 1 | 0);
            if (open.length > 0) {
                let holding = open[open.length - 1 | 0];
                if (region.startLine === holding.startLine || region.endLine > holding.endLine) continue;
            }
            $eq.collections.listAdd(open, region);
            $eq.collections.listAdd(regions, region);
            $eq.collections.listAdd(folded, wasFolded(region.startLine) && !CodeFolding.hides(region, blocked));
        }
        this._regions = regions;
        this._folded = folded;
        this.apply();
    }

    toString(): string {
        return 'eQuantic.UI.Code.CodeFolding';
    }
}

