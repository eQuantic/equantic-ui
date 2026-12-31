import { $eq, TableSpans } from "../runtime-exports";

export class SparseTableSpans extends TableSpans {
    constructor(count: number, extent: number, extents: any) {
        super();
        if (this.$count$SparseTableSpans === undefined) this.$count$SparseTableSpans = 0;
        this.$count$SparseTableSpans = Math.max(0, count);
        this.extent = Math.max(0, extent);
        let kept: number[] = [];
        for (const index of $eq.collections.sequenceWalk($eq.collections.dictionaryOf(extents).keys())) if (index >= 0 && index < this.count) $eq.collections.listAdd(kept, index);
        $eq.collections.listSort(kept, $eq.collections.order('value', 'comparable'));
        this._indices = kept.slice();
        this._extents = new Array(this._indices.length).fill(0);
        this._added = new Array(this._indices.length + 1 | 0).fill(0);
        for (let k = 0; k < this._indices.length; k = k + 1 | 0) {
            { const $0 = this._extents, $1 = k, $2 = Math.max(0, $eq.mapGet($eq.collections.dictionaryOf(extents), this._indices[k])); ($0[$1 >= 0 && $1 < $0?.length ? $1 : $eq.collections.arrayIndex($0, $1)] = $2); }
            { const $0 = this._added, $1 = k + 1 | 0, $2 = this._added[k] + (this._extents[k] - this.extent); ($0[$1 >= 0 && $1 < $0?.length ? $1 : $eq.collections.arrayIndex($0, $1)] = $2); }
        }
    }

    _indices: number[] = null!;
    _extents: number[] = null!;
    _added: number[] = null!;
    declare $count$SparseTableSpans: number;
    extent: number = 0;

    get count(): number {
        return this.$count$SparseTableSpans;
    }

    set count(value: number) {
        this.$count$SparseTableSpans = value;
    }

    get total(): number {
        return this.offsetOf(this.count);
    }

    extentOf(index: number) {
        let k = this.before(index);
        return k < this._indices.length && this._indices[k] === index ? this._extents[k] : this.extent;
    }

    offsetOf(index: number) {
        let clamped = $eq.num.clamp(index, 0, this.count, 'int32');
        return clamped * this.extent + this._added[this.before(clamped)];
    }

    indexAt(offset: number) {
        if (this.count === 0) return 0;
        let low = 0;
        let high = this.count - 1 | 0;
        while (low < high) {
            let middle = low + Math.trunc(((high - low | 0) + 1 | 0) / 2) | 0;
            if (this.offsetOf(middle) <= offset) low = middle; else high = middle - 1 | 0;
        }
        return low;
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

    toJSON() {
        return $eq.json(this);
    }
}

