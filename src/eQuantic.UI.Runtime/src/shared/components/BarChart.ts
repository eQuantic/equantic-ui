import { Border, Box, BoxStyle, BuildContext, Column, CornerRadii, EdgeInsets, Flexible, GridTrack, Point, Positioned, Pressable, Rect, Row, SizeValue, Space, Stack, StatefulComponent, Text, UiComponent, VisualNode } from "../runtime-exports";
import { BarChartLayout$hitTest } from "./BarChartLayout$hitTest";
import { BarChartLayout$solve } from "./BarChartLayout$solve";
import { BarChartLayout$tickOffset } from "./BarChartLayout$tickOffset";
import { BarChartLayout$ticks } from "./BarChartLayout$ticks";
import { Button } from "./Button";
import { CategoryAxis } from "./CategoryAxis";
import { ChartSeries } from "./ChartSeries";
import { DataColumn } from "./DataColumn";
import { DataRow } from "./DataRow";
import { DataTable } from "./DataTable";
import { SdkStrings } from "./SdkStrings";
import { ValueAxis } from "./ValueAxis";
import { ValueTicks } from "./ValueTicks";
import { count as $eq$collections$count, item as $eq$collections$item } from "../../utils/collections";
import { boundDelegate as $eq$delegates$bound } from "../../utils/delegates";
import { listAdd as $eq$collections$listAdd, listSet as $eq$collections$listSet, sequenceWalk as $eq$collections$sequenceWalk } from "../../utils/list-version";
import { held as $eq$held } from "../../utils/marks";
import { Canvas } from "../canvas-node";
import { CanvasPointer } from "../canvas-node";

export class BarChart extends StatefulComponent {
    static $typeId = 'eQuantic.UI.Charts.BarChart';
    static minValueAxisWidth: number = 48;
    static captionCharWidth: number = 7;
    static categoryAxisWidth: number = 96;
    static defaultPlotHeight: number = 240;
    _series: ChartSeries[];
    _categories: CategoryAxis;
    _values: ValueAxis;
    _layout: string = 'grouped';
    _orientation: string = 'vertical';
    _title: any = null;
    _subtitle: any = null;
    _plotHeight: number = 0;
    _hidden: boolean[];
    _hover: number = -1;
    _pointerX: number = 0;
    _pointerY: number = 0;
    _table: boolean = false;
    _geometry: any = null;
    _theme: any = null;

    constructor(series?: any, categories?: any, values: any = null, layout: any = 'grouped', orientation: any = 'vertical', title: any = null, subtitle: any = null, plotHeight: any = BarChart.defaultPlotHeight, props?: any) {
        super();
        this._series = series;
        this._categories = categories;
        this._values = values ?? new ValueAxis();
        this._layout = layout;
        this._orientation = orientation;
        this._title = title;
        this._subtitle = subtitle;
        this._plotHeight = plotHeight;
        this._hidden = BarChart.hidden($eq$collections$count(series));
        if (props && typeof props === 'object') Object.assign(this, props);
    }

    build(context: BuildContext) {
        let theme = context.theme;
        this._theme = theme;
        let root = new Column(8, 'start', 'stretch', false, null, null, { width: SizeValue.fill });
        if (this._title != null) root.add(new Text(this._title, 'title', theme.textPrimary, 1));
        if (this._subtitle != null) root.add(new Text(this._subtitle, 'caption', theme.textMuted, 2));
        if ($eq$collections$count(this._series) > 1) root.add(this.legend(theme));
        root.add(this._table ? BarChart.table(this._series, this._categories, this._values, theme) : this.plot(context));
        root.add(this.footer());
        return root;
    }

    adoptConfig(next: UiComponent) {
        let fresh: any; 
        if (!((next instanceof BarChart && (fresh = next, true)))) return;
        let reshaped = $eq$collections$count(fresh._series) !== $eq$collections$count(this._series) || $eq$collections$count(fresh._categories.categories) !== $eq$collections$count(this._categories.categories);
        this._series = fresh._series;
        this._categories = fresh._categories;
        this._values = fresh._values;
        this._layout = fresh._layout;
        this._orientation = fresh._orientation;
        this._title = fresh._title;
        this._subtitle = fresh._subtitle;
        this._plotHeight = fresh._plotHeight;
        if (this._hidden.length !== $eq$collections$count(this._series)) this._hidden = BarChart.hidden($eq$collections$count(this._series));
        if (reshaped) this._hover = -1;
    }

    static table(series: ChartSeries[], categories: CategoryAxis, values: ValueAxis, theme: any) {
        let columns: DataColumn[] = [];
        $eq$collections$listAdd(columns, new DataColumn(categories.title ?? '', GridTrack.flex(2)));
        for (const s of $eq$collections$sequenceWalk(series)) $eq$collections$listAdd(columns, new DataColumn(s.name, GridTrack.flex(1), 'end'));
        let rows: DataRow[] = [];
        for (let c = 0; c < $eq$collections$count(categories.categories); c = c + 1 | 0) {
            let cells: VisualNode[] = [];
            $eq$collections$listAdd(cells, new Text($eq$collections$item(categories.categories, c), 'bodyM', theme.textPrimary, 1));
            for (const s of $eq$collections$sequenceWalk(series)) {
                $eq$collections$listAdd(cells, new Text(values.label(s.at(c)), 'bodyM', theme.textPrimary, 1, 'end', false, true));
            }
            $eq$collections$listAdd(rows, new DataRow($eq$collections$item(categories.categories, c), $eq$held(cells, 'System.Collections.Generic.List`1[eQuantic.UI.Primitives.VisualNode]')));
        }
        return new DataTable(columns, rows);
    }

    static hidden(count: number) {
        let hidden: boolean[] = [];
        for (let i = 0; i < count; i = i + 1 | 0) $eq$collections$listAdd(hidden, false);
        return hidden;
    }

    visible() {
        let visible: boolean[] = [];
        for (let i = 0; i < this._hidden.length; i = i + 1 | 0) $eq$collections$listAdd(visible, !this._hidden[i]);
        return visible;
    }

    seriesColor(theme: any, index: number) {
        return theme.data.seriesColor($eq$collections$item(this._series, index).slotAt(index));
    }

    legend(theme: any) {
        let row = new Row(12, 'start', 'center', true, 4);
        for (let i = 0; i < $eq$collections$count(this._series); i = i + 1 | 0) {
            let index = i;
            let hidden = this._hidden[i];
            let swatch = new Box(new BoxStyle({ width: SizeValue.fixed(12), height: SizeValue.fixed(12), background: hidden ? theme.border : this.seriesColor(theme, i), cornerRadius: new CornerRadii(2) }));
            let entry = new Row(4, 'start', 'center');
            entry.add(swatch);
            entry.add(new Text($eq$collections$item(this._series, i).name, 'labelSmall', hidden ? theme.textMuted : theme.textSecondary, 1));
            row.add(new Pressable(entry, () => this.setState(() => this.isolate(index)), $eq$collections$item(this._series, i).name));
        }
        return row;
    }

    isolate(index: number) {
        let isolated = !this._hidden[index];
        for (let i = 0; i < this._hidden.length; i = i + 1 | 0) {
            if (i !== index && !this._hidden[i]) isolated = false;
        }
        for (let i = 0; i < this._hidden.length; i = i + 1 | 0) $eq$collections$listSet(this._hidden, i, !isolated && i !== index);
        this._hover = -1;
    }

    static valueBandWidth(axis: ValueAxis, ticks: ValueTicks) {
        let longest = 0;
        for (let i = 0; i < ticks.count; i = i + 1 | 0) {
            let length = axis.label(ticks.at(i)).length;
            if (length > longest) longest = length;
        }
        return Math.max(BarChart.minValueAxisWidth, Math.fround(Math.fround(Math.fround(longest) * BarChart.captionCharWidth) + 8));
    }

    plot(context: BuildContext) {
        let theme = context.theme;
        let vertical = this._orientation === 'vertical';
        let canvas = new Canvas($eq$delegates$bound(this, this.draw), SizeValue.fill, SizeValue.fill, { label: this._title, onPointerMove: $eq$delegates$bound(this, this.pointer), onPointerLeave: () => {
            if (this._hover >= 0) this.setState(() => this._hover = -1);
        } });
        let stack = new Stack('topStart', { width: SizeValue.fill, height: SizeValue.fixed(this._plotHeight) });
        stack.add(canvas);
        let tooltip = this.tooltip(theme);
        if (tooltip != null) stack.add(tooltip);
        let column = new Column(4, 'start', 'stretch', false, null, null, { width: SizeValue.fill });
        let plotRow = new Row(undefined, 'start', 'stretch');
        let axisRow = new Row(undefined, 'start', 'start');
        if (vertical) {
            let ticks = BarChartLayout$ticks(this._series, this.visible(), $eq$collections$count(this._categories.categories), this._layout, this._values);
            let band = BarChart.valueBandWidth(this._values, ticks);
            plotRow.add(this.valueLabelsBeside(context, ticks, band));
            plotRow.add(new Flexible(stack));
            axisRow.add(new Box(new BoxStyle({ width: SizeValue.fixed(band) })));
            axisRow.add(new Flexible(this.categoryLabelsBelow(theme)));
        } else {
            plotRow.add(this.categoryLabelsBeside(context));
            plotRow.add(new Flexible(stack));
            axisRow.add(new Box(new BoxStyle({ width: SizeValue.fixed(BarChart.categoryAxisWidth) })));
            axisRow.add(new Flexible(this.valueLabelsBelow(theme)));
        }
        column.add(plotRow);
        column.add(axisRow);
        if (this._values.title != null || this._categories.title != null) column.add(this.axisTitles(theme, vertical));
        return column;
    }

    valueLabelsBeside(context: BuildContext, ticks: ValueTicks, band: number) {
        let theme = context.theme;
        let lineHeight = theme.type('caption').scaledLineHeight(context.typeScale);
        let stack = new Stack('topStart', { width: SizeValue.fixed(band), height: SizeValue.fixed(this._plotHeight) });
        for (let i = 0; i < ticks.count; i = i + 1 | 0) {
            let y = Math.fround(this._plotHeight - BarChartLayout$tickOffset(ticks, i, this._plotHeight));
            let label = new Box(new BoxStyle({ width: SizeValue.fixed(Math.fround(band - 4)) }), new Text(this._values.label(ticks.at(i)), 'caption', theme.textMuted, 1, 'end', false, true));
            stack.add(new Positioned(label, Math.fround(y - Math.fround(lineHeight / 2)), null, null, 0));
        }
        return stack;
    }

    categoryLabelsBelow(theme: any) {
        let row = new Row();
        for (const name of $eq$collections$sequenceWalk(this._categories.categories)) {
            row.add(new Flexible(new Text(name, 'caption', theme.textMuted, 1, 'center')));
        }
        return row;
    }

    categoryLabelsBeside(context: BuildContext) {
        let theme = context.theme;
        let count = $eq$collections$count(this._categories.categories);
        let slot = count === 0 ? this._plotHeight : Math.fround(this._plotHeight / Math.fround(count));
        let lineHeight = theme.type('caption').scaledLineHeight(context.typeScale);
        let stack = new Stack('topStart', { width: SizeValue.fixed(BarChart.categoryAxisWidth), height: SizeValue.fixed(this._plotHeight) });
        for (let c = 0; c < count; c = c + 1 | 0) {
            let label = new Box(new BoxStyle({ width: SizeValue.fixed(Math.fround(BarChart.categoryAxisWidth - 8)) }), new Text($eq$collections$item(this._categories.categories, c), 'caption', theme.textMuted, 1, 'end'));
            stack.add(new Positioned(label, Math.fround(Math.fround(Math.fround(Math.fround(c) * slot) + Math.fround(slot / 2)) - Math.fround(lineHeight / 2)), null, null, 0));
        }
        return stack;
    }

    valueLabelsBelow(theme: any) {
        let ticks = BarChartLayout$ticks(this._series, this.visible(), $eq$collections$count(this._categories.categories), this._layout, this._values);
        let row = new Row(undefined, 'spaceBetween');
        for (let i = 0; i < ticks.count; i = i + 1 | 0) {
            row.add(new Text(this._values.label(ticks.at(i)), 'caption', theme.textMuted, 1, null, false, true));
        }
        return row;
    }

    axisTitles(theme: any, vertical: boolean) {
        let row = new Row(undefined, 'spaceBetween', 'center');
        let start = vertical ? this._values.title : this._categories.title;
        let end = vertical ? this._categories.title : this._values.title;
        row.add(new Text(start ?? '', 'labelSmall', theme.textSecondary, 1));
        row.add(new Text(end ?? '', 'labelSmall', theme.textSecondary, 1));
        return row;
    }

    draw(p: any) {
        let theme = this._theme;
        if (theme == null) return;
        let vertical = this._orientation === 'vertical';
        let geometry = BarChartLayout$solve(this._series, this.visible(), $eq$collections$count(this._categories.categories), this._layout, this._orientation, this._values, p.size.width, p.size.height);
        this._geometry = geometry;
        for (let i = 0; i < geometry.ticks.count; i = i + 1 | 0) {
            let at = geometry.tickPosition(i);
            if (vertical) p.line(new Point(0, at), new Point(p.size.width, at), theme.border, 1); else p.line(new Point(at, 0), new Point(at, p.size.height), theme.border, 1);
        }
        if (vertical) p.line(new Point(0, geometry.baseline), new Point(p.size.width, geometry.baseline), theme.borderStrong, 1); else p.line(new Point(geometry.baseline, 0), new Point(geometry.baseline, p.size.height), theme.borderStrong, 1);
        for (let i = 0; i < $eq$collections$count(geometry.bars); i = i + 1 | 0) {
            let b = $eq$collections$item(geometry.bars, i);
            if (b.box.isEmpty) continue;
            let color = this.seriesColor(theme, b.series);
            if (i === this._hover) color = color.withOpacity(Math.fround(0.8));
            if (!b.dataEnd) {
                p.fillRect(b.box, color, 0);
                continue;
            }
            let radius = Math.min(4, Math.fround(Math.min(b.box.width, b.box.height) / 2));
            p.fillRect(b.box, color, radius);
            if (vertical) {
                let half = Math.fround(b.box.height / 2);
                if (b.negative) p.fillRect(new Rect(b.box.x, b.box.y, b.box.width, half), color, 0); else p.fillRect(new Rect(b.box.x, Math.fround(b.box.y + half), b.box.width, half), color, 0);
            } else {
                let half = Math.fround(b.box.width / 2);
                if (b.negative) p.fillRect(new Rect(Math.fround(b.box.x + half), b.box.y, half, b.box.height), color, 0); else p.fillRect(new Rect(b.box.x, b.box.y, half, b.box.height), color, 0);
            }
        }
    }

    pointer(pointer: CanvasPointer) {
        let geometry = this._geometry;
        if (geometry == null) return;
        let hit = BarChartLayout$hitTest(geometry, pointer.x, pointer.y);
        if (hit < 0 && this._hover < 0) return;
        this.setState(() => {
            this._hover = hit;
            this._pointerX = pointer.x;
            this._pointerY = pointer.y;
        });
    }

    tooltip(theme: any) {
        let geometry = this._geometry;
        if (this._hover < 0 || geometry == null || this._hover >= $eq$collections$count(geometry.bars)) return null;
        let bar = $eq$collections$item(geometry.bars, this._hover);
        let series = $eq$collections$item(this._series, bar.series);
        let card = new Column(4);
        card.add(new Text($eq$collections$item(this._categories.categories, bar.category), 'caption', theme.textMuted, 1));
        let line = new Row(8, 'start', 'center');
        line.add(new Box(new BoxStyle({ width: SizeValue.fixed(8), height: SizeValue.fixed(8), background: this.seriesColor(theme, bar.series), cornerRadius: new CornerRadii(2) })));
        line.add(new Text(this._values.label(series.at(bar.category)), 'label', theme.textPrimary, 1, null, false, true));
        line.add(new Text(series.name, 'caption', theme.textSecondary, 1));
        card.add(line);
        let box = new Box(new BoxStyle({ background: theme.surface, border: new Border(1, theme.border), cornerRadius: new CornerRadii(theme.shape('small')), padding: EdgeInsets.symmetric(Space.fromFloat(8), Space.fromFloat(4)) }), card);
        let left = this._pointerX < Math.fround(geometry.width / 2);
        let above = this._pointerY < Math.fround(geometry.height / 2);
        return new Positioned(box, above ? Space.fromFloat(Math.fround(this._pointerY + 12)) : null, left ? null : Space.fromFloat(Math.fround(Math.fround(geometry.width - this._pointerX) + 12)), above ? null : Space.fromFloat(Math.fround(Math.fround(geometry.height - this._pointerY) + 12)), left ? Space.fromFloat(Math.fround(this._pointerX + 12)) : null);
    }

    footer() {
        let row = new Row(undefined, 'end');
        row.add(new Button(VisualNode.fromString(this._table ? SdkStrings.showAsChart : SdkStrings.showAsTable), 'ghost', 'small', () => this.setState(() => this._table = !this._table)));
        return row;
    }
}

