import { CodeEdit } from "./CodeEdit";
import { CodePosition } from "./CodePosition";
import { CodeRange } from "./CodeRange";
import { CodeTextEdit } from "./CodeTextEdit";
import { count as $eq$collections$count, item as $eq$collections$item } from "../../utils/collections";
import { equals as $eq$equals } from "../../utils/equals";
import { listAdd as $eq$collections$listAdd, sequenceWalk as $eq$collections$sequenceWalk } from "../../utils/list-version";

export class CodeShifts {
    constructor(edits: CodeTextEdit[]) {
        this._edits = null!;
        this._starts = [];
        this._ends = [];
        this._edits = edits;
        for (const edit of $eq$collections$sequenceWalk(edits)) {
            let start = this.past(this._starts.length, edit.range.start);
            $eq$collections$listAdd(this._starts, start);
            $eq$collections$listAdd(this._ends, CodeEdit.endOf(start, edit.text));
        }
    }

    _edits!: CodeTextEdit[];
    _starts!: CodePosition[];
    _ends!: CodePosition[];

    carry(range: CodeRange) {
        let start = this.startOf(range.start);
        let end = this.endOf(range.end);
        return new CodeRange(start, CodePosition.opLessThan(end, start) ? start : end);
    }

    startOf(position: CodePosition) {
        let before = this.before(position, false);
        return this.inside(before, position) ? this._starts[before] : this.past(before, position);
    }

    endOf(position: CodePosition) {
        let before = this.before(position, true);
        return this.inside(before, position) ? this._ends[before] : this.past(before, position);
    }

    inside(at: number, position: CodePosition) {
        return at < $eq$collections$count(this._edits) && CodePosition.opLessThan($eq$collections$item(this._edits, at).range.start, position);
    }

    before(position: CodePosition, end: boolean) {
        let low = 0;
        let high = $eq$collections$count(this._edits);
        while (low < high) {
            let middle = low + Math.trunc((high - low | 0) / 2) | 0;
            let range = $eq$collections$item(this._edits, middle).range;
            if (CodePosition.opLessThan(range.end, position) || $eq$equals(range.end, position) && !(end && range.isEmpty)) low = middle + 1 | 0; else high = middle;
        }
        return low;
    }

    past(edits: number, position: CodePosition) {
        if (edits === 0) return position;
        let from = $eq$collections$item(this._edits, edits - 1 | 0).range.end;
        let to = this._ends[edits - 1 | 0];
        return position.line === from.line ? new CodePosition(to.line, (to.column + position.column | 0) - from.column | 0) : new CodePosition((position.line + to.line | 0) - from.line | 0, position.column);
    }

    toString(): string {
        return 'eQuantic.UI.Code.CodeShifts';
    }
}

