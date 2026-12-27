import { $TypeRoleValue, Box, BoxStyle, BuildContext, ColorToken, Directionality, Point, Positioned, Rect, SizeValue, Stack, StatelessComponent, Text, TextRun } from "../runtime-exports";
import { listAdd as $eq$collections$listAdd, sequenceWalk as $eq$collections$sequenceWalk } from "../../utils/list-version";
import { substring as $eq$text$substring } from "../../utils/overflow";
import { CodeEditorController } from "./CodeEditorController";
import { CodeGrid } from "./CodeGrid";
import { SheetPalette } from "./SheetPalette";
import { SheetReferenceMark } from "./SheetReferenceMark";

export class EntryLines extends StatelessComponent {
    static $typeId = 'eQuantic.UI.Spreadsheets.EntryLines';
    _entry: CodeEditorController;
    _grid: CodeGrid = CodeGrid.$zero();
    _corner: Point = new Point();
    _role: $TypeRoleValue = 'display';
    _palette: SheetPalette = SheetPalette.$zero();
    _active: boolean = false;
    _references: SheetReferenceMark[];

    constructor(entry?: any, grid?: any, corner?: any, role?: any, palette?: any, active?: any, references?: any, props?: any) {
        super();
        this._entry = entry;
        this._grid = grid;
        this._corner = corner;
        this._role = role;
        this._palette = palette;
        this._active = active;
        this._references = references;
        if (props && typeof props === 'object') Object.assign(this, props);
    }

    build(_context: BuildContext) {
        let document = this._entry.document;
        let lineHeight = this._grid.cell.height;
        let layers = new Stack();
        layers.add(new Box(new BoxStyle({ width: SizeValue.fill, height: SizeValue.fill })));
        if (this._active) this._entry.grid = this._grid;
        if (this._active) {
            for (const band of $eq$collections$sequenceWalk(this._entry.selectionBandsIn(0, document.lineCount - 1 | 0))) layers.add(this.rectangle(band, this._palette.entrySelection));
        }
        for (let line = 0; line < document.lineCount; line = line + 1 | 0) {
            let text = document.line(line);
            if (text.length === 0) continue;
            let measure: any; 
            let width = (measure = this._grid.measure) != null ? measure(text) : Math.fround(Math.fround(text.length) * this._grid.cell.width);
            layers.add(new Positioned(new Box(new BoxStyle({ width: SizeValue.fixed(Math.fround(Math.ceil(width) + 2)), height: SizeValue.fixed(lineHeight) }), new Text(text, this._role, this._palette.cellText, 1, null, false, false, null, 0, false, false, this.toned(line, text))), Math.fround(Math.fround(this._grid.origin.y - this._corner.y) + Math.fround(Math.fround(line) * lineHeight)), null, null, Math.fround(this._grid.origin.x - this._corner.x)));
        }
        let composing: any; 
        if (this._active && (composing = this._entry.composition) != null && !composing.isEmpty) {
            let from = this._entry.caretRect(composing.start);
            let to = this._entry.caretRect(composing.end);
            if (from.y === to.y && to.x > from.x) layers.add(this.rectangle(new Rect(from.x, Math.fround(from.bottom - 1.5), Math.fround(to.x - from.x), 1.5), this._palette.cellText));
        }
        return new Directionality('leftToRight', layers);
    }

    toned(line: number, text: string) {
        let runs: TextRun[] | null = null;
        let at = 0;
        for (const reference of $eq$collections$sequenceWalk(this._references)) {
            let span = reference.span;
            if (span.start.line > line || span.end.line < line) continue;
            let from = span.start.line === line ? Math.min(span.start.column, text.length) : 0;
            let to = span.end.line === line ? Math.min(span.end.column, text.length) : text.length;
            if (to <= from || from < at) continue;
            runs ?? (runs = []);
            if (from > at) $eq$collections$listAdd(runs, new TextRun($eq$text$substring(text, at, from - at | 0), this._palette.cellText));
            $eq$collections$listAdd(runs, new TextRun($eq$text$substring(text, from, to - from | 0), this._palette.reference(reference.tint)));
            at = to;
        }
        if (!(runs == null) && at < text.length) $eq$collections$listAdd(runs, new TextRun($eq$text$substring(text, at), this._palette.cellText));
        return runs;
    }

    rectangle(rect: Rect, colour: ColorToken) {
        return new Positioned(new Box(new BoxStyle({ width: SizeValue.fixed(rect.width), height: SizeValue.fixed(rect.height), background: colour })), Math.fround(rect.y - this._corner.y), null, null, Math.fround(rect.x - this._corner.x));
    }
}

