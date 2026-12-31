import { Anchored, Border, Box, BoxStyle, ContentStyle, CornerRadii, EdgeInsets, LiveRegion, ScrollView, Size, SizeValue, Space, Text, VisualNode } from "../runtime-exports";
import { SheetController } from "./SheetController";
import { SheetPalette } from "./SheetPalette";
import { boundDelegate as $eq$delegates$bound } from "../../utils/delegates";
import { CodeSurface } from "../code-surface-node";

export class EntryDecorator {
    constructor(rebuild: () => void, followed: () => boolean) {
        this._rebuild = null!;
        this._followed = null!;
        this._viewportWidth = 0;
        this.slid = 0;
        this._rebuild = rebuild;
        this._followed = followed;
    }

    _rebuild!: () => void;
    _followed!: () => boolean;
    _viewportWidth!: number;
    slid!: number;

    decorate(theme: any, controller: SheetController, model: any, lines: VisualNode, textWidth: number, height: number, padding: EdgeInsets, width: SizeValue, label: string, problem: string | null) {
        let palette = SheetPalette.of(theme);
        let invalid = !(problem == null);
        let content = new Box(new BoxStyle({ width: SizeValue.fixed(Math.max(this._viewportWidth, Math.fround(Math.fround(Math.ceil(textWidth) + padding.resolve(theme.spacing).horizontal) + 2))), height: SizeValue.fixed(height) }), lines);
        let surface = new CodeSurface(content, model, { onChanged: () => controller.refresh(), label: label, caretColor: palette.cellText, invalid: invalid, description: problem });
        let destructive = theme.colors('destructive');
        let field = new Box(new BoxStyle({ width: width, height: SizeValue.fixed(Math.fround(height + 2)), background: palette.cellBackground, border: new Border(invalid ? 2 : 1, invalid ? destructive.base : palette.gridline), clip: true }), new ScrollView(surface, 'horizontal', { width: SizeValue.fill, onViewportChanged: $eq$delegates$bound(this, this.resized), onScrolled: $eq$delegates$bound(this, this.scrolled) }));
        let words: any; 
        let message: VisualNode = (words = problem) != null ? new Box(new BoxStyle({ background: destructive.subtle, border: new Border(1, destructive.base), cornerRadius: new CornerRadii(theme.shape('small')), padding: EdgeInsets.symmetric(Space.fromFloat(8), Space.fromFloat(4)), foreground: destructive.onSubtle, content: new ContentStyle({ role: 'caption', maxLines: 1 }) }), new Text(words)) : new Box();
        return new Anchored(field, new LiveRegion(message), 'bottomStart', null, null, true);
    }

    scrolled(offset: number) {
        if (Math.abs(Math.fround(offset - this.slid)) < 1) return;
        this.slid = offset;
        if (this._followed()) this._rebuild();
    }

    resized(viewport: Size) {
        if (Math.abs(Math.fround(viewport.width - this._viewportWidth)) < 1) return;
        this._viewportWidth = viewport.width;
        this._rebuild();
    }

    toString(): string {
        return 'eQuantic.UI.Spreadsheets.EntryDecorator';
    }
}

