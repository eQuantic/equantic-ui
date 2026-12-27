import { VisualNode } from "../runtime-exports";
import { SliverConstraints } from "./SliverConstraints";
import { SliverContext } from "./SliverContext";
import { SliverGeometry } from "./SliverGeometry";
import { SliverWindow } from "./SliverWindow";
import { arraySet as $eq$collections$arraySet } from "../../utils/array-element";
import { clamp as $eq$num$clamp } from "../../utils/clamp";
import { create as $eq$exceptions$create } from "../../utils/exceptions";
import { saturate as $eq$num$saturate } from "../../utils/overflow";
import { Sliver } from "./Sliver";

export class SliverList extends Sliver {
    constructor(count: number, itemBuilder: (value: number) => VisualNode, itemExtent: number = 0, itemExtentBuilder: ((value: number) => number) | null = null) {
        super();
        this._starts = null;
        this.count = 0;
        this.itemBuilder = null!;
        this.itemExtent = 0;
        this.itemExtentBuilder = null;
        if (count < 0) throw $eq$exceptions$create(['System.ArgumentOutOfRangeException', 'System.ArgumentException', 'System.SystemException', 'System.Exception'], 'A list holds no fewer than no items.', { paramName: 'count' });
        if (itemExtent > 0 === (!(itemExtentBuilder == null))) throw $eq$exceptions$create(['System.ArgumentException', 'System.SystemException', 'System.Exception'], 'A SliverList takes its items\' extent once: an itemExtent for all of them, or an itemExtentBuilder for ' + 'each, and not both.', { paramName: 'itemExtent' });
        this.count = count;
        this.itemBuilder = itemBuilder;
        this.itemExtent = itemExtent;
        this.itemExtentBuilder = itemExtentBuilder;
    }

    _starts!: number[] | null;
    count!: number;
    itemBuilder!: (value: number) => VisualNode;
    itemExtent!: number;
    itemExtentBuilder!: ((value: number) => number) | null;

    layout(constraints: SliverConstraints, _context: SliverContext) {
        let extent = this.startOf(this.count);
        let paint = $eq$num$clamp(Math.fround(extent - constraints.scrollOffset), 0, constraints.remainingPaintExtent, 'single');
        if (this.count === 0) return new SliverGeometry(0, 0);
        let from = Math.fround(constraints.scrollOffset - constraints.cacheExtent);
        let to = Math.fround(constraints.scrollOffset + constraints.remainingCacheExtent);
        if (constraints.remainingCacheExtent <= 0 || from >= extent) return new SliverGeometry(extent, paint);
        return new SliverGeometry(extent, paint, this.indexAt(Math.max(0, from)), this.indexAt(Math.fround(Math.min(extent, to) - Math.fround(0.001))));
    }

    build(constraints: SliverConstraints, context: SliverContext) {
        let geometry = this.layout(constraints, context);
        if (geometry.lastBuilt < geometry.firstBuilt) return SliverWindow.empty(geometry.scrollExtent);
        let items = new SliverWindow(this.startOf(geometry.firstBuilt));
        for (let i = geometry.firstBuilt; i <= geometry.lastBuilt; i = i + 1 | 0) items.add(this.itemBuilder(i));
        return items.close(Math.fround(geometry.scrollExtent - this.startOf(geometry.lastBuilt + 1 | 0)));
    }

    startOf(index: number) {
        if (this.itemExtentBuilder == null) return Math.fround(Math.fround(index) * this.itemExtent);
        return this.starts()[index];
    }

    indexAt(offset: number) {
        if (this.itemExtentBuilder == null) return Math.min(this.count - 1 | 0, $eq$num$saturate(Math.floor(Math.fround(offset / this.itemExtent))));
        let starts = this.starts();
        let low = 0;
        let high = this.count - 1 | 0;
        while (low < high) {
            let middle = Math.trunc(((low + high | 0) + 1 | 0) / 2);
            if (starts[middle] <= offset) low = middle; else high = middle - 1 | 0;
        }
        return low;
    }

    starts() {
        if (!(this._starts == null)) return this._starts;
        let starts = new Array(this.count + 1 | 0).fill(0);
        for (let i = 0; i < this.count; i = i + 1 | 0) $eq$collections$arraySet(starts, i + 1 | 0, Math.fround(starts[i] + Math.max(0, (this.itemExtentBuilder!)(i))));
        this._starts = starts;
        return starts;
    }

    toString(): string {
        return 'eQuantic.UI.Components.SliverList';
    }
}

