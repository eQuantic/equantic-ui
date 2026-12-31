import { $eq, $SizeVariantValue, Box, BoxStyle, BuildContext, Column, CornerRadii, Directionality, EdgeInsets, Flexible, KeyChord, Point, Positioned, Rect, Row, ScrollView, Shortcut, Size, SizeValue, Stack, StatefulComponent, SurfaceRoom, UiComponent, VisualNode } from "../runtime-exports";
import { CodeActionView } from "./CodeActionView";
import { CodeBlock } from "./CodeBlock";
import { CodeCompletion } from "./CodeCompletion";
import { CodeDecoration } from "./CodeDecoration";
import { CodeDiagnostic } from "./CodeDiagnostic";
import { CodeDocumentEdit } from "./CodeDocumentEdit";
import { CodeEditorController } from "./CodeEditorController";
import { CodeFindBar } from "./CodeFindBar";
import { CodeFold } from "./CodeFold";
import { CodeGoToView$build } from "./CodeGoToView$build";
import { CodeGoToView$lists } from "./CodeGoToView$lists";
import { CodeGrid } from "./CodeGrid";
import { CodeGutterMarker } from "./CodeGutterMarker";
import { CodeHoverCard$severityColor } from "./CodeHoverCard$severityColor";
import { CodeKeyBinding } from "./CodeKeyBinding";
import { CodeKeywordCompletionProvider } from "./CodeKeywordCompletionProvider";
import { CodeLanguages } from "./CodeLanguages";
import { CodeLocation } from "./CodeLocation";
import { CodeOffers } from "./CodeOffers";
import { CodePinnedLine } from "./CodePinnedLine";
import { CodePinnedScopesView$build } from "./CodePinnedScopesView$build";
import { CodePinnedScopesView$clearOf } from "./CodePinnedScopesView$clearOf";
import { CodePinnedScopesView$heightOf } from "./CodePinnedScopesView$heightOf";
import { CodeRange } from "./CodeRange";
import { CodeRenameField$build } from "./CodeRenameField$build";
import { CodeWordCompletionProvider } from "./CodeWordCompletionProvider";
import { FocusNode } from "./FocusNode";
import { SdkStrings } from "./SdkStrings";
import { CodeSurface } from "../code-surface-node";
import { Focus } from "../focus-nodes";

export class CodeEditor extends StatefulComponent {
    static $typeId = 'eQuantic.UI.Components.CodeEditor';
    _editor: any = null;
    _findField!: FocusNode;
    _renameField!: FocusNode;
    _offset: number = 0;
    _viewport: number = 0;
    _viewportStands: boolean = false;
    _viewportWidth: number = 0;
    _scrollX: number = 0;
    _slideStands: boolean = false;
    _offers!: CodeOffers;
    _fromBulb: boolean = false;
    _goToTop: number = 0;
    _handed: any = null;
    _handedAny: boolean = false;
    _put!: any[];
    _reported: any = null;
    _diagnosers!: any[];
    _explainers!: any[];
    _signers!: any[];
    _declarers!: any[];
    _definers!: any[];
    _referrers!: any[];
    _folders!: any[];
    _finders!: any[];
    _renamers!: any[];
    _advisers!: any[];
    _formatters!: any[];
    _namers!: any[];
    _annotators!: any[];
    _inTree: boolean = false;
    _bindings!: CodeKeyBinding[];
    _toldDocument: any = null;
    _toldSelection: CodeRange = CodeRange.$zero();
    _matches!: CodeRange[];
    _matchedIn: any = null;
    _matchedFor: any = null;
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
    declare colorBrackets: boolean;
    declare showIndentGuides: boolean;
    declare pinScopes: boolean;
    declare search: any;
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
    declare highlightOccurrences: boolean;
    declare occurrenceProviders: any[];
    declare renameProviders: any[];
    declare actionProviders: any[];
    declare formattingProviders: any[];
    declare semanticTokenProviders: any[];
    declare inlayHintProviders: any[];
    declare showInlayHints: boolean;
    declare onEditRequested: ((value: CodeDocumentEdit[]) => void) | null;
    declare onOpenRequested: ((codeLocation: CodeLocation) => void) | null;
    declare keyBindings: CodeKeyBinding[];

    get editor() {
        return this._editor ?? (this._editor = this.create());
    }

    constructor(code: any = '', language: any = null, props?: any) {
        super();
        this._findField = new FocusNode();
        this._renameField = new FocusNode();
        this._offers = new CodeOffers();
        this.height = SizeValue.hug;
        this.gutterMarkers = [];
        this.decorations = [];
        this.diagnostics = [];
        this.diagnosticProviders = [];
        this.hoverProviders = [];
        this.signatureProviders = [];
        this.symbolProviders = [];
        this.definitionProviders = [];
        this.referenceProviders = [];
        this.foldProviders = [];
        this.occurrenceProviders = [];
        this.renameProviders = [];
        this.actionProviders = [];
        this.formattingProviders = [];
        this.semanticTokenProviders = [];
        this.inlayHintProviders = [];
        this.keyBindings = [];
        this._put = [];
        this._diagnosers = [];
        this._explainers = [];
        this._signers = [];
        this._declarers = [];
        this._definers = [];
        this._referrers = [];
        this._folders = [];
        this._finders = [];
        this._renamers = [];
        this._advisers = [];
        this._formatters = [];
        this._namers = [];
        this._annotators = [];
        this._bindings = [];
        this._matches = [];
        if (this.showLineNumbers === undefined) this.showLineNumbers = true;
        if (this.firstLineNumber === undefined) this.firstLineNumber = 1;
        if (this.maxHeight === undefined) this.maxHeight = 0;
        if (this.size === undefined) this.size = 'small';
        if (this.inverse === undefined) this.inverse = false;
        if (this.readOnly === undefined) this.readOnly = false;
        if (this.autofocus === undefined) this.autofocus = false;
        if (this.matchBrackets === undefined) this.matchBrackets = true;
        if (this.colorBrackets === undefined) this.colorBrackets = true;
        if (this.showIndentGuides === undefined) this.showIndentGuides = true;
        if (this.pinScopes === undefined) this.pinScopes = true;
        if (this.highlightOccurrences === undefined) this.highlightOccurrences = true;
        if (this.showInlayHints === undefined) this.showInlayHints = true;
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
        if (this.showLineNumbers) metrics = metrics.with({ gutterWidth: Math.fround(metrics.gutterWidth + 20) });
        editor.grid = new CodeGrid(new Point(metrics.contentLeft, metrics.contentTop), new Size(metrics.columnWidth, metrics.lineHeight));
        let bounded = this.height.kind !== 'hug';
        let windowed = bounded || this.maxHeight > 0;
        if (!windowed) {
            this.forgetViewport();
        } else { let asked: any; if (!this._viewportStands && (asked = editor.verticalScroll) != null) this._offset = asked.offset; }
        let across: any; 
        if (!this._slideStands && (across = editor.horizontalScroll) != null) this._scrollX = across.offset;
        let shown = editor.grid.rows;
        let rowCount = shown?.rowCount ?? editor.document.lineCount;
        let viewportHeight = windowed ? CodeBlock.viewportOf(this._viewport, this.height, this.maxHeight) : 0;
        let [firstRow, lastRow] = CodeBlock.windowOf(rowCount, metrics.lineHeight, this._offset, viewportHeight);
        let [first, last] = shown?.linesIn(firstRow, lastRow) ?? [firstRow, lastRow];
        this.reportView(editor, windowed);
        let pinned = editor.pinnedScopes.lines;
        let matches = this.marked(editor);
        let block = new CodeBlock('', null, { document: editor.document, language: highlighter.language, decorations: this.marks(editor, matches, first, last, context.theme), showLineNumbers: this.showLineNumbers, firstLineNumber: this.firstLineNumber, standalone: false, size: this.size, inverse: this.inverse, gutterMarkers: this.gutter(editor, first, last, pinned), onGutterPressed: this.onGutterPressed, rows: shown, folds: [...editor.folding.regionsIn(first, last), ...editor.folding.foldedRegions], foldedLines: CodeEditor.headersOf(editor.folding.foldedRegions), onFoldPressed: $eq.delegates.bound(this, this.toggleFold), highlighter: highlighter, metrics: metrics, viewportOffset: this._offset, viewportHeight: viewportHeight, viewportWidth: this._viewportWidth, viewportLeft: this._scrollX, activeLines: editor.caretLinesIn(first, last), selectionBands: editor.selectionBandsIn(first, last), selections: editor.selectionsIn(first, last), widestLine: editor.widestLine, lineCells: (line: number) => editor.cellsOf(line), colorBrackets: this.colorBrackets, showIndentGuides: this.showIndentGuides, activeGuideLine: editor.caret.line, indentGuides: editor.indentGuides });
        let codeHeight = Math.fround(Math.fround(2 * metrics.contentTop) + Math.fround(Math.fround(rowCount) * metrics.lineHeight));
        let surfaceHeight = bounded ? Math.max(codeHeight, this._viewport) : codeHeight;
        let viewTop = windowed ? this._offset : 0;
        let viewBottom = windowed && this._viewport > 0 ? Math.min(Math.fround(this._offset + this._viewport), surfaceHeight) : surfaceHeight;
        let clearTop = Math.fround(viewTop + CodePinnedScopesView$heightOf(pinned, metrics.lineHeight));
        let view = new Rect(this._scrollX, clearTop, this._viewportWidth, Math.fround(viewBottom - clearTop));
        let bulb = editor.actions.isOffering ? CodeActionView.bulbAt(editor, metrics, view) : null;
        if (!editor.actions.isOpen) this._fromBulb = false;
        let told: any; 
        let noteRoom = (told = this._offers.room) != null ? new SurfaceRoom(told.window, CodePinnedScopesView$clearOf(told.shown, clearTop)) : new SurfaceRoom(view, view);
        let offers = this._offers.build(context, editor, metrics, noteRoom, true, false, null, null, (index: number) => this.pick(editor, index), this._fromBulb ? bulb : null);
        let surface: VisualNode = new CodeSurface(block, editor, { label: this.caption ?? SdkStrings.codeEditor, caretColor: CodeBlock.inkFor(this.inverse, context.theme), onChanged: () => this.setState(() => this.notify(editor)), options: offers[0], optionsOrigin: offers[1], highlightedOption: offers[2], notes: offers[3], onRoomChanged: (room) => this._offers.keep(room, CodeEditor.offers(editor), (change: () => void) => this.setState(change)), scrollPadding: new EdgeInsets(0, editor.pinnedScopes.heightOver(editor.caret.line), 0, 0) });
        let viewport: VisualNode = new ScrollView(surface, 'horizontal', { width: SizeValue.fill, fillViewport: true, onViewportChanged: (viewport) => {
            if (Math.abs(Math.fround(viewport.width - this._viewportWidth)) < 1) return;
            this.setState(() => this._viewportWidth = viewport.width);
        }, onScrolled: (offset: number) => {
            this._slideStands = true;
            if (Math.abs(Math.fround(offset - this._scrollX)) < 1) return;
            if (CodeEditor.offers(editor) || editor.rename.isOpen || editor.actions.isOffering || $eq.collections.count(pinned) > 0 || CodeBlock.showsOtherColumns(editor.widestLine, this._scrollX, offset, metrics.columnWidth)) this.setState(() => this._scrollX = offset); else this._scrollX = offset;
            this.reportView(editor, windowed);
        }, request: editor.horizontalScroll });
        let row = new Row(0, 'start', 'center', false, null, null, { width: SizeValue.fill, height: windowed ? SizeValue.fill : SizeValue.hug, cross: 'stretch' });
        if (this.showLineNumbers) row.add(block.gutter(context));
        row.add(new Flexible(new Focus(viewport, null, this.autofocus)));
        viewport = row;
        if (windowed) {
            let scrolled = new Column(0, 'start', 'stretch', false, null, null, { width: SizeValue.fill });
            scrolled.add(CodePinnedScopesView$build(context, block, pinned, metrics.lineHeight, this._scrollX, (line: number) => this.act(() => editor.pinnedScopes.goTo(line))));
            scrolled.add(row);
            viewport = scrolled;
            viewport = new Box(new BoxStyle({ width: SizeValue.fill, height: bounded ? SizeValue.fill : SizeValue.hug, maxHeight: !bounded && this.maxHeight > 0 ? SizeValue.fixed(this.maxHeight) : SizeValue.hug }), new ScrollView(viewport, 'vertical', { width: SizeValue.fill, height: bounded ? SizeValue.fill : SizeValue.hug, fillViewport: true, onScrolled: (offset: number) => {
                this._viewportStands = true;
                if (Math.abs(Math.fround(offset - this._offset)) < 1) return;
                this.setState(() => this._offset = offset);
                this.reportView(editor, windowed);
            }, request: editor.verticalScroll, onViewportChanged: (viewport) => {
                this._viewportStands = true;
                if (Math.abs(Math.fround(viewport.height - this._viewport)) < 1) return;
                this.setState(() => this._viewport = viewport.height);
            } }));
        }
        surface = new Box(new BoxStyle({ width: SizeValue.fill, height: bounded ? SizeValue.fill : SizeValue.hug, background: CodeBlock.surfaceFor(this.inverse, context.theme), cornerRadius: new CornerRadii(context.theme.shape('medium')), clip: true }), viewport);
        let capped = bounded && this.maxHeight > 0;
        let layers = new Stack('topStart', { width: SizeValue.fill, height: SizeValue.fill });
        layers.add(surface);
        let corner: any; 
        if ((corner = CodeBlock.corner(this.caption, null, this.inverse, context.theme)) != null) layers.add(corner);
        if (editor.find.isOpen) layers.add(new Positioned(CodeFindBar.build(context, editor, this._viewportWidth, this._findField, $eq.delegates.bound(this, this.act)), 8, 8));
        let lit: any; 
        if ((lit = bulb) != null) layers.add(new Positioned(CodeActionView.button(context.theme, metrics, () => this.act(() => {
            if (editor.actions.close()) return;
            this._fromBulb = editor.actions.open();
        })), Math.fround(lit.y - viewTop), null, null, Math.fround(Math.fround((this.showLineNumbers ? metrics.gutterWidth : 0) + lit.x) - this._scrollX)));
        let renamed: any; 
        if ((renamed = editor.rename.range) != null && editor.rename.isOpen) {
            let name = editor.caretRect(renamed.start);
            let gutter = this.showLineNumbers ? metrics.gutterWidth : 0;
            layers.add(CodeRenameField$build(context, editor.rename, this._renameField, new Point(Math.fround(Math.fround(gutter + name.x) - this._scrollX), Math.fround(name.y - viewTop)), name.height, new Size(this._viewportWidth > 0 ? Math.fround(gutter + this._viewportWidth) : 0, Math.fround(viewBottom - viewTop)), $eq.delegates.bound(this, this.act)));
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
            let centred = new Row(undefined, 'center', 'center', false, null, null, { width: SizeValue.fill });
            centred.add(CodeGoToView$build(context, editor, metrics, width, this._goToTop, (typed: string) => this.setState(() => goTo.query = typed), () => this.setState(() => {
                if (goTo.accept()) this.notify(editor);
            }), () => this.setState(() => goTo.dismiss()), (index: number) => this.setState(() => {
                goTo.select(index);
                if (goTo.accept()) this.notify(editor);
            })));
            let $n0: any; let $n1: any; let $n2: any; let $n3: any; 
            layers.add(new Positioned(($n0 = centred, $n1 = 8, $n2 = 0, $n3 = 0, $n0), $n1, $n3, null, $n2));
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
        let closable = new Shortcut(keyed, KeyChord.escape, () => this.act(() => editor.find.close()), true, editor.find.isOpen);
        let findable = CodeFindBar.keyed(closable, editor, CodeFindBar.opens, $eq.delegates.bound(this, this.act));
        return new Directionality('leftToRight', new Box(new BoxStyle({ width: SizeValue.fill, height: this.height, maxHeight: capped ? SizeValue.fixed(this.maxHeight) : SizeValue.hug }), findable));
    }

    create() {
        let $n4: CodeEditorController; 
        let editor = ($n4 = new CodeEditorController(this.initialCode, CodeLanguages.for(this.languageName)), $n4.readOnly = this.readOnly, $n4);
        this._toldDocument = editor.document;
        this._toldSelection = editor.selection;
        editor.changed = $eq.delegates.combine(editor.changed, (_) => this.setState(() => {}));
        editor.selectionChanged = $eq.delegates.combine(editor.selectionChanged, (_) => this.setState(() => {}));
        editor.completion.changed = $eq.delegates.combine(editor.completion.changed, () => this.setState(() => {}));
        editor.diagnostics.changed = $eq.delegates.combine(editor.diagnostics.changed, () => this.setState(() => {}));
        editor.hover.changed = $eq.delegates.combine(editor.hover.changed, () => this.setState(() => {}));
        editor.signatureHelp.changed = $eq.delegates.combine(editor.signatureHelp.changed, () => this.setState(() => {}));
        editor.snippet.changed = $eq.delegates.combine(editor.snippet.changed, () => this.setState(() => {}));
        editor.goTo.hasField = true;
        editor.goTo.changed = $eq.delegates.combine(editor.goTo.changed, () => this.setState(() => this.tellSelection(editor)));
        editor.scrollRequested = $eq.delegates.combine(editor.scrollRequested, () => this.setState(() => {}));
        editor.definitions.changed = $eq.delegates.combine(editor.definitions.changed, () => this.setState(() => {}));
        editor.folding.changed = $eq.delegates.combine(editor.folding.changed, () => this.setState(() => {}));
        editor.find.hasBar = true;
        editor.find.changed = $eq.delegates.combine(editor.find.changed, () => this.setState(() => this.notify(editor)));
        editor.find.opened = $eq.delegates.combine(editor.find.opened, () => this._findField.requestFocus());
        editor.occurrences.changed = $eq.delegates.combine(editor.occurrences.changed, () => this.setState(() => {}));
        editor.rename.hasField = true;
        editor.rename.changed = $eq.delegates.combine(editor.rename.changed, () => this.setState(() => this.notify(editor)));
        editor.rename.opened = $eq.delegates.combine(editor.rename.opened, () => this._renameField.requestFocus());
        editor.actions.enabled = true;
        editor.actions.changed = $eq.delegates.combine(editor.actions.changed, () => this.setState(() => this.notify(editor)));
        editor.formatting.changed = $eq.delegates.combine(editor.formatting.changed, () => this.setState(() => this.notify(editor)));
        editor.semanticTokens.changed = $eq.delegates.combine(editor.semanticTokens.changed, () => this.setState(() => {}));
        editor.inlayHints.changed = $eq.delegates.combine(editor.inlayHints.changed, () => this.setState(() => {}));
        editor.pinnedScopes.changed = $eq.delegates.combine(editor.pinnedScopes.changed, () => this.setState(() => {}));
        editor.pasted = $eq.delegates.combine(editor.pasted, () => this.setState(() => this.notify(editor)));
        editor.completion.acceptedLate = $eq.delegates.combine(editor.completion.acceptedLate, () => this.setState(() => this.notify(editor)));
        editor.openRequested = $eq.delegates.combine(editor.openRequested, $eq.delegates.bound(this, this.opened));
        editor.editRequested = $eq.delegates.combine(editor.editRequested, $eq.delegates.bound(this, this.edited));
        return editor;
    }

    opened(place: CodeLocation) {
        return this.onOpenRequested?.(place);
    }

    edited(edits: CodeDocumentEdit[]) {
        return this.onEditRequested?.(edits);
    }

    onMount() {
        this._inTree = true;
        this.editor.inlayHints.enabled = this.showInlayHints;
    }

    handIntelligence(editor: CodeEditorController) {
        if (this._reported == null || !CodeEditor.sameProblems(this.diagnostics, this._reported)) {
            this._reported = [...this.diagnostics];
            editor.diagnostics.report(this._reported);
        }
        if (!CodeEditor.sameProviders(this.diagnosticProviders, this._diagnosers)) {
            CodeEditor.takeOut(editor.diagnostics.providers, this._diagnosers, (at: number) => $eq.collections.listRemoveAt(editor.diagnostics.providers, at));
            this._diagnosers = [...this.diagnosticProviders];
            for (const provider of $eq.collections.listWalk(this._diagnosers)) $eq.collections.add(editor.diagnostics.providers, provider);
            editor.diagnostics.check();
        }
        if (!CodeEditor.sameProviders(this.hoverProviders, this._explainers)) {
            CodeEditor.takeOut(editor.hover.providers, this._explainers, (at: number) => $eq.collections.listRemoveAt(editor.hover.providers, at));
            this._explainers = [...this.hoverProviders];
            for (const provider of $eq.collections.listWalk(this._explainers)) $eq.collections.add(editor.hover.providers, provider);
            editor.hover.dismiss();
        }
        if (!CodeEditor.sameProviders(this.signatureProviders, this._signers)) {
            CodeEditor.takeOut(editor.signatureHelp.providers, this._signers, (at: number) => $eq.collections.listRemoveAt(editor.signatureHelp.providers, at));
            this._signers = [...this.signatureProviders];
            for (const provider of $eq.collections.listWalk(this._signers)) $eq.collections.add(editor.signatureHelp.providers, provider);
            editor.signatureHelp.dismiss();
        }
        if (!CodeEditor.sameProviders(this.symbolProviders, this._declarers)) {
            CodeEditor.takeOut(editor.symbols.providers, this._declarers, (at: number) => $eq.collections.listRemoveAt(editor.symbols.providers, at));
            this._declarers = [...this.symbolProviders];
            for (const provider of $eq.collections.listWalk(this._declarers)) $eq.collections.add(editor.symbols.providers, provider);
            editor.pinnedScopes.check();
        }
        if (!CodeEditor.sameProviders(this.definitionProviders, this._definers)) {
            CodeEditor.takeOut(editor.definitions.providers, this._definers, (at: number) => $eq.collections.listRemoveAt(editor.definitions.providers, at));
            this._definers = [...this.definitionProviders];
            for (const provider of $eq.collections.listWalk(this._definers)) $eq.collections.add(editor.definitions.providers, provider);
            editor.definitions.clearLink();
        }
        if (!CodeEditor.sameProviders(this.referenceProviders, this._referrers)) {
            CodeEditor.takeOut(editor.references.providers, this._referrers, (at: number) => $eq.collections.listRemoveAt(editor.references.providers, at));
            this._referrers = [...this.referenceProviders];
            for (const provider of $eq.collections.listWalk(this._referrers)) $eq.collections.add(editor.references.providers, provider);
        }
        if (!CodeEditor.sameProviders(this.foldProviders, this._folders)) {
            CodeEditor.takeOut(editor.folding.providers, this._folders, (at: number) => $eq.collections.listRemoveAt(editor.folding.providers, at));
            this._folders = [...this.foldProviders];
            for (const provider of $eq.collections.listWalk(this._folders)) $eq.collections.add(editor.folding.providers, provider);
            editor.folding.check();
        }
        editor.occurrences.enabled = this.highlightOccurrences;
        if (!CodeEditor.sameProviders(this.occurrenceProviders, this._finders)) {
            CodeEditor.takeOut(editor.occurrences.providers, this._finders, (at: number) => $eq.collections.listRemoveAt(editor.occurrences.providers, at));
            this._finders = [...this.occurrenceProviders];
            for (const provider of $eq.collections.listWalk(this._finders)) $eq.collections.add(editor.occurrences.providers, provider);
            editor.occurrences.check();
        }
        if (!CodeEditor.sameProviders(this.renameProviders, this._renamers)) {
            CodeEditor.takeOut(editor.rename.providers, this._renamers, (at: number) => $eq.collections.listRemoveAt(editor.rename.providers, at));
            this._renamers = [...this.renameProviders];
            for (const provider of $eq.collections.listWalk(this._renamers)) $eq.collections.add(editor.rename.providers, provider);
        }
        if (!CodeEditor.sameProviders(this.actionProviders, this._advisers)) {
            CodeEditor.takeOut(editor.actions.providers, this._advisers, (at: number) => $eq.collections.listRemoveAt(editor.actions.providers, at));
            this._advisers = [...this.actionProviders];
            for (const provider of $eq.collections.listWalk(this._advisers)) $eq.collections.add(editor.actions.providers, provider);
            editor.actions.check();
        }
        if (!CodeEditor.sameProviders(this.formattingProviders, this._formatters)) {
            CodeEditor.takeOut(editor.formatting.providers, this._formatters, (at: number) => $eq.collections.listRemoveAt(editor.formatting.providers, at));
            this._formatters = [...this.formattingProviders];
            for (const provider of $eq.collections.listWalk(this._formatters)) $eq.collections.add(editor.formatting.providers, provider);
        }
        if (!CodeEditor.sameProviders(this.semanticTokenProviders, this._namers)) {
            CodeEditor.takeOut(editor.semanticTokens.providers, this._namers, (at: number) => $eq.collections.listRemoveAt(editor.semanticTokens.providers, at));
            this._namers = [...this.semanticTokenProviders];
            for (const provider of $eq.collections.listWalk(this._namers)) $eq.collections.add(editor.semanticTokens.providers, provider);
            editor.semanticTokens.check();
        }
        editor.inlayHints.enabled = this.showInlayHints && this._inTree;
        editor.pinnedScopes.enabled = this.pinScopes;
        if (!CodeEditor.sameProviders(this.inlayHintProviders, this._annotators)) {
            CodeEditor.takeOut(editor.inlayHints.providers, this._annotators, (at: number) => $eq.collections.listRemoveAt(editor.inlayHints.providers, at));
            this._annotators = [...this.inlayHintProviders];
            for (const provider of $eq.collections.listWalk(this._annotators)) $eq.collections.add(editor.inlayHints.providers, provider);
            editor.inlayHints.check();
        }
    }

    static takeOut(held: any[], put: any[], removeAt: (int: number) => void) {
        for (const provider of $eq.collections.sequenceWalk(put)) {
            let at = CodeEditor.indexOfInstance(held, provider);
            if (at >= 0) removeAt(at);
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
        CodeEditor.takeOut(providers, this._put, (at: number) => $eq.collections.listRemoveAt(providers, at));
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
            if (editor.completion.select(index)) editor.completion.accept(); else if (editor.actions.select(index)) editor.actions.accept();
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

    toggleFold(line: number) {
        return this.editor.folding.toggle(line);
    }

    static headersOf(folds: CodeFold[]) {
        let headers: number[] = [];
        for (const fold of $eq.collections.sequenceWalk(folds)) $eq.collections.listAdd(headers, fold.startLine);
        return headers;
    }

    tellSelection(editor: CodeEditorController) {
        if ($eq.equals(editor.selection, this._toldSelection)) return;
        this._toldSelection = editor.selection;
        this.onSelectionChanged?.(editor.selection);
    }

    gutter(editor: CodeEditorController, first: number, last: number, pinned: CodePinnedLine[]) {
        let problems = editor.diagnostics.items;
        if ($eq.collections.count(problems) === 0) return this.gutterMarkers;
        let worst: any = $eq.collections.dictionary<number, number>();
        for (const problem of $eq.collections.sequenceWalk(problems)) {
            let severity = (($0) => (({ 'hint': 0, 'information': 1, 'warning': 2, 'error': 3 } as Record<string, number>)[$0] ?? $0))(problem.severity);
            if (severity < 2) continue;
            let line = problem.range.start.line;
            if ((line < first || line > last) && !$eq.query.any(pinned, (at) => at.line === line)) continue;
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
        let occurrences = editor.occurrences.items;
        if ($eq.collections.count(matches) === 0 && $eq.collections.count(occurrences) === 0 && !this.matchBrackets && editor.composition == null && $eq.collections.count(problems) === 0 && !editor.snippet.isActive && editor.goTo.preview == null && editor.definitions.link == null) return this.decorations;
        let marks: CodeDecoration[] = $eq.collections.listCopy(this.decorations);
        let previewed: any; 
        if ((previewed = editor.goTo.preview) != null && previewed.end.line >= first && previewed.start.line <= last) {
            let $n9: CodeDecoration; 
            $eq.collections.listAdd(marks, ($n9 = new CodeDecoration(previewed, 'line'), $n9.color = theme.colors('info').subtle, $n9));
        }
        let link: any; 
        if ((link = editor.definitions.link) != null && link.end.line >= first && link.start.line <= last) {
            let $n10: CodeDecoration; 
            $eq.collections.listAdd(marks, ($n10 = new CodeDecoration(link, 'underline'), $n10.color = theme.colors('primary').base, $n10));
        }
        for (const placeholder of $eq.collections.sequenceWalk(editor.snippet.placeholdersIn(first, last))) {
            let $n11: CodeDecoration; 
            $eq.collections.listAdd(marks, ($n11 = new CodeDecoration(placeholder, 'highlight'), $n11.color = theme.colors('info').subtle, $n11));
        }
        for (const problem of $eq.collections.sequenceWalk(problems)) {
            if (problem.range.end.line < first || problem.range.start.line > last) continue;
            let $n12: CodeDecoration; 
            $eq.collections.listAdd(marks, ($n12 = new CodeDecoration(problem.range, problem.severity === 'hint' ? 'dots' : 'squiggle'), $n12.color = CodeHoverCard$severityColor(theme, problem.severity), $n12));
        }
        let composition: any; 
        if ((composition = editor.composition) != null) $eq.collections.listAdd(marks, new CodeDecoration(composition, 'underline'));
        for (let i = CodeEditor.firstEndingOnOrAfter($eq.collections.count(occurrences), (at: number) => $eq.collections.item(occurrences, at).range.end.line, first); i < $eq.collections.count(occurrences) && $eq.collections.item(occurrences, i).range.start.line <= last; i = i + 1 | 0) {
            let $n13: CodeDecoration; 
            $eq.collections.listAdd(marks, ($n13 = new CodeDecoration($eq.collections.item(occurrences, i).range, 'highlight'), $n13.color = CodeBlock.occurrenceFor(this.inverse, theme, $eq.collections.item(occurrences, i).kind), $n13));
        }
        if ($eq.collections.count(matches) > 0) {
            let current = editor.selection;
            for (let i = CodeEditor.firstEndingOnOrAfter($eq.collections.count(matches), (at: number) => $eq.collections.item(matches, at).end.line, first); i < $eq.collections.count(matches) && $eq.collections.item(matches, i).start.line <= last; i = i + 1 | 0) {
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
        this.colorBrackets = fresh.colorBrackets;
        this.showIndentGuides = fresh.showIndentGuides;
        this.pinScopes = fresh.pinScopes;
        this.search = fresh.search;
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
        this.highlightOccurrences = fresh.highlightOccurrences;
        this.occurrenceProviders = fresh.occurrenceProviders;
        this.renameProviders = fresh.renameProviders;
        this.actionProviders = fresh.actionProviders;
        this.formattingProviders = fresh.formattingProviders;
        this.semanticTokenProviders = fresh.semanticTokenProviders;
        this.inlayHintProviders = fresh.inlayHintProviders;
        this.showInlayHints = fresh.showInlayHints;
        this.onEditRequested = fresh.onEditRequested;
        this.onOpenRequested = fresh.onOpenRequested;
        this.keyBindings = fresh.keyBindings;
    }

    marked(editor: CodeEditorController) {
        if (editor.find.isOpen && editor.find.search.text.length > 0) return editor.find.matches;
        let search: any; 
        if (!((search = this.search) != null)) return [];
        if (editor.document !== this._matchedIn || !$eq.equals(search, this._matchedFor)) {
            this._matches = editor.findAll(search);
            this._matchedIn = editor.document;
            this._matchedFor = search;
        }
        return this._matches;
    }

    static firstEndingOnOrAfter(count: number, endLine: (value: number) => number, line: number) {
        let low = 0;
        let high = count;
        while (low < high) {
            let middle = Math.trunc((low + high | 0) / 2);
            if (endLine(middle) < line) low = middle + 1 | 0; else high = middle;
        }
        return low;
    }

    static offers(editor: CodeEditorController) {
        return editor.completion.isOpen || editor.actions.isOpen || editor.hover.isOpen || editor.signatureHelp.isOpen || !(editor.goTo.notFound == null) || !(editor.rename.refusal == null) || !(editor.actions.nothingAt == null);
    }

    goToKey(child: VisualNode, key: string, open: boolean, act: () => boolean) {
        return new Shortcut(child, new KeyChord(key, 0), () => this.setState(() => act()), true, open);
    }

    onUnmount() {
        this.forgetViewport();
        this._viewportWidth = 0;
        this._scrollX = 0;
        this._slideStands = false;
    }

    forgetViewport() {
        this._offset = 0;
        this._viewport = 0;
        this._viewportStands = false;
    }

    reportView(editor: CodeEditorController, windowed: boolean) {
        return editor.view = new Rect(this._scrollX, windowed ? this._offset : 0, this._viewportWidth, windowed ? this._viewport : 0);
    }

    act(change: () => void) {
        return this.setState(() => {
            change();
            this.notify(this.editor);
        });
    }
}

