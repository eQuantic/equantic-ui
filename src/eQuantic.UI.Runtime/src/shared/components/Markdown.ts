import { $TypeRoleValue, Box, BoxStyle, BuildContext, Column, CornerRadii, EdgeInsets, Grid, GridTrack, MarkdownTheme, Row, SizeValue, StatelessComponent, Text, TextRun } from "../runtime-exports";
import { CodeBlock } from "./CodeBlock";
import { Divider } from "./Divider";
import { MarkdownBlock } from "./MarkdownBlock";
import { MarkdownParser$parse } from "./MarkdownParser$parse";
import { MarkdownRun } from "./MarkdownRun";
import { Mermaid } from "./Mermaid";
import { listAdd as $eq$collections$listAdd, listWalk as $eq$collections$listWalk } from "../../utils/list-version";
import { provideService as $eq$services$provide } from "../../utils/services";
import { withPatch as $eq$withPatch } from "../../utils/with-patch";
import { WebTextClipboard as $WebTextClipboard } from "../devices/text-clipboard";

export class Markdown extends StatelessComponent {
    static $typeId = 'eQuantic.UI.Components.Markdown';
    declare source: string;
    declare style: any;

    constructor(source?: any, style: any = null, props?: any) {
        super();
        this.source = source;
        this.style = style;
        if (props && typeof props === 'object') Object.assign(this, props);
    }

    build(context: BuildContext) {
        let theme = context.theme;
        let style = MarkdownTheme.merge(theme.markdown, this.style) ?? new MarkdownTheme();
        let blocks = MarkdownParser$parse(this.source);
        let column = new Column(style.blockGap ?? 14, 'start', 'stretch', false, null, null, { width: SizeValue.fill });
        for (const block of $eq$collections$listWalk(blocks)) column.add(Markdown.blockView(block, theme, style, context));
        return column;
    }

    static bodyRole(style: MarkdownTheme) {
        return style.body ?? 'bodyM';
    }

    static blockView(block: MarkdownBlock, theme: any, style: MarkdownTheme, context: BuildContext) {
        switch (block.kind) {
            case 'heading':
                {
                    let role: $TypeRoleValue = style.heading4 ?? 'label';
                    if (block.level === 1) role = style.heading1 ?? 'heading'; else if (block.level === 2) role = style.heading2 ?? 'title'; else if (block.level === 3) role = style.heading3 ?? 'titleSmall';
                    return new Box(new BoxStyle({ width: SizeValue.fill, padding: new EdgeInsets(0, block.level <= 2 ? style.headingSpace ?? 10 : style.subheadingSpace ?? 6, 0, 0) }), new Text(block.text, role, style.headingColor ?? theme.textPrimary, 0, null, false, false, null, block.level, false, false, null, null, null, { key: block.id }));
                }
            case 'list':
                return Markdown.listView(block, theme, style);
            case 'code':
                if (block.lang === 'mermaid') return new Mermaid(block.raw);
                return new CodeBlock(block.raw, block.lang, { showLineNumbers: style.codeLineNumbers ?? false, inverse: style.codeInverse ?? false, onCopy: () => context.getService($eq$services$provide('ITextClipboard', () => new $WebTextClipboard(), 'singleton'))?.write(block.raw) });
            case 'quote':
                return new Box(new BoxStyle({ width: SizeValue.fill, padding: new EdgeInsets(style.quoteIndent ?? 16, style.quotePaddingY ?? 2, 0, style.quotePaddingY ?? 2), borderColor: style.quoteRuleColor ?? theme.borderStrong, borderWidth: style.quoteRuleWidth ?? 3, borderSides: 8 }), Markdown.paragraph(block.runs, theme, style));
            case 'table':
                return Markdown.tableView(block, theme, style);
            case 'rule':
                return new Divider();
            default:
                return Markdown.paragraph(block.runs, theme, style);
        }
    }

    static paragraph(runs: MarkdownRun[], theme: any, style: MarkdownTheme) {
        let body: $TypeRoleValue = Markdown.bodyRole(style);
        let prose = theme.type(body);
        let codeMax = style.inlineCodeMaxSize ?? 13.5;
        let codeSize = prose.size < codeMax ? prose.size : codeMax;
        let code = $eq$withPatch(prose.withSize(codeSize), { mono: true, tracking: 0 });
        let spans: TextRun[] = [];
        for (const run of $eq$collections$listWalk(runs)) {
            $eq$collections$listAdd(spans, $eq$withPatch(new TextRun(run.text), { mono: run.code, styleOverride: run.code ? code : null, color: run.code ? style.inlineCodeColor ?? theme.textPrimary : null, weight: run.bold ? 'bold' : null, italic: run.italic, destination: run.isLink ? run.href : null }));
        }
        return new Text('', body, style.bodyColor ?? theme.textSecondary, 0, null, false, false, null, 0, false, false, spans);
    }

    static listView(block: MarkdownBlock, theme: any, style: MarkdownTheme) {
        let indent = style.listIndent ?? 20;
        let list = new Column(style.listGap ?? 8, 'start', 'stretch', false, null, null, { width: SizeValue.fill, cross: 'start' });
        for (const item of $eq$collections$listWalk(block.items)) {
            let row = new Row(style.markerGap ?? 10, 'start', 'center', false, null, null, { width: SizeValue.fill, cross: 'start' });
            row.add(new Box(new BoxStyle({ padding: new EdgeInsets(Math.fround(Math.fround(item.depth) * indent), 0, 0, 0) }), new Text(item.marker, Markdown.bodyRole(style), style.markerColor ?? theme.textMuted, 1)));
            row.add(new Box(new BoxStyle({ width: SizeValue.fill }), Markdown.paragraph(item.runs, theme, style)));
            list.add(row);
        }
        return list;
    }

    static tableView(block: MarkdownBlock, theme: any, style: MarkdownTheme) {
        let paddingX = style.tableCellPaddingX ?? 14;
        let headerY = style.tableHeaderPaddingY ?? 10;
        let cellY = style.tableCellPaddingY ?? 11;
        let tracks: GridTrack[] = [];
        for (let i = 0; i < block.head.length; i = i + 1 | 0) $eq$collections$listAdd(tracks, GridTrack.flex(1));
        let rows = new Column(0, 'start', 'stretch', false, null, null, { width: SizeValue.fill });
        let head = new Grid(tracks, 0, null, { width: SizeValue.fill });
        for (const cell of $eq$collections$listWalk(block.head)) head.add(new Box(new BoxStyle({ padding: new EdgeInsets(paddingX, headerY, paddingX, headerY) }), Markdown.paragraph(cell.runs, theme, style)));
        rows.add(new Box(new BoxStyle({ width: SizeValue.fill, background: style.tableHeaderFill ?? theme.surfaceSubtle }), head));
        for (const row of $eq$collections$listWalk(block.rows)) {
            rows.add(new Divider());
            let grid = new Grid(tracks, 0, null, { width: SizeValue.fill });
            for (const cell of $eq$collections$listWalk(row.cells)) grid.add(new Box(new BoxStyle({ padding: new EdgeInsets(paddingX, cellY, paddingX, cellY) }), Markdown.paragraph(cell.runs, theme, style)));
            rows.add(grid);
        }
        return new Box(new BoxStyle({ width: SizeValue.fill, cornerRadius: new CornerRadii(style.tableRadius ?? 12), borderColor: style.tableBorderColor ?? theme.border, borderWidth: style.tableBorderWidth ?? 1, clip: true }), rows);
    }
}

