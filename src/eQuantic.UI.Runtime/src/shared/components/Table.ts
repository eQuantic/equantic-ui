import { $eq, Box, BoxStyle, BuildContext, Column, ContentStyle, EdgeInsets, Grid, GridTrack, SizeValue, StatelessComponent, StyleDiff, TableTheme, Text, VisualNode } from "../runtime-exports";
import { Divider } from "./Divider";
import { Memo } from "./Memo";

export class Table extends StatelessComponent {
    static $typeId = 'eQuantic.UI.Components.Table';
    static _hairline: Divider = new Divider();
    declare columns: string[];
    declare rows: string[][];
    declare headerBuilder: ((value: number) => VisualNode) | null;
    declare cellBuilder: ((arg1: number, arg2: number) => VisualNode) | null;
    declare style: any;
    declare rowKey: ((value: number) => string) | null;
    declare rowValue: ((value: number) => any) | null;

    constructor(columns?: any, rows?: any, headerBuilder: any = null, cellBuilder: any = null, style: any = null, rowKey: any = null, rowValue: any = null, props?: any) {
        super();
        this.columns = columns;
        this.rows = rows;
        this.headerBuilder = headerBuilder;
        this.cellBuilder = cellBuilder;
        this.style = style;
        this.rowKey = rowKey;
        this.rowValue = rowValue;
        if (props && typeof props === 'object') Object.assign(this, props);
    }

    build(context: BuildContext) {
        let theme = context.theme;
        let tracks = GridTrack.repeat($eq.collections.count(this.columns), GridTrack.flex());
        let slot = TableTheme.merge(theme.table, this.style);
        let gap = slot?.columnGap ?? 12;
        let header = new Grid(tracks, gap, null, { width: SizeValue.fill });
        let headerColor = slot?.tableHeaderColor ?? theme.textSecondary;
        for (let c = 0; c < $eq.collections.count(this.columns); c = c + 1 | 0) {
            let heading: any; 
            header.add((heading = this.headerBuilder) != null ? new Box(new BoxStyle({ foreground: headerColor, content: new ContentStyle({ role: 'label', maxLines: 1 }) }), heading(c)) : new Text($eq.collections.item(this.columns, c), 'label', headerColor, 1));
        }
        let table = new Column(0, 'start', 'stretch', false, null, null, { width: SizeValue.fill });
        table.add(new Box(new BoxStyle({ width: SizeValue.fill, padding: this.cellPadding(slot), borderWidth: 0 }), header));
        table.add(Table._hairline);
        for (let r = 0; r < $eq.collections.count(this.rows); r = r + 1 | 0) {
            let at = r;
            let key = this.rowKey?.(at) ?? null;
            let value: any; 
            table.add((value = this.rowValue) != null ? new Memo([value(at), $eq.collections.count(this.columns), this.style], () => this.rowAt(at, null, theme, slot), { key: key }) : this.rowAt(at, key, theme, slot));
            if (r < ($eq.collections.count(this.rows) - 1 | 0)) table.add(Table._hairline);
        }
        return table;
    }

    rowAt(r: number, key: string | null, theme: any, slot: any) {
        let row = new Grid(GridTrack.repeat($eq.collections.count(this.columns), GridTrack.flex()), slot?.columnGap ?? 12, null, { width: SizeValue.fill });
        let cells = $eq.collections.item(this.rows, r);
        for (let c = 0; c < $eq.collections.count(this.columns); c = c + 1 | 0) {
            let cell: any; 
            row.add((cell = this.cellBuilder) != null ? new Box(new BoxStyle({ content: new ContentStyle({ role: 'bodyM', maxLines: 1 }) }), cell(r, c)) : new Text(c < $eq.collections.count(cells) ? $eq.collections.item(cells, c) : '', 'bodyM', null, 1));
        }
        return new Box(new BoxStyle({ width: SizeValue.fill, minHeight: slot?.rowMinHeight ?? 44, padding: this.cellPadding(slot), hover: new StyleDiff({ background: slot?.hoverFill ?? theme.surfaceSubtle }) }), row, { key: key } as any);
    }

    cellPadding(slot: any) {
        return EdgeInsets.symmetric(slot?.cellPaddingX ?? 12, slot?.cellPaddingY ?? 8);
    }
}

