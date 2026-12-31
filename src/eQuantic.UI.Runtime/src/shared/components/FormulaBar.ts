import { $SheetEntryProblemValue, $TypeRoleValue, Anchored, Box, BoxStyle, BuildContext, Column, EdgeInsets, Point, Rect, Size, SizeValue, Space, SurfaceRoom, Text, TypeStyle, VisualNode } from "../runtime-exports";
import { CodeBlock } from "./CodeBlock";
import { CodeDocument } from "./CodeDocument";
import { CodeGrid } from "./CodeGrid";
import { CodeOffers } from "./CodeOffers";
import { EntryDecorator } from "./EntryDecorator";
import { EntryLines } from "./EntryLines";
import { SdkStrings } from "./SdkStrings";
import { SheetPalette } from "./SheetPalette";
import { SheetView } from "./SheetView";
import { count as $eq$collections$count, item as $eq$collections$item } from "../../utils/collections";
import { listCapacity as $eq$collections$listCapacity } from "../../utils/list";
import { listAdd as $eq$collections$listAdd, listWalk as $eq$collections$listWalk } from "../../utils/list-version";
import { split as $eq$text$split } from "../../utils/string-split";

export class FormulaBar extends SheetView {
    static $typeId = 'eQuantic.UI.Spreadsheets.FormulaBar';
    static barType: $TypeRoleValue = 'bodyM';
    _config: FormulaBar;
    _decorator: EntryDecorator;
    declare _offers: CodeOffers;

    static get padding() {
        return EdgeInsets.symmetric(Space.fromFloat(8), Space.fromFloat(5));
    }

    declare width: SizeValue;

    get offering() {
        return this.controller.formulaBar.holdsTheCaret && (this.controller.entry.completion.isOpen || this.controller.entry.signatureHelp.isOpen);
    }

    constructor(controller?: any, props?: any) {
        const $$_offers: CodeOffers = new CodeOffers();
        const $$width: SizeValue = SizeValue.fill;
        super(controller);
        if (this._offers === undefined) this._offers = $$_offers;
        if (this.width === undefined) this.width = $$width;
        this._config = this;
        this._decorator = new EntryDecorator(this.rebuild, () => this.offering);
        if (props && typeof props === 'object') Object.assign(this, props);
    }

    build(context: BuildContext) {
        let theme = context.theme;
        let palette = SheetPalette.of(theme);
        let type = theme.type(FormulaBar.barType);
        let padding = FormulaBar.padding;
        let insets = padding.resolve(theme.spacing);
        let measure = (text: string) => context.measureText(text, type);
        let bar = this.controller.formulaBar;
        bar.grid = new CodeGrid(new Point(insets.start, insets.top), new Size(Math.max(measure(' '), 4), type.lineHeight), undefined, measure);
        let editing = this.controller.editing;
        let lines = editing ? FormulaBar.lines(this.controller.entry.document) : [...$eq$text$split(this.controller.document.entered(this.controller.activeCell), '\n')];
        let widest = 0;
        for (const line of $eq$collections$listWalk(lines)) widest = Math.max(widest, measure(line));
        let height = Math.fround(Math.fround(Math.fround(Math.max(1, lines.length)) * type.lineHeight) + insets.vertical);
        let text = editing ? new EntryLines(this.controller.entry, bar.grid, Point.zero, FormulaBar.barType, palette, bar.holdsTheCaret, this.controller.entryReferences) : FormulaBar.atRest(lines, padding, type, palette);
        let field = this._decorator.decorate(theme, this.controller, bar, text, widest, height, padding, this._config.width, SdkStrings.formulaBar, FormulaBar.words(this.controller.entryProblem));
        return this.offered(context, field, Math.fround(height + 2));
    }

    adopts(fresh: SheetView) {
        let bar: any; 
        if (!((fresh instanceof FormulaBar && (bar = fresh, true)))) return false;
        this._config = bar;
        return true;
    }

    offered(context: BuildContext, field: VisualNode, fieldHeight: number) {
        let bar = this.controller.formulaBar;
        let list: VisualNode | null = null;
        let hint: VisualNode | null = null;
        let highlighted = -1;
        let listAt = Point.zero;
        let hintAt = Point.zero;
        let entry = this.controller.entry;
        if (this.offering) {
            entry.grid = bar.grid;
            let slid = this._decorator.slid;
            let room = new Rect(0, -100_000, 0, 200_000);
            let offers = this._offers.build(context, entry, CodeBlock.metricsFor(context, 'small', false, 0), new SurfaceRoom(room, room), false, true, (line) => new Rect(Math.fround(line.x - slid), 0, line.width, fieldHeight), this.controller.entryCallStart, (index: number) => {
                if (entry.completion.select(index)) entry.completion.accept();
                this.controller.refresh();
            });
            list = offers[0];
            highlighted = offers[2];
            listAt = new Point(Math.max(0, offers[1].x), offers[1].y);
            if ($eq$collections$count(offers[3]) > 0) {
                let note = $eq$collections$item(offers[3], $eq$collections$count(offers[3]) - 1 | 0);
                hint = note.child;
                let scale = context.theme.spacing;
                hintAt = new Point(Math.max(0, scale.resolve(note.start ?? Space.fromFloat(0))), scale.resolve(note.top ?? Space.fromFloat(fieldHeight)));
            }
        } else this._offers.forget();
        let hinted = new Anchored(field, hint ?? new Box(), 'bottomStart', hintAt, 0, !(hint == null));
        return new Anchored(hinted, list ?? new Box(), 'bottomStart', listAt, 0, !(list == null), null, false, false, 'listbox', highlighted);
    }

    static words(problem: $SheetEntryProblemValue) {
        switch (problem) {
            case 'parentheses':
                return SdkStrings.formulaProblemParentheses;
            case 'text':
                return SdkStrings.formulaProblemText;
            case 'size':
                return SdkStrings.formulaProblemSize;
            case 'misplaced':
                return SdkStrings.formulaProblemMisplaced;
            default:
                return null;
        }
    }

    static lines(document: CodeDocument) {
        let lines: string[] = ($eq$collections$listCapacity(document.lineCount), []);
        for (let line = 0; line < document.lineCount; line = line + 1 | 0) $eq$collections$listAdd(lines, document.line(line));
        return lines;
    }

    static atRest(lines: string[], padding: EdgeInsets, type: TypeStyle, palette: SheetPalette) {
        let column = new Column(0);
        for (const line of $eq$collections$listWalk(lines)) {
            column.add(new Box(new BoxStyle({ height: SizeValue.fixed(type.lineHeight) }), line.length === 0 ? null : new Text(line, FormulaBar.barType, palette.cellText, 1)));
        }
        return new Box(new BoxStyle({ padding: padding }), column);
    }
}

