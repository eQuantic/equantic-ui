import { $eq, $SizeVariantValue, Box, BoxStyle, BuildContext, CornerRadii, Directionality, EdgeInsets, Flexible, Icon, IconGlyph, KeyChord, Point, Positioned, Rect, Row, ScrollView, Shortcut, Size, SizeValue, Stack, StatefulComponent, Text, TextEntry, UiComponent, VisualNode } from "../runtime-exports";
import { CodeBlock } from "./CodeBlock";
import { CodeCompletion } from "./CodeCompletion";
import { CodeCompletionView$build } from "./CodeCompletionView$build";
import { CodeCompletionView$columnsOf } from "./CodeCompletionView$columnsOf";
import { CodeCompletionView$documentationLineOf } from "./CodeCompletionView$documentationLineOf";
import { CodeCompletionView$documentationLinesOf } from "./CodeCompletionView$documentationLinesOf";
import { CodeCompletionView$entryColumns } from "./CodeCompletionView$entryColumns";
import { CodeCompletionView$place } from "./CodeCompletionView$place";
import { CodeCompletionView$widthOf } from "./CodeCompletionView$widthOf";
import { CodeDecoration } from "./CodeDecoration";
import { CodeDiagnostic } from "./CodeDiagnostic";
import { CodeEditorController } from "./CodeEditorController";
import { CodeFold } from "./CodeFold";
import { CodeGoToView$build } from "./CodeGoToView$build";
import { CodeGoToView$lists } from "./CodeGoToView$lists";
import { CodeGoToView$notFoundText } from "./CodeGoToView$notFoundText";
import { CodeGrid } from "./CodeGrid";
import { CodeGutterMarker } from "./CodeGutterMarker";
import { CodeHoverCard$build } from "./CodeHoverCard$build";
import { CodeHoverCard$message } from "./CodeHoverCard$message";
import { CodeHoverCard$severityColor } from "./CodeHoverCard$severityColor";
import { CodeKeyBinding } from "./CodeKeyBinding";
import { CodeKeywordCompletionProvider } from "./CodeKeywordCompletionProvider";
import { CodeLanguages } from "./CodeLanguages";
import { CodeLocation } from "./CodeLocation";
import { CodeNoteBuilder } from "./CodeNoteBuilder";
import { CodeRange } from "./CodeRange";
import { CodeSignatureCard$build } from "./CodeSignatureCard$build";
import { CodeWordCompletionProvider } from "./CodeWordCompletionProvider";
import { IconButton } from "./IconButton";
import { SdkStrings } from "./SdkStrings";
import { CodeSurface } from "../code-surface-node";

export class CodeEditor extends StatefulComponent {
    static $typeId = 'eQuantic.UI.Components.CodeEditor';
    _editor: any = null;
    _findOpen: boolean = false;
    _findText: string = '';
    _offset: number = 0;
    _viewport: number = 0;
    _viewportWidth: number = 0;
    _scrollX: number = 0;
    _listTop: number = 0;
    _listColumns: number = 0;
    _measured: any = null;
    _goToTop: number = 0;
    _handed: any = null;
    _handedAny: boolean = false;
    _put: any[] = [];
    _reported: any = null;
    _diagnosers: any[] = [];
    _explainers: any[] = [];
    _signers: any[] = [];
    _declarers: any[] = [];
    _definers: any[] = [];
    _referrers: any[] = [];
    _folders: any[] = [];
    _bindings: CodeKeyBinding[] = [];
    _toldDocument: any = null;
    _toldSelection: CodeRange = CodeRange.$zero();
    _matches: CodeRange[] = [];
    _matchedIn: any = null;
    _matchedFor: any = null;
    _matchedCase: boolean = false;
    declare initialCode: string;
    declare languageName: any;
    declare onChanged: ((string: string) => void) | null;
    declare onSelectionChanged: ((codeRange: CodeRange) => void) | null;
    declare showLineNumbers: boolean;
    declare firstLineNumber: number;
    declare height: SizeValue;
    declare maxHeight: number;
    declare size: $SizeVariantValue;
    declare inverse: boolean;
    declare readOnly: boolean;
    declare autofocus: boolean;
    declare caption: any;
    declare gutterMarkers: CodeGutterMarker[];
    declare decorations: CodeDecoration[];
    declare matchBrackets: boolean;
    declare search: any;
    declare searchMatchCase: boolean;
    declare onGutterPressed: ((int: number) => void) | null;
    declare completions: any;
    declare diagnostics: CodeDiagnostic[];
    declare diagnosticProviders: any[];
    declare hoverProviders: any[];
    declare signatureProviders: any[];
    declare symbolProviders: any[];
    declare definitionProviders: any[];
    declare referenceProviders: any[];
    declare foldProviders: any[];
    declare onOpenRequested: ((codeLocation: CodeLocation) => void) | null;
    declare keyBindings: CodeKeyBinding[];

    get editor() {
        return this._editor ?? (this._editor = this.create());
    }

    get needle() {
        return this._findOpen && this._findText.length > 0 ? this._findText : this.search;
    }

    constructor(code: any = '', language: any = null, props?: any) {
        super();
        if (this.showLineNumbers === undefined) this.showLineNumbers = true;
        if (this.firstLineNumber === undefined) this.firstLineNumber = 1;
        if (this.height === undefined) this.height = SizeValue.hug;
        if (this.maxHeight === undefined) this.maxHeight = 0;
        if (this.size === undefined) this.size = 'small';
        if (this.inverse === undefined) this.inverse = false;
        if (this.readOnly === undefined) this.readOnly = false;
        if (this.autofocus === undefined) this.autofocus = false;
        if (this.gutterMarkers === undefined) this.gutterMarkers = [];
        if (this.decorations === undefined) this.decorations = [];
        if (this.matchBrackets === undefined) this.matchBrackets = true;
        if (this.searchMatchCase === undefined) this.searchMatchCase = false;
        if (this.diagnostics === undefined) this.diagnostics = [];
        if (this.diagnosticProviders === undefined) this.diagnosticProviders = [];
        if (this.hoverProviders === undefined) this.hoverProviders = [];
        if (this.signatureProviders === undefined) this.signatureProviders = [];
        if (this.symbolProviders === undefined) this.symbolProviders = [];
        if (this.definitionProviders === undefined) this.definitionProviders = [];
        if (this.referenceProviders === undefined) this.referenceProviders = [];
        if (this.foldProviders === undefined) this.foldProviders = [];
        if (this.keyBindings === undefined) this.keyBindings = [];
        this.initialCode = code;
        this.languageName = language;
        if (props && typeof props === 'object') Object.assign(this, props);
    }

    build(context: BuildContext) {
        let editor = this.editor;
        editor.readOnly = this.readOnly;
        this.handProviders(editor.completion);
        this.handIntelligence(editor);
        this.handKeyBindings(editor);
        let highlighter = editor.highlighter;
        let metrics = CodeBlock.metricsFor(context, this.size, this.showLineNumbers, (this.firstLineNumber + editor.document.lineCount | 0) - 1 | 0);
        let folds = editor.folding.regions;
        if (this.showLineNumbers) metrics = metrics.with({ gutterWidth: Math.fround(metrics.gutterWidth + 20) });
        editor.grid = new CodeGrid(new Point(metrics.contentLeft, metrics.contentTop), new Size(metrics.columnWidth, metrics.lineHeight));
        let bounded = this.height.kind !== 'hug';
        let windowed = bounded || this.maxHeight > 0;
        if (!windowed) {
            this._offset = 0;
            this._viewport = 0;
        }
        let shown = editor.grid.rows;
        let rowCount = shown?.rowCount ?? editor.document.lineCount;
        let [firstRow, lastRow] = CodeBlock.windowOf(rowCount, metrics.lineHeight, this._offset, this._viewport);
        let [first, last] = shown?.linesIn(firstRow, lastRow) ?? [firstRow, lastRow];
        let matches = this.matchesOf(editor, this.needle);
        let block = new CodeBlock('', null, { document: editor.document, language: highlighter.language, decorations: this.marks(editor, matches, first, last, context.theme), showLineNumbers: this.showLineNumbers, firstLineNumber: this.firstLineNumber, standalone: false, size: this.size, inverse: this.inverse, gutterMarkers: this.gutter(editor, first, last), onGutterPressed: this.onGutterPressed, rows: shown, folds: folds, foldedLines: CodeEditor.foldedLines(editor, folds), onFoldPressed: (line: number) => editor.folding.toggle(line), highlighter: highlighter, metrics: metrics, viewportOffset: this._offset, viewportHeight: this._viewport, viewportWidth: this._viewportWidth, activeLines: editor.caretLinesIn(first, last), selectionBands: editor.selectionBandsIn(first, last), selections: editor.selectionsIn(first, last), widestLine: editor.widestLine });
        let completion = editor.completion;
        let offered: VisualNode | null = null;
        let offeredAt = Point.zero;
        let highlighted = -1;
        let listAbove: boolean | null = null;
        let codeHeight = Math.fround(Math.fround(2 * metrics.contentTop) + Math.fround(Math.fround(rowCount) * metrics.lineHeight));
        let surfaceHeight = bounded ? Math.max(codeHeight, this._viewport) : codeHeight;
        let viewTop = windowed ? this._offset : 0;
        let viewBottom = windowed && this._viewport > 0 ? Math.min(Math.fround(this._offset + this._viewport), surfaceHeight) : surfaceHeight;
        this.reportView(editor, windowed);
        if (completion.isOpen && completion.selected >= 0) {
            let items = completion.items;
            if (!(items === this._measured)) {
                this._measured = items;
                this._listColumns = Math.max(this._listColumns, CodeCompletionView$columnsOf(items));
            }
            this._listColumns = Math.max(this._listColumns, CodeCompletionView$entryColumns($eq.collections.item(items, completion.selected).item));
            let width = CodeCompletionView$widthOf(metrics, this._listColumns);
            if (this._viewportWidth > 0) width = Math.min(width, this._viewportWidth);
            let documentation = $eq.collections.item(items, completion.selected).item.documentation;
            let documentationLines = (documentation != null && documentation.length > 0) ? CodeCompletionView$documentationLinesOf(context, metrics, documentation, width) : 0;
            let [x, y, rows, above, documentationShown] = CodeCompletionView$place(metrics, editor.caretRect(completion.start), viewTop, viewBottom, this._scrollX, this._viewportWidth, Math.min(12, $eq.collections.count(items)), width, documentationLines, CodeCompletionView$documentationLineOf(context, metrics));
            let selected = completion.selected;
            if (selected < this._listTop) this._listTop = selected;
            if (selected >= (this._listTop + rows | 0)) this._listTop = (selected - rows | 0) + 1 | 0;
            this._listTop = Math.max(0, Math.min(this._listTop, $eq.collections.count(items) - rows | 0));
            completion.pageSize = rows;
            offered = CodeCompletionView$build(context, completion, metrics, this._listTop, rows, width, above, documentation, documentationShown, (index: number) => this.pick(editor, index));
            offeredAt = new Point(x, y);
            highlighted = selected - this._listTop | 0;
            listAbove = above;
        } else {
            this._listTop = 0;
            this._listColumns = 0;
            this._measured = null;
        }
        let notes: Positioned[] = [];
        let hover = editor.hover;
        if (hover.isOpen && offered == null) {
            let [card, cardWidth, cardHeight] = CodeHoverCard$build(context, hover, metrics, this._viewportWidth);
            let at: any; 
            if ((at = CodeNoteBuilder.place(editor.caretRect(hover.range.start), viewTop, viewBottom, this._scrollX, this._viewportWidth, cardWidth, cardHeight, null)) != null) $eq.collections.listAdd(notes, new Positioned(card, at.y, null, null, at.x));
        }
        let nothing: any; 
        if ((nothing = editor.goTo.notFound) != null && !hover.isOpen && offered == null) {
            let [said, saidWidth, saidHeight] = CodeHoverCard$message(context, metrics, CodeGoToView$notFoundText(nothing), this._viewportWidth);
            let at: any; 
            if ((at = CodeNoteBuilder.place(editor.caretRect(nothing.at), viewTop, viewBottom, this._scrollX, this._viewportWidth, saidWidth, saidHeight, null)) != null) $eq.collections.listAdd(notes, new Positioned(said, at.y, null, null, at.x));
        }
        let signatures = editor.signatureHelp;
        if (signatures.isOpen && !(signatures.signature == null) && !hover.isOpen) {
            let [panel, panelWidth, panelHeight] = CodeSignatureCard$build(context, signatures, metrics, this._viewportWidth);
            let at: any; 
            if ((at = CodeNoteBuilder.place(editor.caretRect(editor.caret), viewTop, viewBottom, this._scrollX, this._viewportWidth, panelWidth, panelHeight, listAbove)) != null) $eq.collections.listAdd(notes, new Positioned(panel, at.y, null, null, at.x));
        }
        let surface: VisualNode = new CodeSurface(block, editor, { autofocus: this.autofocus, label: this.caption ?? SdkStrings.codeEditor, caretColor: CodeBlock.inkFor(this.inverse, context.theme), onChanged: () => this.setState(() => this.notify(editor)), options: offered, optionsOrigin: offeredAt, highlightedOption: highlighted, notes: notes });
        let viewport: VisualNode = new ScrollView(surface, 'horizontal', { width: SizeValue.fill, fillViewport: true, onViewportChanged: (width: number) => {
            if (Math.abs(Math.fround(width - this._viewportWidth)) < 1) return;
            this.setState(() => this._viewportWidth = width);
        }, onScrolled: (offset: number) => {
            if (Math.abs(Math.fround(offset - this._scrollX)) < 1) return;
            if (editor.completion.isOpen || editor.hover.isOpen || editor.signatureHelp.isOpen) this.setState(() => this._scrollX = offset); else this._scrollX = offset;
            this.reportView(editor, windowed);
        }, request: editor.horizontalScroll });
        let row = new Row(0, 'start', 'center', false, null, null, { width: SizeValue.fill, cross: 'stretch' });
        if (this.showLineNumbers) row.add(block.gutter(context));
        row.add(new Flexible(viewport));
        viewport = row;
        if (windowed) {
            viewport = new Box(new BoxStyle({ width: SizeValue.fill, height: bounded ? SizeValue.fill : SizeValue.hug, maxHeight: !bounded && this.maxHeight > 0 ? SizeValue.fixed(this.maxHeight) : SizeValue.hug }), new ScrollView(viewport, 'vertical', { width: SizeValue.fill, height: bounded ? SizeValue.fill : SizeValue.hug, fillViewport: true, onScrolled: (offset: number) => {
                if (Math.abs(Math.fround(offset - this._offset)) < 1) return;
                this.setState(() => this._offset = offset);
                this.reportView(editor, windowed);
            }, request: editor.verticalScroll, onViewportChanged: (height: number) => {
                if (Math.abs(Math.fround(height - this._viewport)) < 1) return;
                this.setState(() => this._viewport = height);
            } }));
        }
        surface = new Box(new BoxStyle({ width: SizeValue.fill, height: bounded ? SizeValue.fill : SizeValue.hug, background: CodeBlock.surfaceFor(this.inverse, context.theme), cornerRadius: new CornerRadii(context.theme.shape('medium')), clip: true }), viewport);
        let capped = bounded && this.maxHeight > 0;
        let layers = new Stack('topStart', { width: SizeValue.fill, height: SizeValue.fill });
        layers.add(surface);
        let corner: any; 
        if ((corner = CodeBlock.corner(this.caption, null, this.inverse, context.theme)) != null) layers.add(corner);
        if (this._findOpen) {
            let found = this._findText.length > 0 ? matches : [];
            layers.add(new Positioned(this.findBar(context, editor, found), 8, 8));
        }
        let goTo = editor.goTo;
        if (goTo.isOpen) {
            let width = this._viewportWidth > 0 ? Math.min(560, Math.max(Math.fround(16 * 12), Math.fround(this._viewportWidth - Math.fround(2 * 16)))) : 560;
            if (goTo.selected >= 0) {
                if (goTo.selected < this._goToTop) this._goToTop = goTo.selected;
                if (goTo.selected >= (this._goToTop + 10 | 0)) this._goToTop = (goTo.selected - 10 | 0) + 1 | 0;
            }
            this._goToTop = Math.max(0, Math.min(this._goToTop, $eq.collections.count(goTo.entries) - 10 | 0));
            goTo.pageSize = 10;
            let centred = new Row(0, 'center', 'center', false, null, null, { width: SizeValue.fill });
            centred.add(CodeGoToView$build(context, editor, metrics, width, this._goToTop, (typed: string) => this.setState(() => goTo.query = typed), () => this.setState(() => {
                if (goTo.accept()) this.notify(editor);
            }), () => this.setState(() => goTo.dismiss()), (index: number) => this.setState(() => {
                goTo.select(index);
                if (goTo.accept()) this.notify(editor);
            })));
            layers.add(new Positioned(centred, 8, 0, null, 0));
        } else this._goToTop = 0;
        let keyed: VisualNode = layers;
        keyed = this.goToKey(keyed, 'ArrowDown', goTo.isOpen, () => goTo.selectNext());
        keyed = this.goToKey(keyed, 'ArrowUp', goTo.isOpen, () => goTo.selectPrevious());
        keyed = this.goToKey(keyed, 'PageDown', goTo.isOpen, () => goTo.selectNextPage());
        keyed = this.goToKey(keyed, 'PageUp', goTo.isOpen, () => goTo.selectPreviousPage());
        keyed = this.goToKey(keyed, 'Escape', goTo.isOpen, () => goTo.close());
        let placesShown = goTo.isOpen && CodeGoToView$lists(goTo.mode);
        keyed = this.goToKey(keyed, 'F4', placesShown, () => goTo.nextPlace());
        keyed = new Shortcut(keyed, new KeyChord('F4', 1), () => this.setState(() => goTo.previousPlace()), true, placesShown);
        let closable = new Shortcut(keyed, KeyChord.escape, () => this.closeFind(editor), true, this._findOpen);
        let findable = new Shortcut(closable, new KeyChord('f', 4), () => this.setState(() => this._findOpen = true), true);
        return new Directionality('leftToRight', new Box(new BoxStyle({ width: SizeValue.fill, height: this.height, maxHeight: capped ? SizeValue.fixed(this.maxHeight) : SizeValue.hug }), findable));
    }

    create() {
        let $n0: CodeEditorController; 
        let editor = ($n0 = new CodeEditorController(this.initialCode, CodeLanguages.for(this.languageName)), $n0.readOnly = this.readOnly, $n0);
        this._toldDocument = editor.document;
        this._toldSelection = editor.selection;
        editor.completion.changed = $eq.delegates.combine(editor.completion.changed, () => this.setState(() => {}));
        editor.diagnostics.changed = $eq.delegates.combine(editor.diagnostics.changed, () => this.setState(() => {}));
        editor.hover.changed = $eq.delegates.combine(editor.hover.changed, () => this.setState(() => {}));
        editor.signatureHelp.changed = $eq.delegates.combine(editor.signatureHelp.changed, () => this.setState(() => {}));
        editor.snippet.changed = $eq.delegates.combine(editor.snippet.changed, () => this.setState(() => {}));
        editor.goTo.changed = $eq.delegates.combine(editor.goTo.changed, () => this.setState(() => this.tellSelection(editor)));
        editor.scrollRequested = $eq.delegates.combine(editor.scrollRequested, () => this.setState(() => {}));
        editor.definitions.changed = $eq.delegates.combine(editor.definitions.changed, () => this.setState(() => {}));
        editor.folding.changed = $eq.delegates.combine(editor.folding.changed, () => this.setState(() => {}));
        editor.pasted = $eq.delegates.combine(editor.pasted, () => this.setState(() => this.notify(editor)));
        editor.openRequested = $eq.delegates.combine(editor.openRequested, $eq.delegates.bound(this, this.opened));
        return editor;
    }

    opened(place: CodeLocation) {
        return this.onOpenRequested?.(place);
    }

    handIntelligence(editor: CodeEditorController) {
        if (this._reported == null || !CodeEditor.sameProblems(this.diagnostics, this._reported)) {
            this._reported = [...this.diagnostics];
            editor.diagnostics.report(this._reported);
        }
        if (!CodeEditor.sameProviders(this.diagnosticProviders, this._diagnosers)) {
            for (const provider of $eq.collections.listWalk(this._diagnosers)) {
                let at = CodeEditor.indexOfInstance(editor.diagnostics.providers, provider);
                if (at >= 0) $eq.collections.listRemoveAt(editor.diagnostics.providers, at);
            }
            this._diagnosers = [...this.diagnosticProviders];
            for (const provider of $eq.collections.listWalk(this._diagnosers)) $eq.collections.add(editor.diagnostics.providers, provider);
            editor.diagnostics.check();
        }
        if (!CodeEditor.sameProviders(this.hoverProviders, this._explainers)) {
            for (const provider of $eq.collections.listWalk(this._explainers)) {
                let at = CodeEditor.indexOfInstance(editor.hover.providers, provider);
                if (at >= 0) $eq.collections.listRemoveAt(editor.hover.providers, at);
            }
            this._explainers = [...this.hoverProviders];
            for (const provider of $eq.collections.listWalk(this._explainers)) $eq.collections.add(editor.hover.providers, provider);
            editor.hover.dismiss();
        }
        if (!CodeEditor.sameProviders(this.signatureProviders, this._signers)) {
            for (const provider of $eq.collections.listWalk(this._signers)) {
                let at = CodeEditor.indexOfInstance(editor.signatureHelp.providers, provider);
                if (at >= 0) $eq.collections.listRemoveAt(editor.signatureHelp.providers, at);
            }
            this._signers = [...this.signatureProviders];
            for (const provider of $eq.collections.listWalk(this._signers)) $eq.collections.add(editor.signatureHelp.providers, provider);
            editor.signatureHelp.dismiss();
        }
        if (!CodeEditor.sameProviders(this.symbolProviders, this._declarers)) {
            for (const provider of $eq.collections.listWalk(this._declarers)) {
                let at = CodeEditor.indexOfInstance(editor.symbols.providers, provider);
                if (at >= 0) $eq.collections.listRemoveAt(editor.symbols.providers, at);
            }
            this._declarers = [...this.symbolProviders];
            for (const provider of $eq.collections.listWalk(this._declarers)) $eq.collections.add(editor.symbols.providers, provider);
        }
        if (!CodeEditor.sameProviders(this.definitionProviders, this._definers)) {
            for (const provider of $eq.collections.listWalk(this._definers)) {
                let at = CodeEditor.indexOfInstance(editor.definitions.providers, provider);
                if (at >= 0) $eq.collections.listRemoveAt(editor.definitions.providers, at);
            }
            this._definers = [...this.definitionProviders];
            for (const provider of $eq.collections.listWalk(this._definers)) $eq.collections.add(editor.definitions.providers, provider);
            editor.definitions.clearLink();
        }
        if (!CodeEditor.sameProviders(this.referenceProviders, this._referrers)) {
            for (const provider of $eq.collections.listWalk(this._referrers)) {
                let at = CodeEditor.indexOfInstance(editor.references.providers, provider);
                if (at >= 0) $eq.collections.listRemoveAt(editor.references.providers, at);
            }
            this._referrers = [...this.referenceProviders];
            for (const provider of $eq.collections.listWalk(this._referrers)) $eq.collections.add(editor.references.providers, provider);
        }
        if (!CodeEditor.sameProviders(this.foldProviders, this._folders)) {
            for (const provider of $eq.collections.listWalk(this._folders)) {
                let at = CodeEditor.indexOfInstance(editor.folding.providers, provider);
                if (at >= 0) $eq.collections.listRemoveAt(editor.folding.providers, at);
            }
            this._folders = [...this.foldProviders];
            for (const provider of $eq.collections.listWalk(this._folders)) $eq.collections.add(editor.folding.providers, provider);
            editor.folding.check();
        }
    }

    handKeyBindings(editor: CodeEditorController) {
        if (CodeEditor.sameBindings(this.keyBindings, this._bindings)) return;
        let list = editor.keyBindings;
        let at = CodeEditor.lastBlockAt(list, this._bindings);
        if (at >= 0) {
            for (let i = 0; i < this._bindings.length; i = i + 1 | 0) $eq.collections.listRemoveAt(list, at);
        } else {
            for (let i = this._bindings.length - 1 | 0; i >= 0; i = i - 1 | 0) {
                let last = CodeEditor.lastIndexOf(list, this._bindings[i]);
                if (last >= 0) $eq.collections.listRemoveAt(list, last);
            }
        }
        this._bindings = [...this.keyBindings];
        for (const binding of $eq.collections.listWalk(this._bindings)) $eq.collections.add(list, binding);
    }

    static lastBlockAt(list: CodeKeyBinding[], block: CodeKeyBinding[]) {
        if (block.length === 0) return -1;
        for (let at = $eq.collections.count(list) - block.length | 0; at >= 0; at = at - 1 | 0) {
            if (CodeEditor.holds(list, block, at)) return at;
        }
        return -1;
    }

    static holds(list: CodeKeyBinding[], block: CodeKeyBinding[], at: number) {
        if (at < 0 || (at + block.length | 0) > $eq.collections.count(list)) return false;
        for (let i = 0; i < block.length; i = i + 1 | 0) {
            if (!$eq.equals($eq.collections.item(list, at + i | 0), block[i])) return false;
        }
        return true;
    }

    static lastIndexOf(list: CodeKeyBinding[], binding: CodeKeyBinding) {
        for (let i = $eq.collections.count(list) - 1 | 0; i >= 0; i = i - 1 | 0) {
            if ($eq.equals($eq.collections.item(list, i), binding)) return i;
        }
        return -1;
    }

    static sameBindings(one: CodeKeyBinding[], other: CodeKeyBinding[]) {
        if ($eq.collections.count(one) !== $eq.collections.count(other)) return false;
        for (let i = 0; i < $eq.collections.count(one); i = i + 1 | 0) if (!$eq.equals($eq.collections.item(one, i), $eq.collections.item(other, i))) return false;
        return true;
    }

    static sameProblems(one: CodeDiagnostic[], other: CodeDiagnostic[]) {
        if ($eq.collections.count(one) !== $eq.collections.count(other)) return false;
        for (let i = 0; i < $eq.collections.count(one); i = i + 1 | 0) if (!$eq.equalsInstance($eq.collections.item(one, i), $eq.collections.item(other, i))) return false;
        return true;
    }

    handProviders(completion: CodeCompletion) {
        if (this._handedAny && CodeEditor.sameProviders(this.completions, this._handed)) return;
        this._handedAny = true;
        let providers = completion.providers;
        for (const provider of $eq.collections.listWalk(this._put)) {
            let at = CodeEditor.indexOfInstance(providers, provider);
            if (at >= 0) $eq.collections.listRemoveAt(providers, at);
        }
        this._put = this.completions == null ? [new CodeKeywordCompletionProvider(), new CodeWordCompletionProvider()] : [...this.completions];
        this._handed = this.completions == null ? null : this._put;
        for (const provider of $eq.collections.listWalk(this._put)) $eq.collections.add(providers, provider);
    }

    static indexOfInstance(providers: any[], provider: any) {
        let at = 0;
        for (const held of $eq.collections.sequenceWalk(providers)) {
            if ((held === provider)) return at;
            at = at + 1 | 0;
        }
        return -1;
    }

    static sameProviders(one: any, other: any) {
        if (one == null || other == null) return one == null && other == null;
        if ($eq.collections.count(one) !== $eq.collections.count(other)) return false;
        for (let i = 0; i < $eq.collections.count(one); i = i + 1 | 0) {
            if (!($eq.collections.item(one, i) === $eq.collections.item(other, i))) return false;
        }
        return true;
    }

    pick(editor: CodeEditorController, index: number) {
        return this.setState(() => {
            if (editor.completion.select(index)) editor.completion.accept();
            this.notify(editor);
        });
    }

    notify(editor: CodeEditorController) {
        if (editor.document !== this._toldDocument) {
            this._toldDocument = editor.document;
            this.onChanged?.(editor.document.text);
        }
        this.tellSelection(editor);
    }

    static foldedLines(editor: CodeEditorController, folds: CodeFold[]) {
        let folded: number[] = [];
        for (const fold of $eq.collections.sequenceWalk(folds)) if (editor.folding.isFolded(fold.startLine)) $eq.collections.listAdd(folded, fold.startLine);
        return folded;
    }

    tellSelection(editor: CodeEditorController) {
        if ($eq.equals(editor.selection, this._toldSelection)) return;
        this._toldSelection = editor.selection;
        this.onSelectionChanged?.(editor.selection);
    }

    gutter(editor: CodeEditorController, first: number, last: number) {
        let problems = editor.diagnostics.items;
        if ($eq.collections.count(problems) === 0) return this.gutterMarkers;
        let worst: any = $eq.collections.dictionary<number, number>();
        for (const problem of $eq.collections.sequenceWalk(problems)) {
            let severity = (($0) => (({ 'hint': 0, 'information': 1, 'warning': 2, 'error': 3 } as Record<string, number>)[$0] ?? $0))(problem.severity);
            if (severity < 2) continue;
            let line = problem.range.start.line;
            if (line < first || line > last) continue;
            let known: any; 
            if (!(worst.has(line) ? ((known = worst.get(line)), true) : ((known = 0), false)) || severity > known) $eq.mapSet(worst, line, severity);
        }
        if (worst.size === 0) return this.gutterMarkers;
        let markers: CodeGutterMarker[] = $eq.collections.listCopy(this.gutterMarkers);
        for (const entry of worst) {
            if ($eq.query.any(markers, (marker) => marker.line === entry.key)) continue;
            $eq.collections.listAdd(markers, new CodeGutterMarker(entry.key, entry.value === 3 ? 'error' : 'warning'));
        }
        return markers;
    }

    marks(editor: CodeEditorController, matches: CodeRange[], first: number, last: number, theme: any) {
        let problems = editor.diagnostics.items;
        if ($eq.collections.count(matches) === 0 && !this.matchBrackets && editor.composition == null && $eq.collections.count(problems) === 0 && !editor.snippet.isActive && editor.goTo.preview == null && editor.definitions.link == null) return this.decorations;
        let marks: CodeDecoration[] = $eq.collections.listCopy(this.decorations);
        let previewed: any; 
        if ((previewed = editor.goTo.preview) != null && previewed.end.line >= first && previewed.start.line <= last) {
            let $n4: CodeDecoration; 
            $eq.collections.listAdd(marks, ($n4 = new CodeDecoration(previewed, 'line'), $n4.color = theme.colors('info').subtle, $n4));
        }
        let link: any; 
        if ((link = editor.definitions.link) != null && link.end.line >= first && link.start.line <= last) {
            let $n5: CodeDecoration; 
            $eq.collections.listAdd(marks, ($n5 = new CodeDecoration(link, 'underline'), $n5.color = theme.colors('primary').base, $n5));
        }
        for (const placeholder of $eq.collections.sequenceWalk(editor.snippet.placeholdersIn(first, last))) {
            let $n6: CodeDecoration; 
            $eq.collections.listAdd(marks, ($n6 = new CodeDecoration(placeholder, 'highlight'), $n6.color = theme.colors('info').subtle, $n6));
        }
        for (const problem of $eq.collections.sequenceWalk(problems)) {
            if (problem.range.end.line < first || problem.range.start.line > last) continue;
            let $n7: CodeDecoration; 
            $eq.collections.listAdd(marks, ($n7 = new CodeDecoration(problem.range, problem.severity === 'hint' ? 'dots' : 'squiggle'), $n7.color = CodeHoverCard$severityColor(theme, problem.severity), $n7));
        }
        let composition: any; 
        if ((composition = editor.composition) != null) $eq.collections.listAdd(marks, new CodeDecoration(composition, 'underline'));
        if ($eq.collections.count(matches) > 0) {
            let current = editor.selection;
            for (let i = CodeEditor.firstEndingOnOrAfter(matches, first); i < $eq.collections.count(matches) && $eq.collections.item(matches, i).start.line <= last; i = i + 1 | 0) {
                let match = $eq.collections.item(matches, i);
                $eq.collections.listAdd(marks, new CodeDecoration(match, $eq.equals(match.start, current.start) && $eq.equals(match.end, current.end) ? 'outline' : 'highlight'));
            }
        }
        let pair: any; 
        if (this.matchBrackets && (pair = editor.bracketAtCaret()) != null) {
            $eq.collections.listAdd(marks, new CodeDecoration(new CodeRange(pair[0], $eq.withPatch(pair[0], { column: pair[0].column + 1 | 0 })), 'outline'));
            $eq.collections.listAdd(marks, new CodeDecoration(new CodeRange(pair[1], $eq.withPatch(pair[1], { column: pair[1].column + 1 | 0 })), 'outline'));
        }
        return marks;
    }

    adoptConfig(next: UiComponent) {
        let fresh: any; 
        if (!((next instanceof CodeEditor && (fresh = next, true)))) return;
        this.languageName = fresh.languageName;
        this.onChanged = fresh.onChanged;
        this.onSelectionChanged = fresh.onSelectionChanged;
        this.showLineNumbers = fresh.showLineNumbers;
        this.firstLineNumber = fresh.firstLineNumber;
        this.height = fresh.height;
        this.maxHeight = fresh.maxHeight;
        this.size = fresh.size;
        this.inverse = fresh.inverse;
        this.readOnly = fresh.readOnly;
        this.autofocus = fresh.autofocus;
        this.caption = fresh.caption;
        this.gutterMarkers = fresh.gutterMarkers;
        this.decorations = fresh.decorations;
        this.matchBrackets = fresh.matchBrackets;
        this.search = fresh.search;
        this.searchMatchCase = fresh.searchMatchCase;
        this.onGutterPressed = fresh.onGutterPressed;
        this.completions = fresh.completions;
        this.diagnostics = fresh.diagnostics;
        this.diagnosticProviders = fresh.diagnosticProviders;
        this.hoverProviders = fresh.hoverProviders;
        this.signatureProviders = fresh.signatureProviders;
        this.symbolProviders = fresh.symbolProviders;
        this.definitionProviders = fresh.definitionProviders;
        this.referenceProviders = fresh.referenceProviders;
        this.foldProviders = fresh.foldProviders;
        this.onOpenRequested = fresh.onOpenRequested;
        this.keyBindings = fresh.keyBindings;
    }

    matchesOf(editor: CodeEditorController, needle: any) {
        if (!((needle != null && needle.length > 0))) return [];
        if (editor.document !== this._matchedIn || needle !== this._matchedFor || this.searchMatchCase !== this._matchedCase) {
            this._matches = editor.findAll(needle, this.searchMatchCase);
            this._matchedIn = editor.document;
            this._matchedFor = needle;
            this._matchedCase = this.searchMatchCase;
        }
        return this._matches;
    }

    static firstEndingOnOrAfter(matches: CodeRange[], line: number) {
        let low = 0;
        let high = $eq.collections.count(matches);
        while (low < high) {
            let middle = Math.trunc((low + high | 0) / 2);
            if ($eq.collections.item(matches, middle).end.line < line) low = middle + 1 | 0; else high = middle;
        }
        return low;
    }

    goToKey(child: VisualNode, key: string, open: boolean, act: () => boolean) {
        return new Shortcut(child, new KeyChord(key, 0), () => this.setState(() => act()), true, open);
    }

    reportView(editor: CodeEditorController, windowed: boolean) {
        return editor.view = new Rect(this._scrollX, windowed ? this._offset : 0, this._viewportWidth, windowed ? this._viewport : 0);
    }

    closeFind(editor: CodeEditorController) {
        return this.setState(() => {
            this._findOpen = false;
            this._findText = '';
            editor.requestFocus();
        });
    }

    findBar(context: BuildContext, editor: CodeEditorController, matches: CodeRange[]) {
        const step = (forward: boolean) => {
            if (this._findText.length === 0) return;
            let found: any; 
            if (!((found = editor.nextOf(this.matchesOf(editor, this._findText), !forward)) != null)) return;
            this.setState(() => {
                editor.selection = found;
                this.notify(editor);
            });
        };
        let theme = context.theme;
        let index = 0;
        let current = editor.selection.start;
        let low = 0;
        let high = $eq.collections.count(matches);
        while (low < high) {
            let middle = Math.trunc((low + high | 0) / 2);
            if ($eq.collections.item(matches, middle).start.compareTo(current) < 0) low = middle + 1 | 0; else high = middle;
        }
        if (low < $eq.collections.count(matches) && $eq.equals($eq.collections.item(matches, low).start, current)) index = low + 1 | 0;
        let row = new Row(8, 'start', 'center', false, null, null, { cross: 'center' });
        let $n8: any; let $n9: any; let $n10: any; 
        row.add(new Box(new BoxStyle({ width: 168 }), new TextEntry(($n8 = this._findText, $n9 = SdkStrings.find, $n10 = SdkStrings.find, $n8), (value: string) => this.setState(() => this._findText = value), $n10, $n9, false, false, null, false, () => step(true), null, 'text', null, 'bodyL', true)));
        row.add(new Text($eq.collections.count(matches) === 0 ? this._findText.length === 0 ? '' : '0' : `${$eq.text.format(index, null, undefined, undefined, 'int32')}/${$eq.text.format($eq.collections.count(matches), null, undefined, undefined, 'int32')}`, 'labelSmall', theme.textMuted, 1, null, false, false, null, 0, { tabular: true }));
        row.add(new IconButton(new Icon(IconGlyph.fromIcons('chevronUp')), SdkStrings.previousMatch, 'standard', 'medium', null, null, { size: 'small', onPressed: () => step(false) }));
        row.add(new IconButton(new Icon(IconGlyph.fromIcons('chevronDown')), SdkStrings.nextMatch, 'standard', 'medium', null, null, { size: 'small', onPressed: () => step(true) }));
        row.add(new IconButton(new Icon(IconGlyph.fromIcons('close')), SdkStrings.closeFind, 'standard', 'medium', null, null, { size: 'small', onPressed: () => this.closeFind(editor) }));
        return new Box(new BoxStyle({ background: theme.surface, borderWidth: 1, borderColor: theme.border, cornerRadius: new CornerRadii(theme.shape('medium')), padding: EdgeInsets.symmetric(8, 4), shadow: theme.elevation(2) }), row);
    }
}

