import { $eq, DateTime } from "../runtime-exports";
import { CellRef } from "./CellRef";
import { SheetDocument } from "./SheetDocument";
import { SheetValue } from "./SheetValue";

export class SheetRecalculation {
    constructor(document: SheetDocument, written: CellRef[], owed: any) {
        this._now = $eq.time.dateTime.minValue();
        this.document = document;
        this.written = written;
        this._owed = owed;
    }

    _owed: any = null;
    _read: boolean = false;
    _now!: DateTime;
    document: SheetDocument = null!;
    written: CellRef[] = null!;

    get now(): DateTime {
        if (this._read) return this._now;
        this._now = this.document.now();
        this._read = true;
        return this._now;
    }

    owed(cell: CellRef) {
        let owed: any; 
        return (($0, $1) => ($0.has($1) ? ((owed = $0.get($1)), true) : ((owed = false), false)))(this._owed, cell.key) && owed;
    }

    hold(cell: CellRef, value: SheetValue) {
        return this.document.hold(cell, value, this.owed(cell));
    }

    toString(): string {
        return 'eQuantic.UI.Sheet.SheetRecalculation';
    }
}

