import { $eq, Box, BoxStyle, BuildContext, Column, ContentStyle, EdgeInsets, Grid, GridTrack, Row, SizeValue, StatelessComponent, StyleDiff, TableTheme, Text, VisualNode } from "../runtime-exports";
import { Divider } from "./Divider";

export class Table extends StatelessComponent {
    static $typeId = 'eQuantic.UI.Components.Table';
    declare columns: string[];
    declare rows: string[][];
    declare headerBuilder: ((value: number) => VisualNode) | null;
    declare cellBuilder: ((arg1: number, arg2: number) => VisualNode) | null;
    declare style: any;

    constructor(columns?: any, rows?: any, headerBuilder: any = null, cellBuilder: any = null, style: any = null, props?: any) {
        super();
        this.columns = columns;
        this.rows = rows;
        this.headerBuilder = headerBuilder;
        this.cellBuilder = cellBuilder;
        this.style = style;
        if (props && typeof props === 'object') Object.assign(this, props);
    }

    build(context: BuildContext) {
        let theme = context.theme;
        let tracks = GridTrack.repeat($eq.collections.count(this.columns), GridTrack.flex());
        let slot = TableTheme.merge(theme.table, this.style);
        let gap = slot?.columnGap ?? 12;
        let padding = EdgeInsets.symmetric(slot?.cellPaddingX ?? 12, slot?.cellPaddingY ?? 8);
        let header = new Grid(tracks, gap, null, { width: SizeValue.fill });
        let headerColor = slot?.tableHeaderColor ?? theme.textSecondary;
        for (let c = 0; c < $eq.collections.count(this.columns); c = c + 1 | 0) {
            let heading: any; 
            header.add((heading = this.headerBuilder) != null ? Table.item(heading(c)) : new Text($eq.collections.item(this.columns, c), 'label', headerColor, 1));
        }
        let table = new Column(0, 'start', 'stretch', false, null, null, { width: SizeValue.fill });
        table.add(new Box(new BoxStyle({ width: SizeValue.fill, padding: padding, borderWidth: 0, foreground: headerColor, content: new ContentStyle({ role: 'label', maxLines: 1 }) }), header));
        table.add(new Divider());
        for (let r = 0; r < $eq.collections.count(this.rows); r = r + 1 | 0) {
            let row = new Grid(tracks, gap, null, { width: SizeValue.fill });
            let cells = $eq.collections.item(this.rows, r);
            for (let c = 0; c < $eq.collections.count(this.columns); c = c + 1 | 0) {
                let cell: any; 
                row.add((cell = this.cellBuilder) != null ? Table.item(cell(r, c)) : new Text(c < $eq.collections.count(cells) ? $eq.collections.item(cells, c) : '', 'bodyM', null, 1));
            }
            table.add(new Box(new BoxStyle({ width: SizeValue.fill, minHeight: slot?.rowMinHeight ?? 44, padding: padding, hover: new StyleDiff({ background: slot?.hoverFill ?? theme.surfaceSubtle }), content: new ContentStyle({ role: 'bodyM', maxLines: 1 }) }), Table.middle(row)));
            if (r < ($eq.collections.count(this.rows) - 1 | 0)) table.add(new Divider());
        }
        return table;
    }

    static item(content: VisualNode) {
        return (content instanceof Text && content.gradient == null && !((content.maxLines != null && content.maxLines > 1))) ? content : new Box(new BoxStyle(), content);
    }

    static middle(cells: Grid) {
        let line = new Row(0, 'start', 'center', false, null, null, { width: SizeValue.fill, height: SizeValue.fill, cross: 'center' });
        line.add(cells);
        return line;
    }
}

