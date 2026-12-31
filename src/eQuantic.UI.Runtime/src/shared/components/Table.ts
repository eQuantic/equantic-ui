import { Box, BoxStyle, BuildContext, Column, ContentStyle, EdgeInsets, Grid, GridTrack, Row, SizeValue, Space, StatelessComponent, StyleDiff, TableTheme, Text, VisualNode } from "../runtime-exports";
import { Divider } from "./Divider";
import { Memo } from "./Memo";
import { count as $eq$collections$count, item as $eq$collections$item } from "../../utils/collections";
import { typeInitialization as $eq$exceptions$typeInitialization } from "../../utils/exceptions";
import { held as $eq$held } from "../../utils/marks";
import { tupleText as $eq$text$tuple } from "../../utils/plain-text";

export class Table extends StatelessComponent {
    static $typeId = 'eQuantic.UI.Components.Table';
    declare columns: string[];
    declare rows: string[][];
    declare headerBuilder: ((value: number) => VisualNode) | null;
    declare cellBuilder: ((arg1: number, arg2: number) => VisualNode) | null;
    declare style: any;
    declare rowKey: ((value: number) => string) | null;
    declare rowValue: ((value: number) => any) | null;
    static $slots: any = null;
    static $failure: any = null;

    static $init(): any {
        if (Table.$slots === null) {
            if (Table.$failure !== null) throw Table.$failure;
            let $slots: any = Table.$slots = {};
            try {
                $slots.hairline = null;
                $slots.hairline = new Divider();
            } catch ($error) {
                Table.$slots = null;
                throw Table.$failure = $eq$exceptions$typeInitialization('eQuantic.UI.Components.Table', $error);
            }
        }
        return Table.$slots;
    }

    static get hairline(): Divider {
        return Table.$init().hairline;
    }

    static set hairline(value: Divider) {
        Table.$init().hairline = value;
    }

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
        let tracks = GridTrack.repeat($eq$collections$count(this.columns), GridTrack.flex());
        let slot = TableTheme.merge(theme.table, this.style);
        let gap = slot?.columnGap ?? 12;
        let header = new Grid(tracks, gap, null, { width: SizeValue.fill });
        let headerColor = slot?.tableHeaderColor ?? theme.textSecondary;
        for (let c = 0; c < $eq$collections$count(this.columns); c = c + 1 | 0) {
            let heading: any; 
            header.add((heading = this.headerBuilder) != null ? Table.item(heading(c)) : new Text($eq$collections$item(this.columns, c), 'label', headerColor, 1));
        }
        let table = new Column(0, 'start', 'stretch', false, null, null, { width: SizeValue.fill });
        table.add(new Box(new BoxStyle({ width: SizeValue.fill, padding: Table.cellPadding(slot), foreground: headerColor, content: new ContentStyle({ role: 'label', maxLines: 1 }) }), header));
        table.add(Table.hairline);
        for (let r = 0; r < $eq$collections$count(this.rows); r = r + 1 | 0) {
            let at = r;
            let key = (this.rowKey?.(at) ?? null);
            let value: any; 
            table.add((value = this.rowValue) != null ? new Memo($eq$held([value(at), $eq$collections$count(this.columns), this.style], ($v: any) => $eq$text$tuple($v, [null, 'int32'])), () => this.rowAt(at, null, theme, slot), { key: key }) : this.rowAt(at, key, theme, slot));
            if (r < ($eq$collections$count(this.rows) - 1 | 0)) table.add(Table.hairline);
        }
        return table;
    }

    rowAt(r: number, key: any, theme: any, slot: any) {
        let row = new Grid(GridTrack.repeat($eq$collections$count(this.columns), GridTrack.flex()), slot?.columnGap ?? 12, null, { width: SizeValue.fill });
        let cells = $eq$collections$item(this.rows, r);
        for (let c = 0; c < $eq$collections$count(this.columns); c = c + 1 | 0) {
            let cell: any; 
            row.add((cell = this.cellBuilder) != null ? Table.item(cell(r, c)) : new Text(c < $eq$collections$count(cells) ? $eq$collections$item(cells, c) : '', 'bodyM', null, 1));
        }
        return new Box(new BoxStyle({ width: SizeValue.fill, minHeight: slot?.rowMinHeight ?? 44, padding: Table.cellPadding(slot), hover: new StyleDiff({ background: slot?.hoverFill ?? theme.surfaceSubtle }), content: new ContentStyle({ role: 'bodyM', maxLines: 1 }) }), Table.middle(row), { key: key });
    }

    static cellPadding(slot: any) {
        return EdgeInsets.symmetric(Space.fromFloat(slot?.cellPaddingX ?? 12), Space.fromFloat(slot?.cellPaddingY ?? 8));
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

