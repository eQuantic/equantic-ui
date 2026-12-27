import { $TextEditKindValue, TextEditingValue } from "../runtime-exports";
import { removeAt as $eq$collections$listRemoveAt } from "../../utils/list";
import { listAdd as $eq$collections$listAdd, listClear as $eq$collections$listClear } from "../../utils/list-version";

export class MaskHistory {
    constructor() {
        this._undo = [];
        this._redo = [];
        this._shown = null;
        this._typing = false;
    }

    _undo!: TextEditingValue[];
    _redo!: TextEditingValue[];
    _shown!: TextEditingValue | null;
    _typing!: boolean;
    static limit: number = 100;

    meet(current: TextEditingValue) {
        let shown: any; 
        if (!((shown = this._shown) != null)) return;
        if (shown.text !== current.text) {
            $eq$collections$listClear(this._undo);
            $eq$collections$listClear(this._redo);
            this._typing = false;
        } else if (shown.selectionBase !== current.selectionBase || shown.selectionExtent !== current.selectionExtent) {
            this._typing = false;
        }
    }

    record(current: TextEditingValue, answer: TextEditingValue, edit: $TextEditKindValue) {
        if (answer.text !== current.text) {
            let typed = edit === 'typed';
            if (!(typed && this._typing)) {
                $eq$collections$listAdd(this._undo, current);
                if (this._undo.length > MaskHistory.limit) $eq$collections$listRemoveAt(this._undo, 0);
            }
            $eq$collections$listClear(this._redo);
            this._typing = typed;
        }
        this._shown = answer;
    }

    undo(current: TextEditingValue) {
        return this.move(this._undo, this._redo, current);
    }

    redo(current: TextEditingValue) {
        return this.move(this._redo, this._undo, current);
    }

    break() {
        return this._typing = false;
    }

    move(from: TextEditingValue[], to: TextEditingValue[], current: TextEditingValue) {
        this.meet(current);
        if (from.length === 0) return null;
        let value = from[from.length - 1];
        $eq$collections$listRemoveAt(from, from.length - 1 | 0);
        $eq$collections$listAdd(to, current);
        this._typing = false;
        this._shown = value;
        return value;
    }

    toString(): string {
        return 'eQuantic.UI.Masking.MaskHistory';
    }
}

