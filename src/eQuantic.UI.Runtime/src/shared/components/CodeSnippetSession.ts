import { CodeChange } from "./CodeChange";
import { CodeEditorController } from "./CodeEditorController";
import { CodePosition } from "./CodePosition";
import { CodeRange } from "./CodeRange";
import { CodeShift } from "./CodeShift";
import { CodeSnippetStop } from "./CodeSnippetStop";
import { arraySet as $eq$collections$arraySet } from "../../utils/array-element";
import { count as $eq$collections$count } from "../../utils/collections";
import { boundDelegate as $eq$delegates$bound, combineDelegate as $eq$delegates$combine } from "../../utils/delegates";
import { listCopy as $eq$collections$listCopy, listSortBy as $eq$collections$listSortBy } from "../../utils/list";
import { listAdd as $eq$collections$listAdd, listSet as $eq$collections$listSet, listWalk as $eq$collections$listWalk, sequenceWalk as $eq$collections$sequenceWalk } from "../../utils/list-version";

export class CodeSnippetSession {
    constructor(editor: CodeEditorController) {
        this._editor = null!;
        this._stops = null;
        this._current = -1;
        this._reached = '';
        this._placing = false;
        this.changed = null;
        this._editor = editor;
        editor.changed = $eq$delegates$combine(editor.changed, $eq$delegates$bound(this, this.carry));
        editor.selectionChanged = $eq$delegates$combine(editor.selectionChanged, (_) => this.followed());
    }

    _editor!: CodeEditorController;
    _stops!: CodeSnippetStop[] | null;
    _current!: number;
    _reached!: string;
    _placing!: boolean;
    changed!: (() => void) | null;

    get isActive(): boolean {
        return !(this._stops == null);
    }

    get hasPrevious(): boolean {
        return !(this._stops == null) && this.previousOf(this._current) >= 0;
    }

    next() {
        if (this._stops == null) return false;
        this.leaving();
        let next = this._current + 1 | 0;
        while (next < (this._stops.length - 1 | 0) && CodeSnippetSession.skipped(this._stops[next])) next = next + 1 | 0;
        this.reach(next);
        return true;
    }

    previous() {
        if (this._stops == null || this.previousOf(this._current) < 0) return false;
        this.leaving();
        let previous = this.previousOf(this._current);
        if (previous >= 0) this.reach(previous);
        return true;
    }

    leave() {
        if (this._stops == null) return false;
        this.end();
        return true;
    }

    placeholdersIn(first: number, last: number) {
        let placeholders: CodeRange[] = [];
        if (this._stops == null) return placeholders;
        for (const stop of $eq$collections$listWalk(this._stops)) {
            if (stop.final || stop.dropped) continue;
            for (const range of $eq$collections$listWalk(stop.ranges)) {
                if (range.isEmpty || range.end.line < first || range.start.line > last) continue;
                $eq$collections$listAdd(placeholders, range);
            }
        }
        return placeholders;
    }

    start(stops: CodeSnippetStop[]) {
        this.end();
        this._stops = stops;
        this._current = 0;
        this._reached = this.textOf(stops[0]);
        this.changed?.();
        this.offerChoices(stops[0]);
    }

    choose(text: string) {
        if (this._stops == null || this._editor.readOnly) return false;
        this._placing = true;
        try {
            this._editor.replaceEvery($eq$collections$listCopy(this._stops[this._current].ranges), text);
            return true;
        } finally {
            this._placing = false;
        }
    }

    end() {
        if (this._stops == null) return;
        this._stops = null;
        this._current = -1;
        this._editor.completion.dropChoices();
        this.changed?.();
    }

    previousOf(index: number) {
        if (this._stops == null) return -1;
        for (let i = index - 1 | 0; i >= 0; i = i - 1 | 0) if (!CodeSnippetSession.skipped(this._stops[i])) return i;
        return -1;
    }

    static skipped(stop: CodeSnippetStop) {
        return stop.dropped || stop.ranges.length === 0;
    }

    reach(index: number) {
        if (this._stops == null) return;
        let stop = this._stops[index];
        this._current = index;
        this._reached = this.textOf(stop);
        this._editor.completion.dropChoices();
        this._placing = true;
        try {
            this._editor.selections = stop.ranges;
        } finally {
            this._placing = false;
        }
        if (stop.final) {
            this.end();
            return;
        }
        this.changed?.();
        this.offerChoices(stop);
    }

    offerChoices(stop: CodeSnippetStop) {
        let options: any; 
        if ((($0) => (($0 != null && $eq$collections$count($0) > 0) && (options = $0, true)))(stop.choices)) this._editor.completion.offerChoices(stop.ranges[0], options);
    }

    leaving() {
        if (this._stops == null) return;
        let leaving = this._stops[this._current];
        if (this.textOf(leaving) === this._reached) return;
        for (const stop of $eq$collections$listWalk(this._stops)) {
            if (stop.final || (stop === leaving)) continue;
            for (let i = stop.ranges.length - 1 | 0; i >= 0; i = i - 1 | 0) if (stop.enclosing[i].includes(leaving.index)) stop.removeAt(i);
            if (stop.ranges.length === 0) stop.dropped = true;
        }
    }

    textOf(stop: CodeSnippetStop) {
        return stop.ranges.length === 0 ? '' : this._editor.document.textIn(stop.ranges[0]);
    }

    carry(change: CodeChange) {
        if (this._stops == null) return;
        if (change.replaced) {
            this.end();
            return;
        }
        if ($eq$collections$count(change.edits) === 0) return;
        let growing = this.growing();
        for (const edit of $eq$collections$sequenceWalk(change.edits)) {
            let shift = new CodeShift(edit);
            for (let s = 0; s < this._stops.length; s = s + 1 | 0) {
                let ranges = this._stops[s].ranges;
                for (let i = 0; i < ranges.length; i = i + 1 | 0) {
                    let range = ranges[i];
                    $eq$collections$listSet(ranges, i, growing[s] ? new CodeRange(shift.carryEnd(range.start), shift.carryReach(range.end)) : shift.carry(range));
                }
            }
        }
        for (let s = 0; s < this._stops.length; s = s + 1 | 0) if (growing[s]) CodeSnippetSession.separate(this._stops[s].ranges);
    }

    growing() {
        let growing = new Array(this._stops?.length ?? 0).fill(false);
        if (this._stops == null || this._current < 0) return growing;
        $eq$collections$arraySet(growing, this._current, true);
        let current = this._stops[this._current];
        for (let s = 0; s < this._stops.length; s = s + 1 | 0) if (!this._stops[s].final && current.nestedIn(this._stops[s].index)) $eq$collections$arraySet(growing, s, true);
        return growing;
    }

    static separate(ranges: CodeRange[]) {
        if (ranges.length < 2) return;
        let order: number[] = [];
        for (let i = 0; i < ranges.length; i = i + 1 | 0) $eq$collections$listAdd(order, i);
        $eq$collections$listSortBy(order, (a: number, b: number) => ranges[a].start.compareTo(ranges[b].start), 'System.Comparison`1[System.Int32]');
        for (let k = 1; k < order.length; k = k + 1 | 0) {
            let before = ranges[order[k - 1 | 0]];
            let range = ranges[order[k]];
            if (CodePosition.opLessThan(before.start, range.start) && CodePosition.opLessThan(range.start, before.end)) $eq$collections$listSet(ranges, order[k], new CodeRange(CodePosition.opLessThan(before.end, range.end) ? before.end : range.end, range.end));
        }
    }

    followed() {
        if (this._stops == null || this._placing) return;
        let within = this.stopWithin();
        if (within < 0) {
            this.end();
            return;
        }
        if (within === this._current) return;
        this._current = within;
        this._reached = this.textOf(this._stops[within]);
        this.changed?.();
    }

    stopWithin() {
        if (this._stops == null) return -1;
        if (this.holds(this._stops[this._current])) return this._current;
        for (let s = 0; s < this._stops.length; s = s + 1 | 0) if (this.holds(this._stops[s])) return s;
        return -1;
    }

    holds(stop: CodeSnippetStop) {
        if (stop.final || stop.dropped) return false;
        for (const selection of $eq$collections$sequenceWalk(this._editor.selections)) {
            let inside = false;
            for (const range of $eq$collections$listWalk(stop.ranges)) if (CodePosition.opGreaterOrEqual(selection.start, range.start) && CodePosition.opLessOrEqual(selection.end, range.end)) inside = true;
            if (!inside) return false;
        }
        return true;
    }

    toString(): string {
        return 'eQuantic.UI.Code.CodeSnippetSession';
    }
}

