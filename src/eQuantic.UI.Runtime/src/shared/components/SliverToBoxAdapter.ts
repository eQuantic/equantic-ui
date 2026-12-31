import { Column, SizeValue, VisualNode } from "../runtime-exports";
import { SliverConstraints } from "./SliverConstraints";
import { SliverContext } from "./SliverContext";
import { SliverExtents } from "./SliverExtents";
import { SliverGeometry } from "./SliverGeometry";
import { clamp as $eq$num$clamp } from "../../utils/clamp";
import { Sliver } from "./Sliver";

export class SliverToBoxAdapter extends Sliver {
    constructor(child: VisualNode) {
        super();
        this.child = null!;
        this.child = child;
    }

    child!: VisualNode;

    get placeKey(): string | null {
        return SliverExtents.keyOf(this.child);
    }

    layout(constraints: SliverConstraints, context: SliverContext) {
        let extent = context.measuredExtent(constraints);
        let paint = $eq$num$clamp(Math.fround(extent - constraints.scrollOffset), 0, constraints.remainingPaintExtent, 'single');
        return new SliverGeometry(extent, paint, 0, 0);
    }

    build(_constraints: SliverConstraints, context: SliverContext) {
        let column = new Column(undefined, 'start', 'stretch', false, null, null, { width: SizeValue.fill, key: this.child.key });
        column.add(this.child);
        return context.measure(column);
    }

    toString(): string {
        return 'eQuantic.UI.Components.SliverToBoxAdapter';
    }
}

