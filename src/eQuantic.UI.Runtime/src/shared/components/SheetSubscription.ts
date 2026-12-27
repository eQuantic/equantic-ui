import { SheetController } from "./SheetController";
import { combineDelegate as $eq$delegates$combine, removeDelegate as $eq$delegates$remove } from "../../utils/delegates";

export class SheetSubscription {
    constructor(rebuild: () => void, joined: ((sheetController: SheetController) => void) | null = null, left: ((sheetController: SheetController) => void) | null = null) {
        this._rebuild = null!;
        this._joined = null;
        this._left = null;
        this._listening = null;
        this._rebuild = rebuild;
        this._joined = joined;
        this._left = left;
    }

    _rebuild!: () => void;
    _joined!: ((sheetController: SheetController) => void) | null;
    _left!: ((sheetController: SheetController) => void) | null;
    _listening!: SheetController | null;

    listen(controller: SheetController | null) {
        if ((this._listening === controller)) return;
        if (!(this._listening == null)) {
            this._listening.refreshed = $eq$delegates$remove(this._listening.refreshed, this._rebuild);
            this._left?.(this._listening);
        }
        this._listening = controller;
        if (controller == null) return;
        controller.refreshed = $eq$delegates$combine(controller.refreshed, this._rebuild);
        this._joined?.(controller);
    }

    follow(controller: SheetController) {
        if (!(this._listening == null)) this.listen(controller);
    }

    toString(): string {
        return 'eQuantic.UI.Spreadsheets.SheetSubscription';
    }
}

