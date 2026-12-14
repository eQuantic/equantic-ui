import { $eq, $SheetEntryProblemValue, $TypeRoleValue, Anchored, Box, BoxStyle, BuildContext, Column, EdgeInsets, Point, Rect, Size, SizeValue, StatefulComponent, Text, TypeStyle, UiComponent, VisualNode } from "../runtime-exports";
import { CodeBlock } from "./CodeBlock";
import { CodeDocument } from "./CodeDocument";
import { CodeGrid } from "./CodeGrid";
import { CodeOffers } from "./CodeOffers";
import { EntryDecorator } from "./EntryDecorator";
import { EntryLines } from "./EntryLines";
import { SdkStrings } from "./SdkStrings";
import { SheetController } from "./SheetController";
import { SheetPalette } from "./SheetPalette";
import { SheetSubscription } from "./SheetSubscription";

export class FormulaBar extends StatefulComponent {
    static $typeId = 'eQuantic.UI.Spreadsheets.FormulaBar';
    static barType: $TypeRoleValue = 'bodyM';
    _config: FormulaBar;
    _rebuild: () => void;
    _subscription: SheetSubscription;
    _decorator: EntryDecorator;
    _offers: CodeOffers = new CodeOffers();

    static get padding() {
        return EdgeInsets.symmetric(8, 5);
    }

    declare controller: SheetController;
    declare width: SizeValue;

    get offering() {
        return this.controller.formulaBar.holdsTheCaret && (this.controller.entry.completion.isOpen || this.controller.entry.signatureHelp.isOpen);
    }

    constructor(controller?: any, props?: any) {
        super();
        if (controller !== undefined) this.controller = controller;
        if (this.width === undefined) this.width = SizeValue.fill;
        this.controller = controller;
        this._config = this;
        this._rebuild = () => this.setState(() => {});
        this._subscription = new SheetSubscription(this._rebuild);
        this._decorator = new EntryDecorator(this._rebuild, () => this.offering);
        if (props && typeof props === 'object') Object.assign(this, props);
    }

    build(context: BuildContext) {
        let theme = context.theme;
        let palette = SheetPalette.of(theme);
        let type = theme.type(FormulaBar.barType);
        let padding = FormulaBar.padding;
        let measure = (text: string) => context.measureText(text, type);
        let bar = this.controller.formulaBar;
        bar.grid = new CodeGrid(new Point(padding.start, padding.top), new Size(Math.max(measure(' '), 4), type.lineHeight), undefined, measure);
        let editing = this.controller.editing;
        let lines = editing ? FormulaBar.lines(this.controller.entry.document) : [...$eq.text.split(this.controller.document.entered(this.controller.activeCell), '\n')];
        let widest = 0;
        for (const line of $eq.collections.listWalk(lines)) widest = Math.max(widest, measure(line));
        let height = Math.fround(Math.fround(Math.fround(Math.fround(Math.max(1, lines.length)) * type.lineHeight) + padding.top) + padding.bottom);
        let text = editing ? new EntryLines(this.controller.entry, bar.grid, Point.zero, FormulaBar.barType, palette, bar.holdsTheCaret, this.controller.entryReferences) : FormulaBar.atRest(lines, padding, type, palette);
        let field = this._decorator.decorate(theme, this.controller, bar, text, widest, height, padding, this._config.width, SdkStrings.formulaBar, FormulaBar.words(this.controller.entryProblem));
        return this.offered(context, field, Math.fround(height + 2));
    }

    adoptConfig(next: UiComponent) {
        let fresh: any; 
        if (!((next instanceof FormulaBar && (fresh = next, true)))) return;
        this._subscription.follow(fresh.controller);
        this.controller = fresh.controller;
        this._config = fresh;
    }

    onMount() {
        return this._subscription.listen(this.controller);
    }

    onUnmount() {
        return this._subscription.listen(null);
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
            let offers = this._offers.build(context, entry, CodeBlock.metricsFor(context, 'small', false, 0), -100_000, 100_000, 0, 0, false, true, (line) => new Rect(Math.fround(line.x - slid), 0, line.width, fieldHeight), this.controller.entryCallStart, (index: number) => {
                if (entry.completion.select(index)) entry.completion.accept();
                this.controller.refresh();
            });
            list = offers[0];
            highlighted = offers[2];
            listAt = new Point(Math.max(0, offers[1].x), offers[1].y);
            if ($eq.collections.count(offers[3]) > 0) {
                let note = $eq.collections.item(offers[3], $eq.collections.count(offers[3]) - 1 | 0);
                hint = note.child;
                hintAt = new Point(Math.max(0, note.start ?? 0), note.top ?? fieldHeight);
            }
        } else this._offers.forget();
        let $n0: any; let $n1: any; let $n2: any; 
        let hinted = new Anchored(($n0 = field, $n1 = hint ?? new Box(), $n2 = !(hint == null), $n0), $n1, 'bottomStart', hintAt, 0, $n2);
        let $n3: any; let $n4: any; let $n5: any; 
        return new Anchored(($n3 = hinted, $n4 = list ?? new Box(), $n5 = !(list == null), $n3), $n4, 'bottomStart', listAt, 0, $n5, null, false, false, 'listbox', highlighted);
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
        let lines: string[] = ($eq.collections.listCapacity(document.lineCount), []);
        for (let line = 0; line < document.lineCount; line = line + 1 | 0) $eq.collections.listAdd(lines, document.line(line));
        return lines;
    }

    static atRest(lines: string[], padding: EdgeInsets, type: TypeStyle, palette: SheetPalette) {
        let column = new Column(0);
        for (const line of $eq.collections.listWalk(lines)) {
            column.add(new Box(new BoxStyle({ height: SizeValue.fixed(type.lineHeight) }), line.length === 0 ? null : new Text(line, FormulaBar.barType, palette.cellText, 1)));
        }
        return new Box(new BoxStyle({ padding: padding }), column);
    }
}

