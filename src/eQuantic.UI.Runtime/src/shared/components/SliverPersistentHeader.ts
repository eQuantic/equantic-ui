import { $eq, Box, BoxStyle, Column, Pinned, SizeValue, SliverConstraints, SliverContext, SliverGeometry, Spacer, VisualNode } from "../runtime-exports";
import { Sliver } from "./Sliver";

export class SliverPersistentHeader extends Sliver {
    constructor(child: VisualNode, maxExtent: number, minExtent: number | null = null, pinned: boolean = false) {
        super();
        this.child = null!;
        this.maxExtent = 0;
        this.minExtent = 0;
        this.pinned = false;
        if (!(maxExtent >= 0)) throw $eq.exceptions.create(['System.ArgumentOutOfRangeException', 'System.ArgumentException', 'System.SystemException', 'System.Exception'], 'A header\'s extent is zero or more.', { paramName: 'maxExtent', actualValue: $eq.box(maxExtent, 'System.Single') });
        let min = minExtent ?? maxExtent;
        if (!(min >= 0)) throw $eq.exceptions.create(['System.ArgumentOutOfRangeException', 'System.ArgumentException', 'System.SystemException', 'System.Exception'], 'A header\'s extent is zero or more.', { paramName: 'minExtent', actualValue: $eq.box(minExtent, 'System.Single') });
        if (min > maxExtent) throw $eq.exceptions.create(['System.ArgumentOutOfRangeException', 'System.ArgumentException', 'System.SystemException', 'System.Exception'], 'A header collapses to an extent no greater than the one it occupies: its minExtent is at most its maxExtent.', { paramName: 'minExtent', actualValue: $eq.box(minExtent, 'System.Single') });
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
        if (this.pinned) {
            let paint = Math.min(Math.max(Math.fround(this.maxExtent - constraints.scrollOffset), this.minExtent), constraints.remainingPaintExtent);
            return new SliverGeometry(this.maxExtent, paint, 0, 0, this.minExtent);
        }
        let shown = $eq.num.clamp(Math.fround(this.maxExtent - constraints.scrollOffset), 0, constraints.remainingPaintExtent, 'single');
        if (constraints.remainingCacheExtent <= 0 || Math.fround(constraints.scrollOffset - constraints.cacheExtent) >= this.maxExtent) return new SliverGeometry(this.maxExtent, shown);
        return new SliverGeometry(this.maxExtent, shown, 0, 0);
    }

    build(constraints: SliverConstraints, context: SliverContext) {
        let geometry = this.layout(constraints, context);
        if (geometry.lastBuilt < geometry.firstBuilt) return this.maxExtent > 0 ? Spacer.fixed(this.maxExtent) : new Column();
        let extent = new BoxStyle({ width: SizeValue.fill, height: SizeValue.fixed(this.maxExtent) });
        let header = new Pinned(new Box(extent, this.child), constraints.overlap, { collapseExtent: Math.fround(this.maxExtent - this.minExtent) });
        if (this.pinned) return header;
        return new Box(extent, header);
    }

    toString(): string {
        return 'eQuantic.UI.Components.SliverPersistentHeader';
    }
}

