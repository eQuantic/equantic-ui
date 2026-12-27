import { $SheetEditKindValue } from "../runtime-exports";
import { dictionary as $eq$collections$dictionary } from "../../utils/dictionary";
import { CellRef } from "./CellRef";
import { SheetCellSnapshot } from "./SheetCellSnapshot";
import { SheetRange } from "./SheetRange";
import { SheetSelection } from "./SheetSelection";

export class SheetEdit {
    constructor() {
        this.kind = 'setCells';
        this.before = [];
        this.after = [];
        this.at = 0;
        this.count = 0;
        this.removed = [];
        this.removedSizes = $eq$collections$dictionary<number, number>();
        this.rowsBefore = null;
        this.colsBefore = null;
        this.rowsAfter = null;
        this.colsAfter = null;
        this.oldSize = 0;
        this.newSize = 0;
        this.selectionBefore = new SheetSelection(new SheetRange(new CellRef(0, 0)));
        this.selectionAfter = new SheetSelection(new SheetRange(new CellRef(0, 0)));
    }

    kind!: $SheetEditKindValue;
    before!: SheetCellSnapshot[];
    after!: SheetCellSnapshot[];
    at!: number;
    count!: number;
    removed!: SheetCellSnapshot[];
    removedSizes!: any;
    rowsBefore!: number | null;
    colsBefore!: number | null;
    rowsAfter!: number | null;
    colsAfter!: number | null;
    oldSize!: number;
    newSize!: number;
    selectionBefore!: SheetSelection;
    selectionAfter!: SheetSelection;

    toString(): string {
        return 'eQuantic.UI.Sheet.SheetEdit';
    }
}

