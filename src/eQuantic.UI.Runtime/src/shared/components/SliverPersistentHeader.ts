import { Box, BoxStyle, Column, Pinned, SizeValue, Space, Spacer, VisualNode } from "../runtime-exports";
import { SliverConstraints } from "./SliverConstraints";
import { SliverContext } from "./SliverContext";
import { SliverGeometry } from "./SliverGeometry";
import { box as $eq$box } from "../../utils/box";
import { clamp as $eq$num$clamp } from "../../utils/clamp";
import { create as $eq$exceptions$create } from "../../utils/exceptions";
import { Sliver } from "./Sliver";

export class SliverPersistentHeader extends Sliver {
    constructor(child: VisualNode, maxExtent: number, minExtent: number | null = null, pinned: boolean = false) {
        super();
        this.child = null!;
        this.maxExtent = 0;
        this.minExtent = 0;
        this.pinned = false;
        if (!(maxExtent >= 0)) throw $eq$exceptions$create(['System.ArgumentOutOfRangeException', 'System.ArgumentException', 'System.SystemException', 'System.Exception'], 'A header\'s extent is zero or more.', { paramName: 'maxExtent', actualValue: $eq$box(maxExtent, 'System.Single') });
        let min = minExtent ?? maxExtent;
        if (!(min >= 0)) throw $eq$exceptions$create(['System.ArgumentOutOfRangeException', 'System.ArgumentException', 'System.SystemException', 'System.Exception'], 'A header\'s extent is zero or more.', { paramName: 'minExtent', actualValue: $eq$box(minExtent, 'System.Single') });
        if (min > maxExtent) throw $eq$exceptions$create(['System.ArgumentOutOfRangeException', 'System.ArgumentException', 'System.SystemException', 'System.Exception'], 'A header collapses to an extent no greater than the one it occupies: its minExtent is at most its maxExtent.', { paramName: 'minExtent', actualValue: $eq$box(minExtent, 'System.Single') });
        this.child = child;
        this.maxExtent = maxExtent;
        this.minExtent = min;
        this.pinned = pinned;
    }

    child!: VisualNode;
    maxExtent!: number;
    minExtent!: number;
    pinned!: boolean;

    layout(constraints: SliverConstraints, _context: SliverContext) {
        return SliverPersistentHeader.geometryFor(this.maxExtent, this.minExtent, this.pinned, constraints);
    }

    build(constraints: SliverConstraints, context: SliverContext) {
        let geometry = this.layout(constraints, context);
        if (geometry.lastBuilt < geometry.firstBuilt) return SliverPersistentHeader.gap(this.maxExtent);
        return SliverPersistentHeader.hold(new Box(SliverPersistentHeader.extent(this.maxExtent), this.child), this.maxExtent, this.minExtent, this.pinned, constraints);
    }

    static geometryFor(maxExtent: number, minExtent: number, pinned: boolean, constraints: SliverConstraints) {
        if (pinned) {
            let paint = Math.min(Math.max(Math.fround(maxExtent - constraints.scrollOffset), minExtent), constraints.remainingPaintExtent);
            return new SliverGeometry(maxExtent, paint, 0, 0, minExtent);
        }
        let shown = $eq$num$clamp(Math.fround(maxExtent - constraints.scrollOffset), 0, constraints.remainingPaintExtent, 'single');
        if (constraints.remainingCacheExtent <= 0 || Math.fround(constraints.scrollOffset - constraints.cacheExtent) >= maxExtent) return new SliverGeometry(maxExtent, shown);
        return new SliverGeometry(maxExtent, shown, 0, 0);
    }

    static gap(maxExtent: number) {
        return maxExtent > 0 ? Spacer.fixed(Space.fromFloat(maxExtent)) : new Column();
    }

    static hold(held: VisualNode, maxExtent: number, minExtent: number, pinned: boolean, constraints: SliverConstraints) {
        let header = new Pinned(held, constraints.overlap, { collapseExtent: Math.fround(maxExtent - minExtent) });
        if (pinned) return header;
        return new Box(SliverPersistentHeader.extent(maxExtent), header);
    }

    static extent(maxExtent: number) {
        return new BoxStyle({ width: SizeValue.fill, height: SizeValue.fixed(maxExtent) });
    }

    toString(): string {
        return 'eQuantic.UI.Components.SliverPersistentHeader';
    }
}

