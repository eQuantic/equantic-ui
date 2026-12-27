import { Box, BoxStyle, Grid, GridTrack, SizeValue, VisualNode } from "../runtime-exports";
import { clamp as $eq$num$clamp } from "../../utils/clamp";
import { create as $eq$exceptions$create } from "../../utils/exceptions";
import { intDiv as $eq$num$intDiv } from "../../utils/overflow";
import { plain as $eq$text$plain } from "../../utils/plain-text";
import { SliverConstraints } from "./SliverConstraints";
import { SliverContext } from "./SliverContext";
import { SliverGeometry } from "./SliverGeometry";
import { SliverGridDelegate } from "./SliverGridDelegate";
import { SliverGridLayout } from "./SliverGridLayout";
import { SliverWindow } from "./SliverWindow";
import { Sliver } from "./Sliver";

export class SliverGrid extends Sliver {
    constructor(count: number, gridDelegate: SliverGridDelegate, itemBuilder: (value: number) => VisualNode) {
        super();
        this.count = 0;
        this.gridDelegate = null!;
        this.itemBuilder = null!;
        if (count < 0) throw $eq$exceptions$create(['System.ArgumentOutOfRangeException', 'System.ArgumentException', 'System.SystemException', 'System.Exception'], 'A grid holds no fewer than no tiles.', { paramName: 'count' });
        this.count = count;
        this.gridDelegate = gridDelegate;
        this.itemBuilder = itemBuilder;
    }

    count!: number;
    gridDelegate!: SliverGridDelegate;
    itemBuilder!: (value: number) => VisualNode;

    layout(constraints: SliverConstraints, context: SliverContext) {
        return this.layOut(this.layoutFor(constraints, context), constraints);
    }

    build(constraints: SliverConstraints, context: SliverContext) {
        let layout = this.layoutFor(constraints, context);
        let geometry = this.layOut(layout, constraints);
        if (geometry.lastBuilt < geometry.firstBuilt) return SliverWindow.empty(geometry.scrollExtent);
        let firstRow = $eq$num$intDiv(geometry.firstBuilt, layout.crossAxisCount);
        let lastRow = $eq$num$intDiv(geometry.lastBuilt, layout.crossAxisCount);
        let rows = new SliverWindow(Math.fround(Math.fround(firstRow) * layout.mainAxisStride));
        let tiles = new Grid(GridTrack.repeat(layout.crossAxisCount, GridTrack.flex()), layout.crossAxisSpacing, layout.mainAxisSpacing, { width: SizeValue.fill });
        for (let i = geometry.firstBuilt; i <= geometry.lastBuilt; i = i + 1 | 0) tiles.add(new Box(new BoxStyle({ width: SizeValue.fill, height: SizeValue.fixed(layout.childMainAxisExtent) }), this.itemBuilder(i)));
        rows.add(tiles);
        return rows.close(Math.fround(Math.fround((layout.rowsOf(this.count) - lastRow | 0) - 1 | 0) * layout.mainAxisStride));
    }

    layoutFor(constraints: SliverConstraints, context: SliverContext) {
        let layout = this.gridDelegate.getLayout(constraints, context);
        if (layout.crossAxisCount < 1) throw $eq$exceptions$create(['System.InvalidOperationException', 'System.SystemException', 'System.Exception'], `A SliverGrid's delegate answered ${$eq$text$plain(layout.crossAxisCount, 'int32')} columns, and a row holds one tile or more: ` + 'count at least one, however narrow the view.');
        if (layout.mainAxisStride < layout.childMainAxisExtent || layout.crossAxisStride < layout.childCrossAxisExtent) throw $eq$exceptions$create(['System.InvalidOperationException', 'System.SystemException', 'System.Exception'], 'A SliverGrid\'s delegate answered a stride shorter than its tile, and tiles do not overlap: a stride is the ' + 'tile\'s extent and the spacing after it.');
        return layout;
    }

    layOut(layout: SliverGridLayout, constraints: SliverConstraints) {
        let extent = layout.scrollExtentOf(this.count);
        let paint = $eq$num$clamp(Math.fround(extent - constraints.scrollOffset), 0, constraints.remainingPaintExtent, 'single');
        let from = Math.fround(constraints.scrollOffset - constraints.cacheExtent);
        let to = Math.fround(constraints.scrollOffset + constraints.remainingCacheExtent);
        if (this.count === 0 || layout.mainAxisStride <= 0 || constraints.crossAxisExtent <= 0 || constraints.remainingCacheExtent <= 0 || from >= extent) return new SliverGeometry(extent, paint);
        let lastOfAll = layout.rowsOf(this.count) - 1 | 0;
        let firstRow = Math.min(lastOfAll, layout.rowAt(Math.max(0, from)));
        let lastRow = Math.min(lastOfAll, layout.rowAt(Math.fround(Math.min(extent, to) - Math.fround(0.001))));
        return new SliverGeometry(extent, paint, layout.firstIndexOfRow(firstRow), Math.min(this.count - 1 | 0, layout.firstIndexOfRow(lastRow + 1 | 0) - 1 | 0));
    }

    toString(): string {
        return 'eQuantic.UI.Components.SliverGrid';
    }
}

