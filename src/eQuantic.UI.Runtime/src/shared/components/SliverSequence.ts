import { Column, SizeValue } from "../runtime-exports";
import { Sliver } from "./Sliver";
import { SliverConstraints } from "./SliverConstraints";
import { SliverContext } from "./SliverContext";
import { SliverGeometry } from "./SliverGeometry";
import { count as $eq$collections$count, item as $eq$collections$item } from "../../utils/collections";
import { listAdd as $eq$collections$listAdd, sequenceWalk as $eq$collections$sequenceWalk } from "../../utils/list-version";

export class SliverSequence {
    constructor(slivers: Sliver[]) {
        this.slivers = null!;
        this.slivers = slivers;
    }

    slivers!: Sliver[];

    layOut(within: SliverConstraints, context: SliverContext) {
        let laid: [SliverConstraints, SliverGeometry][] = [];
        let start = 0;
        let overlap = within.overlap;
        for (const sliver of $eq$collections$sequenceWalk(this.slivers)) {
            let gap = Math.max(0, Math.fround(start - within.scrollOffset));
            let constraints = new SliverConstraints(Math.max(0, Math.fround(within.scrollOffset - start)), overlap, Math.max(0, Math.fround(within.remainingPaintExtent - gap)), Math.max(0, Math.fround(within.remainingCacheExtent - gap)), within.viewportExtent, within.cacheExtent, within.crossAxisExtent);
            let geometry = sliver.layout(constraints, context);
            $eq$collections$listAdd(laid, [constraints, geometry]);
            start = Math.fround(start + geometry.scrollExtent);
            overlap = Math.fround(overlap + geometry.maxScrollObstructionExtent);
        }
        return laid;
    }

    build(laid: [SliverConstraints, SliverGeometry][], context: SliverContext) {
        let stacked = SliverSequence.holder();
        for (let i = 0; i < $eq$collections$count(this.slivers); i = i + 1 | 0) stacked.add($eq$collections$item(this.slivers, i).build(laid[i][0], context));
        return stacked;
    }

    static holder() {
        return new Column(0, 'start', 'stretch', false, null, null, { width: SizeValue.fill });
    }

    toString(): string {
        return 'eQuantic.UI.Components.SliverSequence';
    }
}

