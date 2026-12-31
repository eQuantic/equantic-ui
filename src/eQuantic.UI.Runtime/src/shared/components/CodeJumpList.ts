import { CodeChange } from "./CodeChange";
import { CodeEditorController } from "./CodeEditorController";
import { CodeRange } from "./CodeRange";
import { CodeShift } from "./CodeShift";
import { boundDelegate as $eq$delegates$bound, combineDelegate as $eq$delegates$combine } from "../../utils/delegates";
import { removeAt as $eq$collections$listRemoveAt, removeRange as $eq$collections$listRemoveRange } from "../../utils/list";
import { listAdd as $eq$collections$listAdd, listClear as $eq$collections$listClear, listSet as $eq$collections$listSet, sequenceWalk as $eq$collections$sequenceWalk } from "../../utils/list-version";
import { abs as $eq$num$abs } from "../../utils/overflow";

export class CodeJumpList {
    constructor(editor: CodeEditorController) {
        this._editor = null!;
        this._places = [];
        this._index = -1;
        this._heard = CodeRange.$zero();
        this._walking = false;
        this._jumping = false;
        this._editor = editor;
        this._heard = editor.selection;
        $eq$collections$listAdd(this._places, this._heard);
        this._index = 0;
        editor.changed = $eq$delegates$combine(editor.changed, $eq$delegates$bound(this, this.carry));
        editor.selectionChanged = $eq$delegates$combine(editor.selectionChanged, $eq$delegates$bound(this, this.heard));
    }

    _editor!: CodeEditorController;
    _places!: CodeRange[];
    _index!: number;
    _heard!: CodeRange;
    _walking!: boolean;
    _jumping!: boolean;
    static distance: number = 10;
    static capacity: number = 50;

    get places(): CodeRange[] {
        return this._places;
    }

    get index(): number {
        return this._index;
    }

    get canGoBack(): boolean {
        return this._index > 0;
    }

    get canGoForward(): boolean {
        return this._index < (this._places.length - 1 | 0);
    }

    back() {
        return this.walk(this._index - 1 | 0);
    }

    forward() {
        return this.walk(this._index + 1 | 0);
    }

    jump(move: () => void) {
        this._jumping = true;
        try {
            move();
        } finally {
            this._jumping = false;
        }
    }

    reset() {
        $eq$collections$listClear(this._places);
        this._heard = this._editor.selection;
        $eq$collections$listAdd(this._places, this._heard);
        this._index = 0;
    }

    walk(to: number) {
        if (to < 0 || to >= this._places.length) return false;
        this._index = to;
        let place = this._places[to];
        this._walking = true;
        try {
            this._editor.selection = place;
        } finally {
            this._walking = false;
        }
        this._heard = this._editor.selection;
        this._editor.revealInCenterIfOutsideView(place.focus);
        return true;
    }

    heard(selection: CodeRange) {
        if (this._walking) return;
        let lines = $eq$num$abs(selection.start.line - this._heard.start.line | 0, 32);
        let newPlace = lines >= CodeJumpList.distance || this._jumping && lines > 0;
        this._heard = selection;
        if (newPlace && this._places[this._index].start.line !== selection.start.line) this.add(selection); else $eq$collections$listSet(this._places, this._index, selection);
    }

    add(place: CodeRange) {
        if (this._index < (this._places.length - 1 | 0)) $eq$collections$listRemoveRange(this._places, this._index + 1 | 0, (this._places.length - this._index | 0) - 1 | 0);
        $eq$collections$listAdd(this._places, place);
        if (this._places.length > CodeJumpList.capacity) $eq$collections$listRemoveAt(this._places, 0);
        this._index = this._places.length - 1 | 0;
    }

    carry(change: CodeChange) {
        if (change.replaced) return;
        for (const edit of $eq$collections$sequenceWalk(change.edits)) {
            let shift = new CodeShift(edit);
            for (let i = 0; i < this._places.length; i = i + 1 | 0) $eq$collections$listSet(this._places, i, CodeJumpList.carried(shift, this._places[i]));
            this._heard = CodeJumpList.carried(shift, this._heard);
        }
    }

    static carried(shift: CodeShift, place: CodeRange) {
        let carried = shift.carry(place);
        return place.anchor.compareTo(place.focus) > 0 ? new CodeRange(carried.end, carried.start) : carried;
    }

    toString(): string {
        return 'eQuantic.UI.Code.CodeJumpList';
    }
}

