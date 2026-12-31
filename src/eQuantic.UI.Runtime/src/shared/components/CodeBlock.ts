import { $CodeDecorationKindValue, $CodeGutterKindValue, $CodeOccurrenceKindValue, $CodeTokenKindValue, $eq, $SizeVariantValue, Border, Box, BoxStyle, BuildContext, ColorToken, Column, CornerRadii, Directionality, Drawing, EdgeInsets, ExcludeSemantics, Flexible, Icon, IconGlyph, Positioned, Pressable, Rect, Row, ScrollView, SizeValue, Space, Spacer, Stack, StatelessComponent, Text, TypeScaling, TypeStyle, VectorDrawing, VectorPaint, VectorShape, VisualNode } from "../runtime-exports";
import { CodeBlock$CodeMetrics } from "./CodeBlock$CodeMetrics";
import { CodeDecoration } from "./CodeDecoration";
import { CodeDocument } from "./CodeDocument";
import { CodeFold } from "./CodeFold";
import { CodeGutterMarker } from "./CodeGutterMarker";
import { CodeHighlighter } from "./CodeHighlighter";
import { CodeIndentGuides } from "./CodeIndentGuides";
import { CodeInlayHint } from "./CodeInlayHint";
import { CodeLanguages } from "./CodeLanguages";
import { CodeLineCells } from "./CodeLineCells";
import { CodeLineText } from "./CodeLineText";
import { CodePosition } from "./CodePosition";
import { CodeRange } from "./CodeRange";
import { CodeRow } from "./CodeRow";
import { CodeToken } from "./CodeToken";
import { ControlMetrics$container } from "./ControlMetrics$container";
import { ControlMetrics$labelType } from "./ControlMetrics$labelType";
import { IconButton } from "./IconButton";
import { Memo } from "./Memo";
import { SdkStrings } from "./SdkStrings";

export class CodeBlock extends StatelessComponent {
    static $typeId = 'eQuantic.UI.Components.CodeBlock';
    static markerSize: number = 7;
    static markerSlot: number = 11;
    static foldSlot: number = 20;
    _foldsByHeader: any = null;
    _foldedHeaders: any = null;
    static markerRoom: number = 12;
    _cells!: any;
    _fillerCells!: any;
    static mostGuides: number = 32;
    static longLine: number = 512;
    static cellsOfTheWidestView: number = 1024;
    static acrossMargin: number = 64;
    static tallestViewport: number = 4320;
    static linePass: number = 0;
    static highlightPass: number = 1;
    static outlinePass: number = 2;
    static waveHeight: number = 4;
    static wavePeriod: number = 4;
    static spaceStep: number = 0.009999999776482582;
    static mostWideLetters: number = 32;
    _measure: ((arg1: string, arg2: TypeStyle) => number) | null = null;
    _spacesLetters: any = null;
    static hintWash: number = 0.07999999821186066;
    declare document: CodeDocument;
    declare language: any;
    declare showLineNumbers: boolean;
    declare firstLineNumber: number;
    declare maxHeight: number;

    get tabSize() {
        return this.language.rules.indentWidth;
    }

    declare standalone: boolean;
    declare size: $SizeVariantValue;
    declare inverse: boolean;
    declare gutterMarkers: CodeGutterMarker[];
    declare decorations: CodeDecoration[];
    declare activeLines: number[];
    declare selectionBands: Rect[];
    declare selections: CodeRange[];
    declare widestLine: any;
    declare lineCells: ((value: number) => CodeLineCells) | null;
    declare showIndentGuides: boolean;
    declare activeGuideLine: any;
    declare indentGuides: any;
    declare colorBrackets: boolean;
    declare rows: any;
    declare fillerDocument: any;
    declare fillerHighlighter: any;
    declare fillerDecorations: CodeDecoration[];
    declare fillerColor: any;
    declare onPlaceholderPressed: ((int: number) => void) | null;
    declare folds: CodeFold[];
    declare foldedLines: number[];
    declare onFoldPressed: ((int: number) => void) | null;
    declare caption: any;
    declare onCopy: (() => void) | null;
    declare onGutterPressed: ((int: number) => void) | null;
    declare metrics: CodeBlock$CodeMetrics | null;
    declare highlighter: any;
    declare viewportOffset: number;
    declare viewportHeight: number;
    declare viewportWidth: number;
    declare viewportLeft: any;
    declare onScrolled: ((float: number) => void) | null;
    declare onViewportChanged: ((float: number) => void) | null;

    get rowCount() {
        return this.rows?.rowCount ?? this.document.lineCount;
    }

    static $slots: any = null;
    static $failure: any = null;

    static $init(): any {
        if (CodeBlock.$slots === null) {
            if (CodeBlock.$failure !== null) throw CodeBlock.$failure;
            let $slots: any = CodeBlock.$slots = {};
            try {
                $slots.hintDots = null;
                $slots.codeSlab = undefined;
                $slots.codeInk = undefined;
                $slots.codeInkMuted = undefined;
                $slots.codeSlabActive = undefined;
                $slots.hintDots = new VectorDrawing(0, 0, 8, 2, $eq.held([new VectorShape('M0.2 1a0.8 0.8 0 1 0 1.6 0a0.8 0.8 0 1 0 -1.6 0' + 'M3.2 1a0.8 0.8 0 1 0 1.6 0a0.8 0.8 0 1 0 -1.6 0' + 'M6.2 1a0.8 0.8 0 1 0 1.6 0a0.8 0.8 0 1 0 -1.6 0', VectorPaint.inherit)], '<>z__ReadOnlySingleElementList`1[eQuantic.UI.Primitives.VectorShape]'));
                $slots.codeSlab = new ColorToken({ r: 0x10, g: 0x14, b: 0x18, a: 0xFF });
                $slots.codeInk = new ColorToken({ r: 0xC9, g: 0xD4, b: 0xDE, a: 0xFF });
                $slots.codeInkMuted = new ColorToken({ r: 0x7C, g: 0x8A, b: 0x99, a: 0xFF });
                $slots.codeSlabActive = new ColorToken({ r: 0x1B, g: 0x22, b: 0x2B, a: 0xFF });
            } catch ($error) {
                CodeBlock.$slots = null;
                throw CodeBlock.$failure = $eq.exceptions.typeInitialization('eQuantic.UI.Components.CodeBlock', $error);
            }
        }
        return CodeBlock.$slots;
    }

    static get hintDots(): VectorDrawing {
        return CodeBlock.$init().hintDots;
    }

    static set hintDots(value: VectorDrawing) {
        CodeBlock.$init().hintDots = value;
    }

    static get codeSlab(): ColorToken {
        return CodeBlock.$init().codeSlab;
    }

    static set codeSlab(value: ColorToken) {
        CodeBlock.$init().codeSlab = value;
    }

    static get codeInk(): ColorToken {
        return CodeBlock.$init().codeInk;
    }

    static set codeInk(value: ColorToken) {
        CodeBlock.$init().codeInk = value;
    }

    static get codeInkMuted(): ColorToken {
        return CodeBlock.$init().codeInkMuted;
    }

    static set codeInkMuted(value: ColorToken) {
        CodeBlock.$init().codeInkMuted = value;
    }

    static get codeSlabActive(): ColorToken {
        return CodeBlock.$init().codeSlabActive;
    }

    static set codeSlabActive(value: ColorToken) {
        CodeBlock.$init().codeSlabActive = value;
    }

    constructor(code?: any, language: any = null, props?: any) {
        super();
        this.gutterMarkers = [];
        this.decorations = [];
        this.activeLines = [];
        this.selectionBands = [];
        this.selections = [];
        this.fillerDecorations = [];
        this.folds = [];
        this.foldedLines = [];
        this._cells = $eq.collections.dictionary<number, CodeLineCells>();
        this._fillerCells = $eq.collections.dictionary<number, CodeLineCells>();
        if (this.showLineNumbers === undefined) this.showLineNumbers = true;
        if (this.firstLineNumber === undefined) this.firstLineNumber = 1;
        if (this.maxHeight === undefined) this.maxHeight = 0;
        if (this.standalone === undefined) this.standalone = true;
        if (this.size === undefined) this.size = 'small';
        if (this.inverse === undefined) this.inverse = false;
        if (this.showIndentGuides === undefined) this.showIndentGuides = false;
        if (this.colorBrackets === undefined) this.colorBrackets = false;
        if (this.viewportOffset === undefined) this.viewportOffset = 0;
        if (this.viewportHeight === undefined) this.viewportHeight = 0;
        if (this.viewportWidth === undefined) this.viewportWidth = 0;
        this.document = CodeDocument.fromText(code);
        this.language = CodeLanguages.for(language);
        if (props && typeof props === 'object') Object.assign(this, props);
    }

    build(context: BuildContext) {
        let theme = context.theme;
        let highlighter = this.highlighter ?? new CodeHighlighter(this.language);
        let metrics = this.ownMetrics(context);
        let lineHeight = metrics.lineHeight;
        this._measure = $eq.delegates.bound(context, context.measureText);
        this._spacesLetters = null;
        let ink = this.inverse ? CodeBlock.codeInk : theme.textPrimary;
        let surface = this.inverse ? CodeBlock.codeSlab : theme.surfaceSubtle;
        let [first, last] = this.window(lineHeight);
        let [firstLine, lastLine] = this.linesIn(first, last);
        let widest = 0;
        let known: any; 
        if ((known = this.widestLine) != null) widest = known; else {
            for (let index = 0; index < this.document.lineCount; index = index + 1 | 0) {
                let kept: any; 
                widest = Math.max(widest, (kept = this.lineCells) != null ? kept(index).width : CodeLineCells.widthOf(this.document.line(index), this.tabSize));
            }
            let fillers: any; 
            if ((fillers = this.fillerDocument) != null) {
                for (let index = 0; index < fillers.lineCount; index = index + 1 | 0) widest = Math.max(widest, CodeLineCells.widthOf(fillers.line(index), this.tabSize));
            }
        }
        let codeWidth = CodeBlock.widthFor(Math.fround(Math.fround(widest) * metrics.columnWidth), metrics);
        for (const header of $eq.collections.sequenceWalk(this.foldedLines)) {
            let fold: any; 
            if (header < 0 || header >= this.document.lineCount || !((fold = this.foldAt(header)) != null)) continue;
            let cells = this.cellsOf(header).width + CodeLineCells.widthOf(CodeBlock.markerOf(fold), this.tabSize) | 0;
            codeWidth = Math.max(codeWidth, CodeBlock.widthFor(Math.fround(Math.fround(Math.fround(cells) * metrics.columnWidth) + CodeBlock.markerRoom), metrics));
        }
        let fillerHighlighter = this.fillerDocument == null ? null : this.fillerHighlighter ?? new CodeHighlighter(this.language);
        let lines = new Column(0, 'start', 'start', false, null, null, { width: SizeValue.fill });
        if (first > 0) lines.add(Spacer.fixed(Space.fromFloat(Math.fround(Math.fround(first) * lineHeight))));
        for (let row = first; row <= last; row = row + 1 | 0) lines.add(this.rowView(row, highlighter, fillerHighlighter, metrics, ink, theme));
        if (last < (this.rowCount - 1 | 0)) lines.add(Spacer.fixed(Space.fromFloat(Math.fround(Math.fround((this.rowCount - 1 | 0) - last | 0) * lineHeight))));
        let content: VisualNode = new Box(new BoxStyle({ width: SizeValue.fill, padding: EdgeInsets.symmetric(Space.fromFloat(0), Space.fromFloat(12)) }), lines);
        let width = metrics.measured ? SizeValue.fixed(Math.max(codeWidth, this.viewportWidth)) : SizeValue.fill;
        let marks = new Stack('topStart', { width: SizeValue.fill });
        this.addMarks(marks, CodeBlock.linePass, metrics, theme, first, last, firstLine, lastLine, width);
        for (const activeLine of $eq.collections.sequenceWalk(this.activeLines)) {
            if (activeLine < 0 || activeLine >= this.document.lineCount || !this.shows(activeLine)) continue;
            marks.add(new Positioned(new Box(new BoxStyle({ width: width, height: lineHeight, background: this.inverse ? CodeBlock.codeSlabActive : theme.colors('primary').subtle })), Math.fround(metrics.contentTop + Math.fround(Math.fround(this.rowOf(activeLine)) * lineHeight)), null, null, 0));
        }
        if (this.showIndentGuides) this.addGuides(marks, metrics, theme, first, last, firstLine, lastLine);
        this.addMarks(marks, CodeBlock.highlightPass, metrics, theme, first, last, firstLine, lastLine, width);
        if ($eq.collections.count(this.selectionBands) > 0) {
            let band = CodeBlock.selectionFor(this.inverse, theme);
            let windowTop = Math.fround(metrics.contentTop + Math.fround(Math.fround(first) * lineHeight));
            let windowBottom = Math.fround(metrics.contentTop + Math.fround(Math.fround(last + 1 | 0) * lineHeight));
            for (const rect of $eq.collections.sequenceWalk(this.selectionBands)) {
                if (Math.fround(rect.y + rect.height) <= windowTop || rect.y >= windowBottom) continue;
                marks.add(new Positioned(new Box(new BoxStyle({ width: rect.width, height: rect.height, background: band, cornerRadius: new CornerRadii(1) })), rect.y, null, null, rect.x));
            }
        }
        this.addMarks(marks, CodeBlock.outlinePass, metrics, theme, first, last, firstLine, lastLine, width);
        if (!this.standalone || this.showIndentGuides || $eq.collections.count(this.activeLines) > 0 || $eq.collections.count(this.selectionBands) > 0 || $eq.collections.count(this.decorations) > 0 || $eq.collections.count(this.fillerDecorations) > 0) {
            let layered = new Stack('topStart', { width: SizeValue.fill });
            layered.add(marks);
            layered.add(content);
            content = layered;
        }
        let body: VisualNode = new Box(new BoxStyle({ width: width }), content);
        if (!this.standalone) return new Directionality('leftToRight', body);
        body = new ScrollView(body, 'horizontal', { width: SizeValue.fill });
        if (this.showLineNumbers) {
            let withGutter = new Row(0, 'start', 'center', false, null, null, { width: SizeValue.fill, cross: 'start' });
            withGutter.add(this.gutter(context));
            withGutter.add(new Flexible(body));
            body = withGutter;
        }
        if (this.maxHeight > 0) {
            let visibleHeight: any; 
            body = new Box(new BoxStyle({ width: SizeValue.fill, maxHeight: this.maxHeight }), new ScrollView(body, 'vertical', { width: SizeValue.fill, onScrolled: this.onScrolled, onViewportChanged: (visibleHeight = this.onViewportChanged) != null ? (viewport) => visibleHeight(viewport.height) : null }));
        }
        let slab = new Box(new BoxStyle({ width: SizeValue.fill, background: surface, cornerRadius: new CornerRadii(theme.shape('medium')), clip: true }), body);
        let corner: any; 
        if (!((corner = CodeBlock.corner(this.caption, this.onCopy, this.inverse, theme)) != null)) return new Directionality('leftToRight', slab);
        let layers = new Stack('topStart', { width: SizeValue.fill });
        layers.add(slab);
        layers.add(corner);
        return new Directionality('leftToRight', layers);
    }

    static of(document: CodeDocument, language: any) {
        return new CodeBlock('', null, { document: document, language: language });
    }

    ownMetrics(context: BuildContext) {
        let given: any; 
        if ((given = this.metrics) != null) return given;
        let own = CodeBlock.metricsFor(context, this.size, this.showLineNumbers, (this.firstLineNumber + this.document.lineCount | 0) - 1 | 0);
        return this.showLineNumbers && ($eq.collections.count(this.folds) > 0 || !(this.onFoldPressed == null)) ? own.with({ gutterWidth: Math.fround(own.gutterWidth + CodeBlock.foldSlot) }) : own;
    }

    static metricsFor(context: BuildContext, size: $SizeVariantValue, showLineNumbers: boolean, lastLineNumber: number) {
        let labelSize = ControlMetrics$labelType(context, ControlMetrics$container(context, size), size).size;
        let style = $eq.withPatch(TypeStyle.ofSize(labelSize, 'regular', 0, TypeScaling.linear(1, Math.fround(1.3))), { mono: true });
        let widest = '0'.repeat($eq.text.plain(lastLineNumber, 'int32').length);
        let gutter = showLineNumbers ? Math.fround(Math.fround(CodeBlock.markerSlot + Math.ceil(context.measureText(widest, style))) + 12) : 0;
        let column = context.monoAdvance(style);
        let $n1: CodeBlock$CodeMetrics; 
        return ($n1 = new CodeBlock$CodeMetrics(style, $eq.math.roundSingle(Math.fround(style.scaledLineHeight(context.typeScale) * Math.fround(1.15))), column, gutter), $n1.gutterText = widest, $n1.strong = CodeBlock.onColumns(context, $eq.withPatch(style, { weight: 'bold' }), style, column), $n1.slanted = CodeBlock.onColumns(context, $eq.withPatch(style, { italic: true }), style, column), $n1);
    }

    static onColumns(context: BuildContext, style: TypeStyle, otherwise: TypeStyle, column: number) {
        return Math.fround(Math.abs(Math.fround(context.monoAdvance(style) - column)) * 400) <= column ? style : otherwise;
    }

    static corner(caption: any, onCopy: (() => void) | null, inverse: boolean, theme: any) {
        if (caption == null && onCopy == null) return null;
        let corner = new Row(8, 'start', 'center', false, null, null, { cross: 'center' });
        let text: any; 
        if ((text = caption) != null) {
            corner.add(new Text(text, 'labelSmall', inverse ? CodeBlock.codeInkMuted : theme.textMuted, 1, null, false, false, null, 0, false, false, null, null, null, { mono: true }));
        }
        let copy: any; 
        if ((copy = onCopy) != null) {
            corner.add(new IconButton(new Icon(IconGlyph.fromIcons('copy')), SdkStrings.copyCode, 'standard', null, null, null, null, false, false, { size: 'small', onPressed: copy }));
        }
        return new Positioned(new Box(new BoxStyle({ padding: EdgeInsets.symmetric(Space.fromFloat(12), Space.fromFloat(8)) }), corner), 0, 0);
    }

    gutter(context: BuildContext, numberOf: ((value: CodeRow) => string | null) | null = null) {
        let theme = context.theme;
        let metrics = this.ownMetrics(context);
        let lineHeight = metrics.lineHeight;
        let [first, last] = this.window(lineHeight);
        let column = new Column(0, 'start', 'stretch', false, null, null, { width: metrics.measured ? SizeValue.fixed(metrics.gutterWidth) : SizeValue.hug });
        if (!metrics.measured) {
            column.add(new ExcludeSemantics(new Box(new BoxStyle({ height: 0, clip: true, padding: new EdgeInsets(CodeBlock.markerSlot, 0, $eq.collections.count(this.folds) > 0 || !(this.onFoldPressed == null) ? Math.fround(12 + CodeBlock.foldSlot) : 12, 0) }), this.numberText(metrics.gutterText, metrics, theme))));
        }
        column.add(Spacer.fixed(Space.fromFloat(12)));
        if (first > 0) column.add(Spacer.fixed(Space.fromFloat(Math.fround(Math.fround(first) * lineHeight))));
        for (let row = first; row <= last; row = row + 1 | 0) column.add(this.gutterCell(row, numberOf, metrics, theme));
        if (last < (this.rowCount - 1 | 0)) column.add(Spacer.fixed(Space.fromFloat(Math.fround(Math.fround((this.rowCount - 1 | 0) - last | 0) * lineHeight))));
        return column;
    }

    gutterCell(row: number, numberOf: ((value: CodeRow) => string | null) | null, metrics: CodeBlock$CodeMetrics, theme: any) {
        let shown = this.rowAt(row);
        let isLine = shown.kind === 'line';
        let number: any; 
        let label = (number = numberOf) != null ? number(shown) : isLine ? $eq.text.plain((this.firstLineNumber + shown.line | 0), 'int32') : null;
        let mark = isLine ? this.markerFor(shown.line) : null;
        let active = isLine && this.activeLines.includes(shown.line);
        let slots = $eq.collections.count(this.folds) > 0 || !(this.onFoldPressed == null);
        let fold = isLine ? this.foldAt(shown.line) : null;
        let folded = !(fold == null) && this.isFolded(shown.line);
        return new Memo($eq.held([shown, label, mark, [active, slots], [fold, folded, fold == null ? null : this.onFoldPressed], isLine ? this.onGutterPressed : null, [metrics, this.inverse, this.firstLineNumber, this.fillerColor]], ($v: any) => $eq.text.tuple($v, [null, null, null, ($v: any) => $eq.text.tuple($v), ($v: any) => $eq.text.tuple($v, [null, null, ($v: any) => $v == null ? '' : 'System.Action`1[System.Int32]']), ($v: any) => $v == null ? '' : 'System.Action`1[System.Int32]', ($v: any) => $eq.text.tuple($v, [null, null, 'int32'])])), () => this.gutterCellAt(shown, label, mark, active, slots, fold, metrics, theme), { key: CodeBlock.keyOf(row) });
    }

    gutterCellAt(shown: CodeRow, label: any, marker: any, active: boolean, slots: boolean, fold: any, metrics: CodeBlock$CodeMetrics, theme: any) {
        let isLine = shown.kind === 'line';
        let index = shown.line;
        let wash = !isLine ? this.fillerColor : active ? this.inverse ? CodeBlock.codeSlabActive : theme.colors('primary').subtle : null;
        let press = isLine ? this.onGutterPressed : null;
        let beside = slots && (!(fold == null) || !(press == null));
        let numbers = new Row(4, 'end', 'center', false, null, beside ? null : new EdgeInsets(0, 0, slots ? Math.fround(12 + CodeBlock.foldSlot) : 12, 0), { width: !metrics.measured ? SizeValue.fill : SizeValue.fixed(beside ? Math.fround(Math.fround(metrics.gutterWidth - CodeBlock.foldSlot) - 12) : metrics.gutterWidth), height: SizeValue.fixed(metrics.lineHeight), background: beside ? null : wash });
        this.addNumber(numbers, label, marker, metrics, theme);
        let pressed: any; 
        let numbered = (pressed = press) != null ? new Pressable(numbers, () => pressed(index), SdkStrings.lineNumbered(this.firstLineNumber + index | 0)) : numbers;
        if (!beside) return numbered;
        let cell = new Row(0, 'start', 'center', false, null, new EdgeInsets(0, 0, fold == null ? Math.fround(12 + CodeBlock.foldSlot) : 12, 0), { width: metrics.measured ? SizeValue.fixed(metrics.gutterWidth) : SizeValue.fill, height: SizeValue.fixed(metrics.lineHeight), background: wash });
        cell.add(metrics.measured ? numbered : new Flexible(numbered));
        let region: any; 
        if ((region = fold) != null) cell.add(this.foldChevron(region, metrics, theme));
        return cell;
    }

    addNumber(numbers: Row, label: any, marker: any, metrics: CodeBlock$CodeMetrics, theme: any) {
        let mark: any; 
        if ((mark = marker) != null) {
            numbers.add(new Box(new BoxStyle({ width: CodeBlock.markerSize, height: CodeBlock.markerSize, background: this.gutterColor(mark.kind, theme), cornerRadius: new CornerRadii(999) })));
        }
        let text: any; 
        if ((text = label) != null) numbers.add(this.numberText(text, metrics, theme));
    }

    numberText(number: string, metrics: CodeBlock$CodeMetrics, theme: any) {
        return new Text(number, 'labelSmall', this.inverse ? CodeBlock.codeInkMuted : theme.textMuted, 1, null, false, false, null, 0, false, false, null, null, null, { mono: true, tabular: true, styleOverride: $eq.withPatch(metrics.style, { weight: 'regular' }) });
    }

    pinnedLine(context: BuildContext, line: number, scrolled: number) {
        let theme = context.theme;
        let metrics = this.ownMetrics(context);
        let row = new Row(0, 'start', 'center', false, null, null, { width: SizeValue.fill, height: metrics.lineHeight });
        if (this.showLineNumbers) {
            let slot = $eq.collections.count(this.folds) > 0 || !(this.onFoldPressed == null) ? CodeBlock.foldSlot : 0;
            let numbers = new Row(4, 'end', 'center', false, null, new EdgeInsets(0, 0, Math.fround(slot + 12), 0), { width: SizeValue.fixed(metrics.gutterWidth), height: SizeValue.fixed(metrics.lineHeight) });
            this.addNumber(numbers, $eq.text.plain((this.firstLineNumber + line | 0), 'int32'), this.markerFor(line), metrics, theme);
            row.add(numbers);
        }
        let text = new Stack('topStart', { width: SizeValue.fill, height: SizeValue.fixed(metrics.lineHeight) });
        text.add(new Positioned(new Box(new BoxStyle({ width: SizeValue.fixed(CodeBlock.widthFor(Math.fround(Math.fround(this.cellsOf(line).width) * metrics.columnWidth), metrics)), height: SizeValue.fixed(metrics.lineHeight) }), this.lineRow(this.document, this.highlighter ?? new CodeHighlighter(this.language), line, metrics, CodeBlock.inkFor(this.inverse, theme), theme, false, null)), 0, null, null, -scrolled));
        row.add(new Flexible(new Box(new BoxStyle({ width: SizeValue.fill, height: SizeValue.fixed(metrics.lineHeight), clip: true }), text)));
        return new Box(new BoxStyle({ width: SizeValue.fill, height: SizeValue.fixed(metrics.lineHeight), background: CodeBlock.surfaceFor(this.inverse, theme) }), row);
    }

    foldAt(line: number) {
        if (this._foldsByHeader == null) {
            this._foldsByHeader = $eq.collections.dictionary<number, CodeFold>();
            for (const fold of $eq.collections.sequenceWalk(this.folds)) $eq.mapSet(this._foldsByHeader, fold.startLine, fold);
        }
        let found!: CodeFold; 
        return (($0) => ($0.has(line) ? ((found = $0.get(line)), true) : ((found = null!), false)))(this._foldsByHeader) ? found : null;
    }

    isFolded(line: number) {
        this._foldedHeaders ?? (this._foldedHeaders = $eq.collections.hashSetOf<number>([...this.foldedLines]));
        return this._foldedHeaders.has(line);
    }

    foldChevron(fold: CodeFold, metrics: CodeBlock$CodeMetrics, theme: any) {
        let slot = new Row(0, 'start', 'center', false, null, null, { width: SizeValue.fixed(CodeBlock.foldSlot), height: SizeValue.fill, main: 'end', cross: 'center' });
        let folded = this.isFolded(fold.startLine);
        let from = this.firstLineNumber + fold.startLine | 0;
        let to = this.firstLineNumber + fold.endLine | 0;
        slot.add(new Icon(IconGlyph.fromIcons(folded ? 'chevronRight' : 'chevronDown'), Math.min(16, metrics.lineHeight), this.inverse ? CodeBlock.codeInkMuted : theme.textMuted));
        let box: VisualNode = slot;
        let pressed: any; 
        return (pressed = this.onFoldPressed) != null ? new Pressable(box, () => pressed(fold.startLine), folded ? SdkStrings.unfoldLines(from, to) : SdkStrings.foldLines(from, to), null, false, !folded, 'button', false) : box;
    }

    static keyOf(row: number) {
        return $eq.text.plain(row, 'int32');
    }

    rowView(row: number, highlighter: CodeHighlighter, fillerHighlighter: any, metrics: CodeBlock$CodeMetrics, ink: ColorToken, theme: any) {
        let shown = this.rowAt(row);
        let key = CodeBlock.keyOf(row);
        if (shown.kind === 'line') return this.lineRow(this.document, highlighter, shown.line, metrics, ink, theme, true, key);
        if (shown.kind === 'placeholder') return this.placeholderRow(shown, metrics, theme, key);
        let fillers: any; let colours: any; 
        if (shown.sourceLine >= 0 && (fillers = this.fillerDocument) != null && (colours = fillerHighlighter) != null && shown.sourceLine < fillers.lineCount) return this.lineRow(fillers, colours, shown.sourceLine, metrics, ink, theme, false, key);
        return this.fillerRow(shown, metrics, theme, key);
    }

    fillerRow(shown: CodeRow, metrics: CodeBlock$CodeMetrics, theme: any, key: string) {
        let row = new Row(0, 'start', 'center', false, null, null, { width: SizeValue.fill, height: metrics.lineHeight, cross: 'center' });
        let label: any; 
        if ((label = shown.label) != null) row.add(new Box(new BoxStyle({ padding: EdgeInsets.symmetric(Space.fromFloat(12), Space.fromFloat(0)) }), this.muted(label, metrics, theme)));
        return new Box(new BoxStyle({ width: SizeValue.fill, height: metrics.lineHeight, background: this.fillerColor }), row, { key: key });
    }

    placeholderRow(shown: CodeRow, metrics: CodeBlock$CodeMetrics, theme: any, key: string) {
        let label = shown.label ?? SdkStrings.hiddenLines(shown.count);
        let row = new Row(0, 'start', 'center', false, null, null, { width: SizeValue.fill, height: metrics.lineHeight, cross: 'center' });
        row.add(new Box(new BoxStyle({ padding: EdgeInsets.symmetric(Space.fromFloat(12), Space.fromFloat(0)) }), this.muted(label, metrics, theme)));
        let box: VisualNode = new Box(new BoxStyle({ width: SizeValue.fill, height: metrics.lineHeight, background: this.fillerColor }), row, { key: key });
        let pressed: any; 
        return (pressed = this.onPlaceholderPressed) != null ? new Pressable(box, () => pressed(shown.line), label, null, false, null, 'button', true, false, null, { key: key }) : box;
    }

    static markerOf(fold: CodeFold) {
        return fold.placeholder ?? '⋯';
    }

    foldMarker(fold: CodeFold, metrics: CodeBlock$CodeMetrics, theme: any) {
        let spaced = new Row(0, 'start', 'center', false, null, null, { height: SizeValue.fill, cross: 'center' });
        spaced.add(Spacer.fixed(Space.fromFloat(4)));
        spaced.add(new Box(new BoxStyle({ padding: EdgeInsets.symmetric(Space.fromFloat(4), Space.fromFloat(0)), background: theme.colors('primary').subtle, cornerRadius: new CornerRadii(theme.shape('small')) }), this.muted(CodeBlock.markerOf(fold), metrics, theme)));
        let marker: VisualNode = spaced;
        let pressed: any; 
        return (pressed = this.onFoldPressed) != null ? new Pressable(marker, () => pressed(fold.startLine), SdkStrings.unfoldLines(this.firstLineNumber + fold.startLine | 0, this.firstLineNumber + fold.endLine | 0), null, false, false, 'button', false) : marker;
    }

    muted(text: string, metrics: CodeBlock$CodeMetrics, theme: any) {
        return new Text(text, 'labelSmall', this.inverse ? CodeBlock.codeInkMuted : theme.textMuted, 1, null, false, false, null, 0, false, false, null, null, null, { mono: true, styleOverride: metrics.style });
    }

    static widthFor(text: number, metrics: CodeBlock$CodeMetrics) {
        return Math.fround(Math.fround(Math.fround(metrics.contentLeft + text) + metrics.columnWidth) + metrics.contentLeft);
    }

    lineRow(document: CodeDocument, highlighter: CodeHighlighter, index: number, metrics: CodeBlock$CodeMetrics, ink: ColorToken, theme: any, selectable: boolean, key: any) {
        let text = document.line(index);
        let tokens = highlighter.tokensFor(document, index, this.colorBrackets);
        let [inkAt, inks] = this.inksOn(selectable ? this.decorations : this.fillerDecorations, selectable, index, text.length, ink, theme);
        let fold = selectable && this.isFolded(index) ? this.foldAt(index) : null;
        let own = (document === this.document);
        let kept: any; let said: any; 
        let hints = own && (kept = this.lineCells) != null && (($0) => (($0 != null && $eq.collections.count($0) > 0) && (said = $0, true)))(kept(index).hints) ? said : null;
        let past = hints == null || !selectable ? null : this.inkPast(index, text.length, theme);
        let seen = text.length <= CodeBlock.longLine ? null : this.seenOf(own ? this.cellsOf(index) : this.fillerCellsOf(index), metrics);
        return new Memo($eq.held([text, tokens, [inkAt, inkAt == null ? null : inks], [fold, fold == null ? null : this.onFoldPressed, this.firstLineNumber], [hints, past], [metrics, ink, this.inverse, this.tabSize], seen], ($v: any) => $eq.text.tuple($v, [null, $eq.text.collection, ($v: any) => $eq.text.tuple($v, [($v: any) => $v == null ? '' : 'System.Int32[]', ($v: any) => $v == null ? '' : 'System.Collections.Generic.List`1[eQuantic.UI.Primitives.ColorToken]']), ($v: any) => $eq.text.tuple($v, [null, ($v: any) => $v == null ? '' : 'System.Action`1[System.Int32]', 'int32']), ($v: any) => $eq.text.tuple($v, [$eq.text.collection]), ($v: any) => $eq.text.tuple($v, [null, null, null, 'int32']), ($v: any) => $eq.text.tuple($v, ['int32', 'int32'])])), () => this.lineRowAt(text, tokens, own ? this.cellsOf(index) : this.fillerCellsOf(index), seen, metrics, ink, theme, inkAt, inks, past, fold), { key: key });
    }

    lineRowAt(text: string, tokens: CodeToken[], cells: CodeLineCells, seen: any, metrics: CodeBlock$CodeMetrics, ink: ColorToken, theme: any, inkAt: any, inks: ColorToken[], past: any, fold: any) {
        let lineHeight = metrics.lineHeight;
        let row = new Row(0, 'start', 'center', false, null, EdgeInsets.symmetric(Space.fromFloat(metrics.contentLeft), Space.fromFloat(0)), { height: lineHeight, cross: 'center' });
        let code = new CodeLineText(row, ink, metrics.style);
        let from: any; 
        let at = (from = seen) != null ? cells.columnAt(Math.fround(from[0])) : 0;
        let to: any; 
        let last = (to = seen) != null ? cells.columnAt(Math.fround(to[1])) : text.length;
        if (at > 0) code.place(Spacer.fixed(Space.fromFloat(Math.fround(Math.fround(CodeBlock.cellsBefore(cells, at)) * metrics.columnWidth))));
        for (const token of $eq.collections.sequenceWalk(tokens)) {
            if (token.start >= last) break;
            let start = $eq.num.clamp(token.start, at, last, 'int32');
            let end = $eq.num.clamp(token.end, start, last, 'int32');
            if (start > at) this.addStretch(code, cells, at, start, ink, metrics.style, metrics, theme, inkAt, inks);
            this.addStretch(code, cells, start, end, this.inverse ? CodeBlock.inverseCode(token.kind, theme) : theme.code(token.kind), metrics.styleOf(token.kind), metrics, theme, inkAt, inks);
            at = end;
        }
        if (at < last) this.addStretch(code, cells, at, last, ink, metrics.style, metrics, theme, inkAt, inks);
        if (last === text.length) for (const hint of $eq.collections.sequenceWalk(cells.hints)) if (hint.position.column >= last) code.place(this.hintView(hint, metrics, theme, past));
        if (text.length === 0) code.write(' ', ink, metrics.style);
        let hidden: any; 
        if ((hidden = fold) != null && last === text.length) code.place(this.foldMarker(hidden, metrics, theme));
        code.end();
        return row;
    }

    cellsOf(line: number) {
        let kept: any; 
        if ((kept = this.lineCells) != null) return kept(line);
        let cells!: CodeLineCells; 
        if ((($0) => ($0.has(line) ? ((cells = $0.get(line)), true) : ((cells = null!), false)))(this._cells)) return cells;
        cells = new CodeLineCells(this.document.line(line), this.tabSize);
        $eq.mapSet(this._cells, line, cells);
        return cells;
    }

    fillerCellsOf(line: number) {
        let cells!: CodeLineCells; 
        if ((($0) => ($0.has(line) ? ((cells = $0.get(line)), true) : ((cells = null!), false)))(this._fillerCells)) return cells;
        cells = new CodeLineCells((this.fillerDocument!).line(line), this.tabSize);
        $eq.mapSet(this._fillerCells, line, cells);
        return cells;
    }

    addGuides(marks: Stack, metrics: CodeBlock$CodeMetrics, theme: any, first: number, last: number, firstLine: number, lastLine: number) {
        let guides = this.indentGuides ?? new CodeIndentGuides(this.document, this.language);
        let line: any; 
        let active = (line = this.activeGuideLine) != null ? guides.around(line, firstLine, lastLine) : null;
        for (let level = 1; level <= CodeBlock.mostGuides; level = level + 1 | 0) {
            let drawn = false;
            let from = -1;
            let stronger = false;
            for (let row = first; row <= (last + 1 | 0); row = row + 1 | 0) {
                let shown: any; 
                let of$ = row <= last && (($0) => (($0 != null && $0.kind === 'line') && (shown = $0, true)))(this.rowAt(row)) ? shown.line : -1;
                let stands = of$ >= 0 && guides.levelOf(of$) >= level;
                let around: any; 
                let isActive = stands && (around = active) != null && around.level === level && of$ >= around.firstLine && of$ <= around.lastLine;
                if (from >= 0 && (!stands || isActive !== stronger)) {
                    marks.add(this.guideAt(level, from, row, stronger, metrics, theme));
                    drawn = true;
                    from = -1;
                }
                if (!stands || from >= 0) continue;
                from = row;
                stronger = isActive;
            }
            if (!drawn) return;
        }
    }

    guideAt(level: number, from: number, to: number, stronger: boolean, metrics: CodeBlock$CodeMetrics, theme: any) {
        return new Positioned(new Box(new BoxStyle({ width: 1, height: Math.fround(Math.fround(to - from | 0) * metrics.lineHeight), background: this.onSurface(stronger ? theme.textMuted : theme.borderStrong) })), Math.fround(metrics.contentTop + Math.fround(Math.fround(from) * metrics.lineHeight)), null, null, $eq.math.roundSingle(Math.fround(metrics.contentLeft + Math.fround(Math.fround(Math.imul((level - 1 | 0), this.tabSize)) * metrics.columnWidth))));
    }

    onSurface(ink: ColorToken) {
        return this.inverse ? new ColorToken(ink.dark, ink.dark) : ink;
    }

    rowAt(row: number) {
        let rows: any; 
        return (rows = this.rows) != null ? rows.rowAt(row) : new CodeRow('line', row);
    }

    rowOf(line: number) {
        return this.rows?.rowOf(line) ?? line;
    }

    shows(line: number) {
        return this.rows?.isVisible(line) ?? true;
    }

    linesIn(first: number, last: number): [number, number] {
        return this.rows?.linesIn(first, last) ?? [first, last];
    }

    window(lineHeight: number): [number, number] {
        return CodeBlock.windowOf(this.rowCount, lineHeight, this.viewportOffset, this.viewportHeight);
    }

    static windowOf(lineCount: number, lineHeight: number, offset: number, viewportHeight: number): [number, number] {
        if (viewportHeight <= 0 || lineHeight <= 0) return [0, lineCount - 1 | 0];
        offset = Math.min(offset, Math.max(0, Math.fround(Math.fround(Math.fround(lineCount) * lineHeight) - viewportHeight)));
        let margin = 8;
        let first = Math.max(0, $eq.num.saturate(Math.floor(Math.fround(offset / lineHeight))) - margin | 0);
        let visible = $eq.num.saturate(Math.ceil(Math.fround(viewportHeight / lineHeight))) + margin * 2 | 0;
        return [first, Math.min(lineCount - 1 | 0, first + visible | 0)];
    }

    static firstCellFrom(left: number, columnWidth: number) {
        return columnWidth <= 0 ? 0 : Math.imul(Math.max(0, $eq.num.saturate(Math.floor(Math.fround(Math.fround(left / columnWidth) / CodeBlock.acrossMargin))) - 1 | 0), CodeBlock.acrossMargin);
    }

    static showsOtherColumns(widest: number, from: number, to: number, columnWidth: number) {
        return widest > CodeBlock.longLine && CodeBlock.firstCellFrom(from, columnWidth) !== CodeBlock.firstCellFrom(to, columnWidth);
    }

    seenOf(cells: CodeLineCells, metrics: CodeBlock$CodeMetrics): [number, number] | null {
        let left: any; 
        if (cells.text.length <= CodeBlock.longLine || cells.width <= CodeBlock.longLine || !((left = this.viewportLeft) != null)) return null;
        let first = CodeBlock.firstCellFrom(left, metrics.columnWidth);
        return [first, first + (this.viewportWidth <= 0 || metrics.columnWidth <= 0 ? CodeBlock.cellsOfTheWidestView : $eq.num.saturate(Math.ceil(Math.fround(this.viewportWidth / metrics.columnWidth))) + 3 * CodeBlock.acrossMargin | 0) | 0];
    }

    static viewportOf(measured: number, height: SizeValue, maxHeight: number) {
        if (measured > 0) return measured;
        let tallest = CodeBlock.tallestViewport;
        if (height.kind === 'fixed') tallest = Math.min(tallest, height.value);
        if (maxHeight > 0) tallest = Math.min(tallest, maxHeight);
        return Math.max(1, tallest);
    }

    static passOf(kind: $CodeDecorationKindValue) {
        return (() => { const $s = kind; if ($s === 'line') return CodeBlock.linePass; if ($s === 'highlight') return CodeBlock.highlightPass; return CodeBlock.outlinePass; })();
    }

    addMarks(marks: Stack, pass: number, metrics: CodeBlock$CodeMetrics, theme: any, first: number, last: number, firstLine: number, lastLine: number, width: SizeValue) {
        for (const decoration of $eq.collections.sequenceWalk(this.decorations)) {
            if (CodeBlock.passOf(decoration.kind) !== pass) continue;
            for (const mark of $eq.collections.sequenceWalk(this.marks(decoration, this.document, (line: number) => this.cellsOf(line), (line: number) => this.shows(line) ? this.rowOf(line) : -1, firstLine, lastLine, metrics, theme, width))) marks.add(mark);
        }
        let fillers: any; 
        if (!((fillers = this.fillerDocument) != null) || $eq.collections.count(this.fillerDecorations) === 0) return;
        let sources: number[] = [];
        let rows: number[] = [];
        let lowest = 2147483647;
        let highest = -1;
        for (let row = first; row <= last; row = row + 1 | 0) {
            let shown = this.rowAt(row);
            if (shown.kind !== 'filler' || shown.sourceLine < 0) continue;
            $eq.collections.listAdd(sources, shown.sourceLine);
            $eq.collections.listAdd(rows, row);
            lowest = Math.min(lowest, shown.sourceLine);
            highest = Math.max(highest, shown.sourceLine);
        }
        if (sources.length === 0) return;
        for (const decoration of $eq.collections.sequenceWalk(this.fillerDecorations)) {
            if (CodeBlock.passOf(decoration.kind) !== pass) continue;
            for (const mark of $eq.collections.sequenceWalk(this.marks(decoration, fillers, (line: number) => this.fillerCellsOf(line), (line: number) => CodeBlock.rowOfSource(sources, rows, line), lowest, highest, metrics, theme, width))) marks.add(mark);
        }
    }

    static rowOfSource(sources: number[], rows: number[], line: number) {
        for (let i = 0; i < sources.length; i = i + 1 | 0) if (sources[i] === line) return rows[i];
        return -1;
    }

    marks(decoration: CodeDecoration, document: CodeDocument, cellsOf: (value: number) => CodeLineCells, rowOf: (value: number) => number, first: number, last: number, metrics: CodeBlock$CodeMetrics, theme: any, rowWidth: SizeValue) {
        const $seq$ = [];
        let start = document.clamp(decoration.range.start);
        let end = document.clamp(decoration.range.end);
        let color = decoration.color ?? this.defaultColor(decoration.kind, theme);
        if (this.inverse) color = new ColorToken(color.dark, color.dark);
        let whole = decoration.kind === 'line';
        let lastTouched = whole && end.line > start.line && end.column === 0 ? end.line - 1 | 0 : end.line;
        for (let line = Math.max(start.line, first); line <= Math.min(lastTouched, last); line = line + 1 | 0) {
            let row = rowOf(line);
            if (row < 0) continue;
            let top = Math.fround(metrics.contentTop + Math.fround(Math.fround(row) * metrics.lineHeight));
            if (whole) {
                $seq$.push(new Positioned(new Box(new BoxStyle({ width: rowWidth, height: metrics.lineHeight, background: color })), top, null, null, 0));
                continue;
            }
            if (!metrics.measured) continue;
            let from = line === start.line ? start.column : 0;
            let to = line === end.line ? end.column : document.line(line).length;
            let point = $eq.equals(start, end) && (($0) => ($0 === 'squiggle' || $0 === 'dots'))(decoration.kind);
            if (to <= from && !point) continue;
            let cells = cellsOf(line);
            let ended = from >= document.line(line).length;
            let at = point && ended ? cells.cellOf(from) : cells.startOf(from);
            let until = point ? at + Math.max(1, ended ? 0 : cells.endOf(from + 1 | 0) - at | 0) | 0 : cells.endOf(to);
            let seen: any; 
            if ((seen = this.seenOf(cells, metrics)) != null && (until < seen[0] || at > seen[1])) continue;
            let left = Math.fround(metrics.contentLeft + Math.fround(Math.fround(at) * metrics.columnWidth));
            let width = Math.fround(Math.fround(until - at | 0) * metrics.columnWidth);
            if (width <= 0 && !(decoration.kind === 'dots')) continue;
            $seq$.push((() => { const $s = decoration.kind; if ($s === 'outline') return new Positioned(new Box(new BoxStyle({ width: width, height: metrics.lineHeight, border: new Border(1, color), cornerRadius: new CornerRadii(2) })), top, null, null, left); if ($s === 'squiggle') return new Positioned(CodeBlock.wave(width, color), Math.fround(Math.fround(top + metrics.lineHeight) - CodeBlock.waveHeight), null, null, left); if ($s === 'dots') return new Positioned(new Drawing(CodeBlock.hintDots, CodeBlock.hintDots.width, CodeBlock.hintDots.height, color), Math.fround(Math.fround(top + metrics.lineHeight) - CodeBlock.hintDots.height), null, null, left); if ($s === 'strike') return new Positioned(new Box(new BoxStyle({ width: width, height: 1, background: color })), Math.fround(top + Math.fround(metrics.lineHeight / 2)), null, null, left); if ($s === 'underline') return new Positioned(new Box(new BoxStyle({ width: width, height: 1, background: color })), Math.fround(Math.fround(top + metrics.lineHeight) - 2), null, null, left); return new Positioned(new Box(new BoxStyle({ width: width, height: metrics.lineHeight, background: color, cornerRadius: new CornerRadii(2) })), top, null, null, left); })());
        }
        return $seq$;
    }

    defaultColor(kind: $CodeDecorationKindValue, theme: any) {
        return (() => { const $s = kind; if ($s === 'squiggle') return theme.colors('destructive').base; if ($s === 'outline') return theme.borderStrong; if ($s === 'strike') return theme.textMuted; if ($s === 'underline') return CodeBlock.inkFor(this.inverse, theme); if ($s === 'line') return theme.colors('primary').subtle; if ($s === 'dots') return theme.textMuted; return theme.colors('warning').subtle; })();
    }

    static wave(width: number, color: ColorToken) {
        let path = $eq.text.stringBuilder('M0 2');
        for (let x = 0; Math.fround(x) < width; x = x + CodeBlock.wavePeriod | 0) path.append(' L').append($eq.text.plain(x + Math.trunc(CodeBlock.wavePeriod / 2) | 0, 'int32')).append(' 0 L').append($eq.text.plain(x + CodeBlock.wavePeriod | 0, 'int32')).append(' 2');
        let wave = new VectorDrawing(0, -1, width, CodeBlock.waveHeight, $eq.held([new VectorShape(path.toString(), VectorPaint.none, VectorPaint.inherit, 1)], '<>z__ReadOnlySingleElementList`1[eQuantic.UI.Primitives.VectorShape]'));
        return new Drawing(wave, width, CodeBlock.waveHeight, color);
    }

    addSpan(code: CodeLineText, cells: CodeLineCells, from: number, to: number, color: ColorToken, style: TypeStyle, columnWidth: number) {
        if (to <= from) return;
        let run = '';
        for (let i = cells.indexOf(from); i < cells.count; i = i + 1 | 0) {
            let element = cells.elementAt(i);
            if (element.start >= to) break;
            if (element.start < from) continue;
            let text = $eq.text.substring(cells.text, element.start, element.end - element.start | 0);
            if (text === '\t') {
                for (let space = 0; space < element.width; space = space + 1 | 0) run += ' ';
            } else if (element.width > 1 && columnWidth > 0) {
                code.write(run, color, style);
                run = '';
                i = this.addWide(code, cells, i, to, color, style, columnWidth);
            } else run += text;
        }
        code.write(run, color, style);
    }

    addWide(code: CodeLineText, cells: CodeLineCells, index: number, to: number, color: ColorToken, style: TypeStyle, columnWidth: number) {
        let last = index;
        if (CodeBlock.isWideLetter(cells, index) && this.spacesLetters(style)) {
            while ((last + 1 | 0) < cells.count && ((last - index | 0) + 1 | 0) < CodeBlock.mostWideLetters && cells.elementAt(last + 1 | 0).start < to && CodeBlock.isWideLetter(cells, last + 1 | 0)) last = last + 1 | 0;
        }
        if (last === index) {
            CodeBlock.addBoxed(code, cells, index, color, style, columnWidth);
            return last;
        }
        if (this.addSpaced(code, cells, index, last, color, style, columnWidth)) return last;
        let from = index;
        let advance = (this._measure!)(CodeBlock.textOf(cells, index), style);
        for (let i = index + 1 | 0; i <= (last + 1 | 0); i = i + 1 | 0) {
            let next = i > last ? -1 : (this._measure!)(CodeBlock.textOf(cells, i), style);
            if (next === advance) continue;
            if (from === index && i > last || !this.addSpaced(code, cells, from, i - 1 | 0, color, style, columnWidth)) for (let each = from; each < i; each = each + 1 | 0) CodeBlock.addBoxed(code, cells, each, color, style, columnWidth);
            from = i;
            advance = next;
        }
        return last;
    }

    addSpaced(code: CodeLineText, cells: CodeLineCells, from: number, last: number, color: ColorToken, style: TypeStyle, columnWidth: number) {
        if (last === from) return false;
        let start = cells.elementAt(from).start;
        let letters = $eq.text.substring(cells.text, start, cells.elementAt(last).end - start | 0);
        let width = Math.fround(Math.fround(Math.imul(2, letters.length)) * columnWidth);
        let spaced = $eq.withPatch(style, { tracking: this.spaceBetween(letters, width, style) });
        if (Math.abs(Math.fround((this._measure!)(letters, spaced) - width)) > Math.fround(Math.fround(Math.fround(letters.length) * CodeBlock.spaceStep) + Math.fround(0.1))) return false;
        code.place(new Box(new BoxStyle({ width: width }), CodeLineText.textOf(letters, color, spaced)));
        return true;
    }

    static addBoxed(code: CodeLineText, cells: CodeLineCells, index: number, color: ColorToken, style: TypeStyle, columnWidth: number) {
        return code.place(new Box(new BoxStyle({ width: Math.fround(Math.fround(cells.elementAt(index).width) * columnWidth) }), CodeLineText.textOf(CodeBlock.textOf(cells, index), color, style)));
    }

    static textOf(cells: CodeLineCells, index: number) {
        let element = cells.elementAt(index);
        return $eq.text.substring(cells.text, element.start, element.end - element.start | 0);
    }

    spaceBetween(letters: string, width: number, style: TypeStyle) {
        let advance = (this._measure!)($eq.text.substring(letters, 0, 1), style);
        return Math.fround(Math.floor(Math.fround(Math.fround(Math.fround(Math.fround(width - CodeBlock.spaceStep) / Math.fround(letters.length)) - advance) / CodeBlock.spaceStep)) * CodeBlock.spaceStep);
    }

    static isWideLetter(cells: CodeLineCells, index: number) {
        let element = cells.elementAt(index);
        return element.width === 2 && (element.end - element.start | 0) === 1 && (/^\p{L}$/u.test(cells.text[element.start]));
    }

    spacesLetters(style: TypeStyle) {
        this._spacesLetters ?? (this._spacesLetters = (this._measure!)('00', $eq.withPatch(style, { tracking: Math.fround(style.tracking + 1) })) > (this._measure!)('00', style));
        return $eq.nullable.value(this._spacesLetters);
    }

    selectedOn(selectable: boolean, line: number, length: number, ink: ColorToken, theme: any): [[number, number][], ColorToken] {
        let stretches: [number, number][] = [];
        let on: any; 
        if (!selectable || !((on = theme.onSelection) != null)) return [stretches, ink];
        for (const selection of $eq.collections.sequenceWalk(this.selections)) {
            if (selection.isEmpty) continue;
            let start = selection.start;
            let end = selection.end;
            if (line < start.line || line > end.line) continue;
            $eq.collections.listAdd(stretches, [line === start.line ? start.column : 0, line === end.line ? end.column : length]);
        }
        return [stretches, this.selectedInk(on)];
    }

    selectedInk(on: ColorToken) {
        return this.inverse ? new ColorToken(on.dark, on.dark) : on;
    }

    inkPast(line: number, length: number, theme: any) {
        let on: any; 
        if (length === 0 || !((on = theme.onSelection) != null)) return null;
        for (const selection of $eq.collections.sequenceWalk(this.selections)) if (CodePosition.opLessThan(selection.start, new CodePosition(line, length)) && selection.end.line > line) return this.selectedInk(on);
        return null;
    }

    inksOn(decorations: CodeDecoration[], selectable: boolean, line: number, length: number, ink: ColorToken, theme: any): [number[] | null, ColorToken[]] {
        let inks = [ink];
        let covered: [number, number, ColorToken][] = [];
        for (const decoration of $eq.collections.sequenceWalk(decorations)) {
            let own: any; 
            if (!((own = decoration.ink) != null)) continue;
            let start = decoration.range.start;
            let end = decoration.range.end;
            if (line < start.line || line > end.line) continue;
            $eq.collections.listAdd(covered, [line === start.line ? start.column : 0, line === end.line ? end.column : length, this.inverse ? new ColorToken(own.dark, own.dark) : own]);
        }
        let [selected, selectedInk] = this.selectedOn(selectable, line, length, ink, theme);
        for (const stretch of $eq.collections.listWalk(selected)) $eq.collections.listAdd(covered, [stretch[0], stretch[1], selectedInk]);
        if (covered.length === 0) return [null, inks];
        let at = new Array(length).fill(0);
        for (const stretch of $eq.collections.listWalk(covered)) {
            $eq.collections.listAdd(inks, stretch[2]);
            let from = $eq.num.clamp(stretch[0], 0, length, 'int32');
            let to = $eq.num.clamp(stretch[1], from, length, 'int32');
            for (let i = from; i < to; i = i + 1 | 0) { const $0 = at, $1 = i, $2 = inks.length - 1 | 0; ($0[$1 >= 0 && $1 < $0?.length ? $1 : $eq.collections.arrayIndex($0, $1)] = $2); }
        }
        return [at, inks];
    }

    addSpans(code: CodeLineText, cells: CodeLineCells, from: number, to: number, color: ColorToken, style: TypeStyle, columnWidth: number, inkAt: any, inks: ColorToken[]) {
        if (inkAt == null) {
            this.addSpan(code, cells, from, to, color, style, columnWidth);
            return;
        }
        let at = from;
        while (at < to) {
            let index = inkAt[at];
            let end = at + 1 | 0;
            while (end < to && inkAt[end] === index) end = end + 1 | 0;
            this.addSpan(code, cells, at, end, index === 0 ? color : inks[index], style, columnWidth);
            at = end;
        }
    }

    static cellsBefore(cells: CodeLineCells, column: number) {
        let before = cells.startOf(column);
        for (const hint of $eq.collections.sequenceWalk(cells.hints)) if (hint.position.column === column) before = before - hint.cells | 0;
        return before;
    }

    addStretch(code: CodeLineText, cells: CodeLineCells, from: number, to: number, color: ColorToken, style: TypeStyle, metrics: CodeBlock$CodeMetrics, theme: any, inkAt: any, inks: ColorToken[]) {
        let at = from;
        for (const hint of $eq.collections.sequenceWalk(cells.hints)) {
            let column = hint.position.column;
            if (column < from || column >= to) continue;
            if (column > at) this.addSpans(code, cells, at, column, color, style, metrics.columnWidth, inkAt, inks);
            let ink = !(inkAt == null) && column > 0 && inkAt[column - 1 | 0] === inkAt[column] ? inkAt[column] : 0;
            code.place(this.hintView(hint, metrics, theme, ink === 0 ? null : inks[ink]));
            at = column;
        }
        this.addSpans(code, cells, at, to, color, style, metrics.columnWidth, inkAt, inks);
    }

    hintView(hint: CodeInlayHint, metrics: CodeBlock$CodeMetrics, theme: any, ink: any) {
        let quiet = this.inverse ? CodeBlock.codeInkMuted : theme.textSecondary;
        let style = $eq.withPatch(metrics.style, { size: Math.fround(metrics.style.size * 0.8999999761581421) });
        let label = new Row(0, 'start', 'center', false, null, null, { height: SizeValue.fill, cross: 'center', main: 'center' });
        label.add(CodeLineText.textOf(hint.label, ink ?? quiet, style));
        return new Box(new BoxStyle({ width: Math.fround(Math.fround(hint.cells) * metrics.columnWidth), height: SizeValue.fill, padding: new EdgeInsets(hint.spaceBefore ? metrics.columnWidth : 0, 0, hint.spaceAfter ? metrics.columnWidth : 0, 0) }), new Box(new BoxStyle({ width: SizeValue.fill, height: SizeValue.fill, background: quiet.withOpacity(CodeBlock.hintWash), cornerRadius: new CornerRadii(theme.shape('small')) }), label));
    }

    markerFor(line: number) {
        for (const marker of $eq.collections.sequenceWalk(this.gutterMarkers)) if (marker.line === line) return marker;
        return null;
    }

    gutterColor(kind: $CodeGutterKindValue, theme: any) {
        let token = CodeBlock.gutterToken(kind, theme);
        return this.inverse ? new ColorToken(token.dark, token.dark) : token;
    }

    static gutterToken(kind: $CodeGutterKindValue, theme: any) {
        return (() => { const $s = kind; if ($s === 'breakpoint') return theme.colors('destructive').base; if ($s === 'breakpointDisabled') return theme.borderStrong; if ($s === 'error') return theme.colors('destructive').base; if ($s === 'warning') return theme.colors('warning').base; if ($s === 'added') return theme.colors('success').base; if ($s === 'modified') return theme.colors('info').base; if ($s === 'removed') return theme.colors('destructive').subtle; return theme.colors('primary').base; })();
    }

    static inkFor(inverse: boolean, theme: any) {
        return inverse ? CodeBlock.codeInk : theme.textPrimary;
    }

    static selectionFor(inverse: boolean, theme: any) {
        return inverse ? new ColorToken(theme.selection.dark, theme.selection.dark) : theme.selection;
    }

    static occurrenceFor(inverse: boolean, theme: any, kind: $CodeOccurrenceKindValue) {
        let wash = kind === 'write' ? theme.colors('primary').base.withOpacity(Math.fround(0.09)) : theme.textMuted.withOpacity(Math.fround(0.12));
        return inverse ? new ColorToken(wash.dark, wash.dark) : wash;
    }

    static surfaceFor(inverse: boolean, theme: any) {
        return inverse ? CodeBlock.codeSlab : theme.surfaceSubtle;
    }

    static inverseCode(kind: $CodeTokenKindValue, theme: any) {
        let token = theme.code(kind);
        return new ColorToken(token.dark, token.dark);
    }
}

