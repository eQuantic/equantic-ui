import { $eq, $SheetEntryProblemValue, $TypeRoleValue, Box, BoxStyle, BuildContext, Column, EdgeInsets, Point, Size, SizeValue, StatefulComponent, Text, TypeStyle, UiComponent } from "../runtime-exports";
import { CodeDocument } from "./CodeDocument";
import { CodeGrid } from "./CodeGrid";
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

    static get padding() {
        return EdgeInsets.symmetric(8, 5);
    }

    declare controller: SheetController;
    declare width: SizeValue;

    constructor(controller?: any, props?: any) {
        super();
        if (controller !== undefined) this.controller = controller;
        if (this.width === undefined) this.width = SizeValue.fill;
        this.controller = controller;
        this._config = this;
        this._rebuild = () => this.setState(() => {});
        this._subscription = new SheetSubscription(this._rebuild);
        this._decorator = new EntryDecorator(this._rebuild);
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
        let text = editing ? new EntryLines(this.controller.entry, bar.grid, Point.zero, FormulaBar.barType, palette, bar.holdsTheCaret) : FormulaBar.atRest(lines, padding, type, palette);
        return this._decorator.decorate(theme, this.controller, bar, text, widest, height, padding, this._config.width, SdkStrings.formulaBar, FormulaBar.words(this.controller.entryProblem));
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

