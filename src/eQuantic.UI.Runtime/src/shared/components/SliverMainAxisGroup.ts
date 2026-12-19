import { $eq, Column, SizeValue, Spacer } from "../runtime-exports";
import { SliverConstraints } from "./SliverConstraints";
import { SliverContext } from "./SliverContext";
import { SliverGeometry } from "./SliverGeometry";
import { SliverSequence } from "./SliverSequence";
import { Sliver } from "./Sliver";

export class SliverMainAxisGroup extends Sliver {
    constructor(slivers: Sliver[]) {
        super();
        this._sequence = null!;
        this.slivers = null!;
        this.slivers = slivers;
        this._sequence = new SliverSequence(slivers);
    }

    _sequence!: SliverSequence;
    slivers!: Sliver[];

    layout(constraints: SliverConstraints, context: SliverContext) {
        return SliverMainAxisGroup.describe(this._sequence.layOut(constraints, context), constraints);
    }

    build(constraints: SliverConstraints, context: SliverContext) {
        let laid = this._sequence.layOut(constraints, context);
        let geometry = SliverMainAxisGroup.describe(laid, constraints);
        if (geometry.lastBuilt < geometry.firstBuilt) {
            let spacer = new Column(0, 'start', 'stretch', false, null, null, { width: SizeValue.fill });
            if (geometry.scrollExtent > 0) spacer.add(Spacer.fixed(geometry.scrollExtent));
            return spacer;
        }
        return this._sequence.build(laid, context);
    }

    static describe(laid: [SliverConstraints, SliverGeometry][], constraints: SliverConstraints) {
        let extent = 0;
        let inner: SliverGeometry[] = [];
        for (const sliver of $eq.collections.listWalk(laid)) {
            extent = Math.fround(extent + sliver[1].scrollExtent);
            $eq.collections.listAdd(inner, sliver[1]);
        }
        let paint = $eq.num.clamp(Math.fround(extent - constraints.scrollOffset), 0, constraints.remainingPaintExtent, 'single');
        if (constraints.remainingCacheExtent <= 0 || Math.fround(constraints.scrollOffset - constraints.cacheExtent) >= extent) return new SliverGeometry(extent, paint);
        return new SliverGeometry(extent, paint, 0, 0, undefined, inner);
    }

    toString(): string {
        return 'eQuantic.UI.Components.SliverMainAxisGroup';
    }
}

