import { Border, Box, BoxStyle, BuildContext, Column, CornerRadii, EdgeInsets, LiveRegion, Point, Rect, SizeValue, Space, SurfaceRoom, TypeStyle, VisualNode } from "../runtime-exports";
import { CodeBlock$CodeMetrics } from "./CodeBlock$CodeMetrics";
import { create as $eq$exceptions$create } from "../../utils/exceptions";
import { saturate as $eq$num$saturate } from "../../utils/overflow";
import { split as $eq$text$split } from "../../utils/string-split";
import { withPatch as $eq$withPatch } from "../../utils/with-patch";

export class CodeNoteBuilder {
    constructor(context: BuildContext, metrics: CodeBlock$CodeMetrics, windowWidth: number, tallest: number = 0) {
        this._context = null!;
        this._most = 0;
        this._tallest = 0;
        this._stack = null!;
        this._wanted = 0;
        this._width = 0;
        this._height = 0;
        this._parts = 0;
        this._fitted = false;
        this.code = undefined!;
        this.prose = undefined!;
        this.codeLine = 0;
        this.proseLine = 0;
        this._context = context;
        this._tallest = tallest;
        this.code = metrics.style;
        this.prose = $eq$withPatch(metrics.style, { mono: false });
        this.codeLine = this.code.scaledLineHeight(context.typeScale);
        this.proseLine = this.prose.scaledLineHeight(context.typeScale);
        this._most = Math.fround(Math.fround(CodeNoteBuilder.maxColumns * metrics.columnWidth) + CodeNoteBuilder.across);
        if (windowWidth > 0) this._most = Math.min(this._most, windowWidth);
        this._stack = new Column(CodeNoteBuilder.gap, 'start', 'stretch', false, null, null, { width: SizeValue.fill });
        this._height = CodeNoteBuilder.down;
    }

    _context!: BuildContext;
    _most!: number;
    _tallest!: number;
    _stack!: Column;
    _wanted!: number;
    _width!: number;
    _height!: number;
    _parts!: number;
    _fitted!: boolean;
    code!: TypeStyle;
    prose!: TypeStyle;
    codeLine!: number;
    proseLine!: number;
    static maxColumns: number = 80;
    static maxLinesEach: number = 8;
    static border: number = 1;
    static paddingAcross: number = 8;
    static paddingDown: number = 4;
    static gap: number = 4;
    static across: number = 18;
    static down: number = 10;

    want(wide: number) {
        if (this._fitted) throw $eq$exceptions$create(['System.InvalidOperationException', 'System.SystemException', 'System.Exception'], 'A note is asked for its lines before it fits: its width is settled.');
        this._wanted = Math.max(this._wanted, wide);
    }

    fit() {
        this._fitted = true;
        this._width = Math.min(this._most, Math.fround(Math.ceil(this._wanted) + CodeNoteBuilder.across));
        return Math.max(1, Math.fround(this._width - CodeNoteBuilder.across));
    }

    add(part: VisualNode, tall: number) {
        this.fitted();
        this._stack.add(part);
        this._height = Math.fround(this._height + Math.fround(((($old) => (this._parts = $old + 1 | 0, $old))(this._parts) === 0 ? 0 : CodeNoteBuilder.gap) + tall));
    }

    build(announced: boolean): [VisualNode, number, number] {
        return this.framed(this._stack, this._height, announced);
    }

    frame(part: VisualNode, tall: number, announced: boolean): [VisualNode, number, number] {
        return this.framed(part, Math.fround(CodeNoteBuilder.down + tall), announced);
    }

    widest(text: string, style: TypeStyle) {
        let widest = 0;
        for (const paragraph of $eq$text$split(text, '\n')) widest = Math.max(widest, this._context.measureText(paragraph, style));
        return widest;
    }

    linesOf(text: string, style: TypeStyle, room: number) {
        let lines = 0;
        for (const paragraph of $eq$text$split(text, '\n')) {
            lines = lines + this.wrappedLines(paragraph, style, Math.max(1, room)) | 0;
            if (lines >= CodeNoteBuilder.maxLinesEach) return CodeNoteBuilder.maxLinesEach;
        }
        return lines;
    }

    static place(line: Rect, room: SurfaceRoom, width: number, height: number, aboveTaken: boolean | null, aboveFirst: boolean) {
        let fitsAbove = aboveTaken !== true && height <= CodeNoteBuilder.roomAbove(line, room);
        let fitsBelow = aboveTaken !== false && height <= CodeNoteBuilder.roomBelow(line, room);
        if (!fitsAbove && !fitsBelow) return null;
        let y = fitsAbove && (aboveFirst || !fitsBelow) ? Math.fround(line.y - height) : Math.fround(line.y + line.height);
        return new Point(CodeNoteBuilder.acrossFrom(line.x, width, room), y);
    }

    static acrossFrom(x: number, width: number, room: SurfaceRoom) {
        if (room.shown.width > 0 && x >= room.shown.right) x = Math.fround(room.shown.right - width);
        x = Math.max(x, room.shown.left);
        if (room.window.width > 0) x = Math.min(x, Math.fround(room.window.right - width));
        return Math.max(x, room.window.left);
    }

    static tallest(line: Rect, room: SurfaceRoom) {
        return Math.max(CodeNoteBuilder.roomAbove(line, room), CodeNoteBuilder.roomBelow(line, room));
    }

    static roomAbove(line: Rect, room: SurfaceRoom) {
        return Math.fround(line.y - room.window.top);
    }

    static roomBelow(line: Rect, room: SurfaceRoom) {
        return Math.fround(room.window.bottom - Math.fround(line.y + line.height));
    }

    framed(content: VisualNode, height: number, announced: boolean): [VisualNode, number, number] {
        this.fitted();
        let theme = this._context.theme;
        let cut = this._tallest > 0 && height > this._tallest;
        let card: VisualNode = new Box(new BoxStyle({ width: this._width, maxHeight: cut ? SizeValue.fixed(this._tallest) : SizeValue.hug, background: theme.surface, cornerRadius: new CornerRadii(theme.shape('medium')), border: new Border(CodeNoteBuilder.border, theme.border), elevation: 2, padding: EdgeInsets.symmetric(Space.fromFloat(CodeNoteBuilder.paddingAcross), Space.fromFloat(CodeNoteBuilder.paddingDown)), clip: true }), content);
        if (announced) card = new LiveRegion(card);
        return [card, this._width, cut ? this._tallest : height];
    }

    fitted() {
        if (!this._fitted) throw $eq$exceptions$create(['System.InvalidOperationException', 'System.SystemException', 'System.Exception'], 'A note fits before its parts are added: its width is not settled.');
    }

    wrappedLines(paragraph: string, style: TypeStyle, room: number) {
        let lines = 1;
        let line = '';
        for (const word of $eq$text$split(paragraph, ' ')) {
            let longer = line.length === 0 ? word : line + ' ' + word;
            if (this._context.measureText(longer, style) <= room) {
                line = longer;
                continue;
            }
            if (line.length > 0) lines = lines + 1 | 0;
            line = word;
            let wide = this._context.measureText(word, style);
            if (wide > room) lines = lines + ($eq$num$saturate(Math.ceil(Math.fround(wide / room))) - 1 | 0) | 0;
        }
        return lines;
    }

    toString(): string {
        return 'eQuantic.UI.Components.CodeNoteBuilder';
    }
}

