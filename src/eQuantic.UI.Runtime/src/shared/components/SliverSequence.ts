import { $eq, Column, SizeValue, Sliver, SliverConstraints, SliverGeometry } from "../runtime-exports";

export class SliverSequence {
    constructor(slivers: Sliver[]) {
        this.slivers = null!;
        this.slivers = slivers;
    }

    slivers!: Sliver[];

    layOut(within: SliverConstraints) {
        let laid: [SliverConstraints, SliverGeometry][] = [];
        let start = 0;
        let overlap = within.overlap;
        for (const sliver of $eq.collections.sequenceWalk(this.slivers)) {
            let gap = Math.max(0, Math.fround(start - within.scrollOffset));
            let constraints = new SliverConstraints(Math.max(0, Math.fround(within.scrollOffset - start)), overlap, Math.max(0, Math.fround(within.remainingPaintExtent - gap)), Math.max(0, Math.fround(within.remainingCacheExtent - gap)), within.viewportExtent, within.cacheExtent);
            let geometry = sliver.layout(constraints);
            $eq.collections.listAdd(laid, [constraints, geometry]);
            start = Math.fround(start + geometry.scrollExtent);
            overlap = Math.fround(overlap + geometry.maxScrollObstructionExtent);
        }
        return laid;
    }

    build(laid: [SliverConstraints, SliverGeometry][]) {
        let stacked = new Column(0, 'start', 'stretch', false, null, null, { width: SizeValue.fill });
        for (let i = 0; i < $eq.collections.count(this.slivers); i = i + 1 | 0) stacked.add($eq.collections.item(this.slivers, i).build(laid[i][0]));
        return stacked;
    }

    toString(): string {
        return 'eQuantic.UI.Components.SliverSequence';
    }
}

