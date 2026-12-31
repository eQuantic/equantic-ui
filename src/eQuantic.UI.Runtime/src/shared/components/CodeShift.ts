import { CodeEdit } from "./CodeEdit";
import { CodePosition } from "./CodePosition";
import { CodeRange } from "./CodeRange";
import { equals as $eq$equals } from "../../utils/equals";

export class CodeShift {
    constructor(edit: CodeEdit) {
        this._range = CodeRange.$zero();
        this._inserted = CodePosition.$zero();
        this._beginsWithBreak = false;
        this._range = edit.range;
        this._inserted = edit.insertedRange.end;
        this._beginsWithBreak = edit.beginsWithBreak;
    }

    _range!: CodeRange;
    _inserted!: CodePosition;
    _beginsWithBreak!: boolean;

    get end(): CodePosition {
        return this._inserted;
    }

    get lines(): number {
        return this._inserted.line - this._range.end.line | 0;
    }

    carry(range: CodeRange) {
        let start = this.carryStart(range.start);
        let end = this.carryEnd(range.end);
        return new CodeRange(start, CodePosition.opLessThan(end, start) ? start : end);
    }

    carryProblem(range: CodeRange) {
        return range.isEmpty && this._range.isEmpty && $eq$equals(range.start, this._range.start) && this._beginsWithBreak ? range : this.carry(range);
    }

    carryStart(position: CodePosition) {
        if (CodePosition.opLessThan(position, this._range.start)) return position;
        if ($eq$equals(position, this._range.start) && this._range.isEmpty) return this.shifted(position);
        if (CodePosition.opLessThan(position, this._range.end)) return this._range.start;
        return this.shifted(position);
    }

    carryEnd(position: CodePosition) {
        if (CodePosition.opLessOrEqual(position, this._range.start)) return position;
        if (CodePosition.opLessOrEqual(position, this._range.end)) return this._inserted;
        return this.shifted(position);
    }

    carryReach(position: CodePosition) {
        return $eq$equals(position, this._range.start) && this._range.isEmpty ? this._inserted : this.carryEnd(position);
    }

    shifted(position: CodePosition) {
        return position.line === this._range.end.line ? new CodePosition(this._inserted.line, (this._inserted.column + position.column | 0) - this._range.end.column | 0) : new CodePosition((position.line + this._inserted.line | 0) - this._range.end.line | 0, position.column);
    }

    toString(): string {
        return 'eQuantic.UI.Code.CodeShift';
    }
}

