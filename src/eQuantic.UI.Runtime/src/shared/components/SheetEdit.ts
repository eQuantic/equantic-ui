import { $eq, $SheetEditKindValue } from "../runtime-exports";
import { CellRef } from "./CellRef";
import { SheetCellSnapshot } from "./SheetCellSnapshot";
import { SheetRange } from "./SheetRange";
import { SheetSelection } from "./SheetSelection";

export class SheetEdit {
    constructor() {
        this.kind = 'setCells';
        this.before = [];
        this.after = [];
        this.removed = [];
        this.removedSizes = $eq.collections.dictionary<number, number>();
        this.selectionBefore = new SheetSelection(new SheetRange(new CellRef(0, 0)));
        this.selectionAfter = new SheetSelection(new SheetRange(new CellRef(0, 0)));
    }

    kind!: $SheetEditKindValue;
    before!: SheetCellSnapshot[];
    after!: SheetCellSnapshot[];
    at: number = 0;
    count: number = 0;
    removed!: SheetCellSnapshot[];
    removedSizes!: any;
    rowsBefore: number | null = null;
    colsBefore: number | null = null;
    rowsAfter: number | null = null;
    colsAfter: number | null = null;
    oldSize: number = 0;
    newSize: number = 0;
    selectionBefore!: SheetSelection;
    selectionAfter!: SheetSelection;

    toString(): string {
        return 'eQuantic.UI.Sheet.SheetEdit';
    }
}

