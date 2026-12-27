import { $SheetAxisValue, TableSpans } from "../runtime-exports";
import { SheetDocument } from "./SheetDocument";
import { arraySet as $eq$collections$arraySet } from "../../utils/array-element";
import { clamp as $eq$num$clamp } from "../../utils/clamp";
import { listCopy as $eq$collections$listCopy, listSort as $eq$collections$listSort, order as $eq$collections$order } from "../../utils/list";
import { mapGet as $eq$mapGet } from "../../utils/overflow";

export class SheetSpans extends TableSpans {
    constructor(document: SheetDocument, axis: $SheetAxisValue) {
        super();
        this._document = null!;
        this._axis = 'rows';
        this._readAt = 0;
        this._indices = null!;
        this._added = null!;
        this.asked = 0;
        this._document = document;
        this._axis = axis;
        this._readAt = -1;
        this._indices = [];
        this._added = [0];
    }

    _document!: SheetDocument;
    _axis!: $SheetAxisValue;
    _readAt!: number;
    _indices!: number[];
    _added!: number[];
    asked!: number;

    get count(): number {
        return this._axis === 'rows' ? this._document.rows : this._document.cols;
    }

    get extent(): number {
        return this._axis === 'rows' ? 28 : 96;
    }

    get total(): number {
        return this.offsetOf(this.count);
    }

    extentOf(index: number) {
        this.asked = this.asked + 1 | 0;
        return this._axis === 'rows' ? this._document.rowHeight(index) : this._document.colWidth(index);
    }

    offsetOf(index: number) {
        this.asked = this.asked + 1 | 0;
        this.read();
        let clamped = $eq$num$clamp(index, 0, this.count, 'int32');
        return clamped * this.extent + this._added[this.before(clamped)];
    }

    indexAt(offset: number) {
        this.asked = this.asked + 1 | 0;
        let count = this.count;
        if (count === 0) return 0;
        let low = 0;
        let high = count - 1 | 0;
        while (low < high) {
            let middle = low + Math.trunc(((high - low | 0) + 1 | 0) / 2) | 0;
            if (this.offsetOf(middle) <= offset) low = middle; else high = middle - 1 | 0;
        }
        return low;
    }

    read() {
        if (this._readAt === this._document.sizeVersion) return;
        this._readAt = this._document.sizeVersion;
        let sizes = this._axis === 'rows' ? this._document.rowHeights : this._document.colWidths;
        let indices: number[] = $eq$collections$listCopy(sizes.keys());
        $eq$collections$listSort(indices, $eq$collections$order('value', 'comparable'));
        this._indices = indices.slice();
        this._added = new Array(this._indices.length + 1 | 0).fill(0);
        for (let k = 0; k < this._indices.length; k = k + 1 | 0) $eq$collections$arraySet(this._added, k + 1 | 0, this._added[k] + ($eq$mapGet(sizes, this._indices[k]) - this.extent));
    }

    before(index: number) {
        let low = 0;
        let high = this._indices.length;
        while (low < high) {
            let middle = Math.trunc((low + high | 0) / 2);
            if (this._indices[middle] < index) low = middle + 1 | 0; else high = middle;
        }
        return low;
    }
}

