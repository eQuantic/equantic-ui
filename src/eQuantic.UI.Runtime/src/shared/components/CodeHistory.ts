import { CodeDocument } from "./CodeDocument";
import { CodeEdit } from "./CodeEdit";
import { CodePosition } from "./CodePosition";
import { CodeRange } from "./CodeRange";
import { CodeShift } from "./CodeShift";
import { CodeStep } from "./CodeStep";
import { count as $eq$collections$count, item as $eq$collections$item } from "../../utils/collections";
import { equals as $eq$equals } from "../../utils/equals";
import { removeAt as $eq$collections$listRemoveAt } from "../../utils/list";
import { listAdd as $eq$collections$listAdd, listClear as $eq$collections$listClear, listSet as $eq$collections$listSet, sequenceWalk as $eq$collections$sequenceWalk } from "../../utils/list-version";
import { held as $eq$held } from "../../utils/marks";
import { withPatch as $eq$withPatch } from "../../utils/with-patch";

export class CodeHistory {
    constructor() {
        this._past = [];
        this._future = [];
        this._runEnds = null;
        this.limit = 500;
    }

    _past!: CodeStep[];
    _future!: CodeStep[];
    _runEnds!: CodePosition[] | null;
    limit!: number;

    get canUndo(): boolean {
        return this._past.length > 0;
    }

    get canRedo(): boolean {
        return this._future.length > 0;
    }

    record(step: CodeStep) {
        if ($eq$collections$count(step.edits) === 0) return;
        $eq$collections$listClear(this._future);
        if (this._runEnds != null && this._past.length > 0 && CodeHistory.continues(this._runEnds, step)) {
            (($0) => $eq$collections$listSet($0, $0.length - 1, CodeHistory.joined((($0) => $0[$0.length - 1])(this._past), step)))(this._past);
            this._runEnds = CodeHistory.ends((($0) => $0[$0.length - 1])(this._past));
            return;
        }
        $eq$collections$listAdd(this._past, step);
        if (this._past.length > this.limit) $eq$collections$listRemoveAt(this._past, 0);
        this._runEnds = CodeHistory.runs(step) ? CodeHistory.ends(step) : null;
    }

    static runs(step: CodeStep) {
        if ($eq$collections$count(step.edits) !== $eq$collections$count(step.before)) return false;
        for (const edit of $eq$collections$sequenceWalk(step.edits)) if (!edit.typed || edit.breaksLine) return false;
        return true;
    }

    static ends(step: CodeStep) {
        let shifts: CodeShift[] = [];
        for (const edit of $eq$collections$sequenceWalk(step.edits)) $eq$collections$listAdd(shifts, new CodeShift(edit));
        let ends: CodePosition[] = [];
        for (let k = 0; k < shifts.length; k = k + 1 | 0) {
            let end = new CodeRange(shifts[k].end);
            for (let later = k + 1 | 0; later < shifts.length; later = later + 1 | 0) end = shifts[later].carry(end);
            if (k > 0 && CodePosition.opGreaterOrEqual(end.end, ends[k - 1 | 0])) return null;
            $eq$collections$listAdd(ends, end.end);
        }
        return ends;
    }

    static continues(ends: CodePosition[], step: CodeStep) {
        if ($eq$collections$count(step.edits) !== ends.length) return false;
        for (let k = 0; k < ends.length; k = k + 1 | 0) {
            let edit = $eq$collections$item(step.edits, k);
            if (!edit.typed || !edit.isSimpleInsert || !$eq$equals(edit.range.start, ends[k])) return false;
        }
        return true;
    }

    static joined(previous: CodeStep, step: CodeStep) {
        let edits: CodeEdit[] = [];
        for (let k = 0; k < $eq$collections$count(step.edits); k = k + 1 | 0) {
            let before = $eq$collections$item(previous.edits, k);
            let edit = $eq$collections$item(step.edits, k);
            $eq$collections$listAdd(edits, $eq$withPatch(before, { insertedText: before.insertedText + edit.insertedText, selectionAfter: edit.selectionAfter }));
        }
        return new CodeStep($eq$held(edits, 'System.Collections.Generic.List`1[eQuantic.UI.Code.CodeEdit]'), previous.before, step.after);
    }

    break() {
        return this._runEnds = null;
    }

    undo(document: CodeDocument, selections: { v: CodeRange[] }, made: { v: CodeEdit[] }) {
        selections.v = [];
        made.v = [];
        if (this._past.length === 0) return null;
        let step = (($0) => $0[$0.length - 1])(this._past);
        $eq$collections$listRemoveAt(this._past, this._past.length - 1 | 0);
        $eq$collections$listAdd(this._future, step);
        this.break();
        let next = document;
        let undone: CodeEdit[] = [];
        for (let i = $eq$collections$count(step.edits) - 1 | 0; i >= 0; i = i - 1 | 0) {
            let edit = $eq$collections$item(step.edits, i);
            let replaced = new CodeRange(next.clamp(edit.insertedRange.start), next.clamp(edit.insertedRange.end));
            let removed = next.textIn(replaced);
            let end!: CodePosition; 
            next = next.replace(replaced, edit.removedText, { get v() { return end; }, set v($v) { end = $v; } });
            $eq$collections$listAdd(undone, new CodeEdit(replaced, removed, next.textIn(new CodeRange(replaced.start, end)), edit.selectionAfter, edit.selectionBefore, false));
        }
        made.v = undone;
        selections.v = step.before;
        return next;
    }

    redo(document: CodeDocument, selections: { v: CodeRange[] }, made: { v: CodeEdit[] }) {
        selections.v = [];
        made.v = [];
        if (this._future.length === 0) return null;
        let step = (($0) => $0[$0.length - 1])(this._future);
        $eq$collections$listRemoveAt(this._future, this._future.length - 1 | 0);
        $eq$collections$listAdd(this._past, step);
        this.break();
        let next = document;
        let redone: CodeEdit[] = [];
        for (const edit of $eq$collections$sequenceWalk(step.edits)) {
            let replaced = new CodeRange(next.clamp(edit.range.start), next.clamp(edit.range.end));
            let removed = next.textIn(replaced);
            let end!: CodePosition; 
            next = next.replace(replaced, edit.insertedText, { get v() { return end; }, set v($v) { end = $v; } });
            $eq$collections$listAdd(redone, new CodeEdit(replaced, removed, next.textIn(new CodeRange(replaced.start, end)), edit.selectionBefore, edit.selectionAfter, false));
        }
        made.v = redone;
        selections.v = step.after;
        return next;
    }

    clear() {
        $eq$collections$listClear(this._past);
        $eq$collections$listClear(this._future);
        this.break();
    }

    toString(): string {
        return 'eQuantic.UI.Code.CodeHistory';
    }
}

