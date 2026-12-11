import { $eq, $SheetEntryProblemValue, $TypeRoleValue, Anchored, Box, BoxStyle, BuildContext, Column, ContentStyle, CornerRadii, EdgeInsets, LiveRegion, Point, ScrollView, Size, SizeValue, StatefulComponent, Text, TypeStyle, UiComponent, VisualNode } from "../runtime-exports";
import { CodeDocument } from "./CodeDocument";
import { CodeGrid } from "./CodeGrid";
import { EntryLines } from "./EntryLines";
import { SdkStrings } from "./SdkStrings";
import { SheetController } from "./SheetController";
import { SheetPalette } from "./SheetPalette";
import { CodeSurface } from "../code-surface-node";

export class FormulaBar extends StatefulComponent {
    static $typeId = 'eQuantic.UI.Spreadsheets.FormulaBar';
    static barType: $TypeRoleValue = 'bodyM';
    _config: FormulaBar;
    _rebuild: () => void;
    _listening: any = null;
    _viewportWidth: number = 0;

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
        let content = new Box(new BoxStyle({ width: SizeValue.fixed(Math.max(this._viewportWidth, Math.fround(Math.fround(Math.fround(Math.ceil(widest) + padding.start) + padding.end) + 2))), minWidth: 0, height: SizeValue.fixed(height) }), text);
        let problem: $SheetEntryProblemValue = this.controller.entryProblem;
        let invalid = problem !== 'none';
        let words = this.words(problem);
        let surface = new CodeSurface(content, bar, { onChanged: () => this.controller.refresh(), label: SdkStrings.formulaBar, caretColor: palette.cellText, invalid: invalid, description: invalid ? words : null });
        let destructive = theme.colors('destructive');
        let field = new Box(new BoxStyle({ width: this._config.width, height: SizeValue.fixed(Math.fround(height + 2)), background: palette.cellBackground, borderColor: invalid ? destructive.base : palette.gridline, borderWidth: invalid ? 2 : 1, clip: true }), new ScrollView(surface, 'horizontal', { width: SizeValue.fill, onViewportChanged: (width: number) => {
            if (Math.abs(Math.fround(width - this._viewportWidth)) < 1) return;
            this.setState(() => this._viewportWidth = width);
        } }));
        let message: VisualNode = invalid ? new Box(new BoxStyle({ background: destructive.subtle, borderColor: destructive.base, borderWidth: 1, cornerRadius: new CornerRadii(theme.shape('small')), padding: EdgeInsets.symmetric(8, 4), foreground: destructive.onSubtle, content: new ContentStyle({ role: 'caption', maxLines: 1 }) }), new Text(words)) : new Box();
        return new Anchored(field, new LiveRegion(message), { open: true, placement: 'bottomStart' });
    }

    adoptConfig(next: UiComponent) {
        let fresh: any; 
        if (!((next instanceof FormulaBar && (fresh = next, true)))) return;
        if (!(this._listening == null)) this.listen(fresh.controller);
        this.controller = fresh.controller;
        this._config = fresh;
    }

    onMount() {
        return this.listen(this.controller);
    }

    onUnmount() {
        return this.listen(null);
    }

    listen(controller: any) {
        if ((this._listening === controller)) return;
        if (!(this._listening == null)) this._listening.refreshed = $eq.delegates.remove(this._listening.refreshed, this._rebuild);
        this._listening = controller;
        if (!(controller == null)) controller.refreshed = $eq.delegates.combine(controller.refreshed, this._rebuild);
    }

    words(problem: $SheetEntryProblemValue) {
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
                return '';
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

