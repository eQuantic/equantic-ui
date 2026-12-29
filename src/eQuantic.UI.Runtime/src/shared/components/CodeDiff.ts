import { $eq, $SizeVariantValue, Box, BoxStyle, BuildContext, ColorToken, Column, CornerRadii, Directionality, Flexible, Icon, IconGlyph, KeyChord, Point, Row, ScrollView, Shortcut, Size, SizeValue, StatefulComponent, Text, UiComponent, VisualNode } from "../runtime-exports";
import { Button } from "./Button";
import { CodeBlock } from "./CodeBlock";
import { CodeDecoration } from "./CodeDecoration";
import { CodeDiffLayout } from "./CodeDiffLayout";
import { CodeDiffSource } from "./CodeDiffSource";
import { CodeEditorController } from "./CodeEditorController";
import { CodeGrid } from "./CodeGrid";
import { CodeLanguages } from "./CodeLanguages";
import { CodeLineChange } from "./CodeLineChange";
import { CodePatchFile } from "./CodePatchFile";
import { CodePosition } from "./CodePosition";
import { CodeRange } from "./CodeRange";
import { CodeRow } from "./CodeRow";
import { IconButton } from "./IconButton";
import { SdkStrings } from "./SdkStrings";
import { CodeSurface } from "../code-surface-node";

export class CodeDiff extends StatefulComponent {
    static $typeId = 'eQuantic.UI.Components.CodeDiff';
    static wordAlpha: number = 0.20000000298023224;
    _original: any = null;
    _modified: any = null;
    _openedOriginal: any = null;
    _openedModified: any = null;
    _openedPatch: any = null;
    _source: any = null;
    _comparedOriginal: any = null;
    _comparedModified: any = null;
    _layout: any = null;
    _toldDocument: any = null;
    _expanded!: any;
    _inlineChosen: boolean = false;
    _inlineChoice: boolean = false;
    _offset: number = 0;
    _viewport: number = 0;
    _originalWidth: number = 0;
    _modifiedWidth: number = 0;
    _originalLeft: number = 0;
    _modifiedLeft: number = 0;
    declare original: string;
    declare modified: string;
    declare patch: any;
    declare languageName: any;
    declare inline: boolean;
    declare context: number;
    declare readOnly: boolean;
    declare onChanged: ((string: string) => void) | null;
    declare height: SizeValue;
    declare maxHeight: number;
    declare size: $SizeVariantValue;
    declare inverse: boolean;
    declare originalCaption: any;
    declare modifiedCaption: any;
    declare showToolbar: boolean;

    get editor() {
        this.openWhatChanged();
        return this._modified!;
    }

    get editable() {
        return this.patch == null && !this.readOnly;
    }

    get showsInline() {
        return this._inlineChosen ? this._inlineChoice : this.inline;
    }

    constructor(original: any = '', modified: any = '', language: any = null, props?: any) {
        super();
        this._expanded = $eq.collections.hashSet<number>();
        this.height = SizeValue.hug;
        if (this.inline === undefined) this.inline = false;
        if (this.context === undefined) this.context = 3;
        if (this.readOnly === undefined) this.readOnly = false;
        if (this.maxHeight === undefined) this.maxHeight = 0;
        if (this.size === undefined) this.size = 'small';
        if (this.inverse === undefined) this.inverse = false;
        if (this.showToolbar === undefined) this.showToolbar = true;
        this.original = original;
        this.modified = modified;
        this.languageName = language;
        if (props && typeof props === 'object') Object.assign(this, props);
    }

    build(context: BuildContext) {
        this.openWhatChanged();
        let theme = context.theme;
        let original = this._original!;
        let modified = this._modified!;
        let source = this.sourceOf();
        let inline = this.showsInline;
        let layout = this.layoutOf(source, inline);
        let opened = false;
        let holding: any; 
        if ((holding = layout.foldOfModified(modified.caret.line)) != null) {
            $eq.collections.setAdd(this._expanded, holding.originalLine);
            opened = true;
        }
        let held: any; 
        if (!inline && (held = layout.foldOfOriginal(original.caret.line)) != null) {
            $eq.collections.setAdd(this._expanded, held.originalLine);
            opened = true;
        }
        if (opened) layout = this.layoutOf(source, inline);
        this._layout = layout;
        let lastNumber = Math.max(source.originalLineCount > 0 ? source.originalNumber(source.originalLineCount - 1 | 0) : 1, source.modifiedLineCount > 0 ? source.modifiedNumber(source.modifiedLineCount - 1 | 0) : 1);
        let metrics = CodeBlock.metricsFor(context, this.size, true, lastNumber);
        let origin = new Point(metrics.contentLeft, metrics.contentTop);
        let cell = new Size(metrics.columnWidth, metrics.lineHeight);
        modified.grid = new CodeGrid(origin, cell, layout.modified);
        original.grid = new CodeGrid(origin, cell, layout.original);
        let bounded = this.height.kind !== 'hug';
        let windowed = bounded || this.maxHeight > 0;
        if (!windowed) {
            this._offset = 0;
            this._viewport = 0;
        }
        let viewportHeight = windowed ? CodeBlock.viewportOf(this._viewport, this.height, this.maxHeight) : 0;
        let [first, last] = CodeBlock.windowOf(layout.modified.rowCount, metrics.lineHeight, this._offset, viewportHeight);
        let added = theme.colors('success');
        let removed = theme.colors('destructive');
        let filler = theme.border.withOpacity(Math.fround(0.35));
        let modifiedLines = layout.modified.linesIn(first, last);
        let fillerLines = inline ? layout.modified.sourceLinesIn(first, last) : [0, -1];
        let modifiedBlock = new CodeBlock('', null, { document: modified.document, language: modified.highlighter.language, highlighter: modified.highlighter, rows: layout.modified, decorations: CodeDiff.marksOf(source, true, modifiedLines[0], modifiedLines[1], added.subtle, added.base.withOpacity(CodeDiff.wordAlpha), theme.textPrimary, modified.composition), fillerDocument: inline ? original.document : null, fillerHighlighter: inline ? original.highlighter : null, fillerDecorations: inline ? CodeDiff.marksOf(source, false, fillerLines[0], fillerLines[1], removed.subtle, removed.base.withOpacity(CodeDiff.wordAlpha), theme.textPrimary, null) : [], fillerColor: filler, onPlaceholderPressed: (line: number) => this.setState(() => this.openFoldOf(line, true)), standalone: false, size: this.size, inverse: this.inverse, metrics: metrics, viewportOffset: this._offset, viewportHeight: viewportHeight, viewportWidth: this._modifiedWidth, viewportLeft: this._modifiedLeft, selectionBands: modified.selectionBandsIn(modifiedLines[0], modifiedLines[1]), selections: modified.selectionsIn(modifiedLines[0], modifiedLines[1]), widestLine: inline ? Math.max(modified.widestLine, original.widestLine) : modified.widestLine });
        let ink = CodeBlock.inkFor(this.inverse, theme);
        let modifiedSurface: VisualNode = new CodeSurface(modifiedBlock, modified, { label: this.modifiedCaption ?? SdkStrings.diffModified, caretColor: ink, onChanged: () => this.setState(() => this.notify()) });
        let modifiedScroll = new ScrollView(modifiedSurface, 'horizontal', { width: SizeValue.fill, onViewportChanged: (viewport) => {
            if (Math.abs(Math.fround(viewport.width - this._modifiedWidth)) < 1) return;
            this.setState(() => this._modifiedWidth = viewport.width);
        }, onScrolled: (offset: number) => this.slideTo(false, offset, modifiedBlock.widestLine ?? 0, metrics.columnWidth) });
        let body = new Row(0, 'start', 'center', false, null, null, { width: SizeValue.fill, cross: 'stretch' });
        if (inline) {
            body.add(modifiedBlock.gutter(context, (row) => CodeDiff.originalNumberOf(source, row)));
            body.add(modifiedBlock.gutter(context, (row) => row.kind === 'line' ? $eq.text.format(source.modifiedNumber(row.line), null, undefined, undefined, 'int32') : null));
            body.add(new Flexible(modifiedScroll));
        } else {
            let originalLines = layout.original.linesIn(first, last);
            let originalBlock = new CodeBlock('', null, { document: original.document, language: original.highlighter.language, highlighter: original.highlighter, rows: layout.original, decorations: CodeDiff.marksOf(source, false, originalLines[0], originalLines[1], removed.subtle, removed.base.withOpacity(CodeDiff.wordAlpha), theme.textPrimary, null), fillerColor: filler, onPlaceholderPressed: (line: number) => this.setState(() => this.openFoldOf(line, false)), standalone: false, size: this.size, inverse: this.inverse, metrics: metrics, viewportOffset: this._offset, viewportHeight: viewportHeight, viewportWidth: this._originalWidth, viewportLeft: this._originalLeft, selectionBands: original.selectionBandsIn(originalLines[0], originalLines[1]), selections: original.selectionsIn(originalLines[0], originalLines[1]), widestLine: original.widestLine });
            let originalSurface: VisualNode = new CodeSurface(originalBlock, original, { label: this.originalCaption ?? SdkStrings.diffOriginal, caretColor: ink, onChanged: () => this.setState(() => {}) });
            let originalScroll = new ScrollView(originalSurface, 'horizontal', { width: SizeValue.fill, onViewportChanged: (viewport) => {
                if (Math.abs(Math.fround(viewport.width - this._originalWidth)) < 1) return;
                this.setState(() => this._originalWidth = viewport.width);
            }, onScrolled: (offset: number) => this.slideTo(true, offset, original.widestLine, metrics.columnWidth) });
            let originalSide = new Row(0, 'start', 'center', false, null, null, { width: SizeValue.fill, cross: 'start' });
            originalSide.add(originalBlock.gutter(context, (row) => row.kind === 'line' ? $eq.text.format(source.originalNumber(row.line), null, undefined, undefined, 'int32') : null));
            originalSide.add(new Flexible(originalScroll));
            let modifiedSide = new Row(0, 'start', 'center', false, null, null, { width: SizeValue.fill, cross: 'start' });
            modifiedSide.add(modifiedBlock.gutter(context, (row) => row.kind === 'line' ? $eq.text.format(source.modifiedNumber(row.line), null, undefined, undefined, 'int32') : null));
            modifiedSide.add(new Flexible(modifiedScroll));
            body.add(new Flexible(originalSide));
            body.add(new Box(new BoxStyle({ width: 1, background: theme.border })));
            body.add(new Flexible(modifiedSide));
        }
        let viewport: VisualNode = body;
        if (windowed) {
            viewport = new Box(new BoxStyle({ width: SizeValue.fill, height: bounded ? SizeValue.fill : SizeValue.hug, maxHeight: !bounded && this.maxHeight > 0 ? SizeValue.fixed(this.maxHeight) : SizeValue.hug }), new ScrollView(body, 'vertical', { width: SizeValue.fill, height: bounded ? SizeValue.fill : SizeValue.hug, onScrolled: (offset: number) => {
                if (Math.abs(Math.fround(offset - this._offset)) < 1) return;
                this.setState(() => this._offset = offset);
            }, onViewportChanged: (viewport) => {
                if (Math.abs(Math.fround(viewport.height - this._viewport)) < 1) return;
                this.setState(() => this._viewport = viewport.height);
            } }));
        }
        let frame: VisualNode = new Box(new BoxStyle({ width: SizeValue.fill, height: bounded ? SizeValue.fill : SizeValue.hug, background: CodeBlock.surfaceFor(this.inverse, theme), cornerRadius: new CornerRadii(theme.shape('medium')), clip: true }), viewport);
        let whole = new Column(8, 'start', 'stretch', false, null, null, { width: SizeValue.fill, height: bounded ? SizeValue.fill : SizeValue.hug });
        if (this.showToolbar) whole.add(this.toolbar(theme, source, inline));
        whole.add(bounded ? new Flexible(frame) : frame);
        let shortcuts: VisualNode = new Shortcut(whole, new KeyChord('F7'), () => this.stepTo(true), true);
        shortcuts = new Shortcut(shortcuts, new KeyChord('F7', 1), () => this.stepTo(false), true);
        shortcuts = new Shortcut(shortcuts, new KeyChord('F5', 2), () => this.stepTo(true), true);
        shortcuts = new Shortcut(shortcuts, new KeyChord('F5', 2 | 1), () => this.stepTo(false), true);
        let capped = bounded && this.maxHeight > 0;
        return new Directionality('leftToRight', new Box(new BoxStyle({ width: SizeValue.fill, height: this.height, maxHeight: capped ? SizeValue.fixed(this.maxHeight) : SizeValue.hug }), shortcuts));
    }

    static ofPatch(file: CodePatchFile, language: any = null) {
        return new CodeDiff('', '', language, { patch: file });
    }

    slideTo(ofOriginal: boolean, offset: number, widest: number, columnWidth: number) {
        let from = ofOriginal ? this._originalLeft : this._modifiedLeft;
        if (ofOriginal) this._originalLeft = offset; else this._modifiedLeft = offset;
        if (CodeBlock.showsOtherColumns(widest, from, offset, columnWidth)) this.setState(() => {});
    }

    onUnmount() {
        this._offset = 0;
        this._viewport = 0;
        this._originalWidth = 0;
        this._modifiedWidth = 0;
        this._originalLeft = 0;
        this._modifiedLeft = 0;
    }

    adoptConfig(next: UiComponent) {
        let fresh: any; 
        if (!((next instanceof CodeDiff && (fresh = next, true)))) return;
        if (fresh.inline !== this.inline) this._inlineChosen = false;
        this.original = fresh.original;
        this.modified = fresh.modified;
        this.patch = fresh.patch;
        this.languageName = fresh.languageName;
        this.inline = fresh.inline;
        this.context = fresh.context;
        this.readOnly = fresh.readOnly;
        this.onChanged = fresh.onChanged;
        this.height = fresh.height;
        this.maxHeight = fresh.maxHeight;
        this.size = fresh.size;
        this.inverse = fresh.inverse;
        this.originalCaption = fresh.originalCaption;
        this.modifiedCaption = fresh.modifiedCaption;
        this.showToolbar = fresh.showToolbar;
    }

    openWhatChanged() {
        let language = CodeLanguages.for(this.languageName);
        let patch: any; 
        if ((patch = this.patch) != null) {
            if (!(this._original == null) && (patch === this._openedPatch)) return;
            let source = CodeDiffSource.fromPatch(patch);
            let $n0: CodeEditorController; 
            this._original = ($n0 = new CodeEditorController(undefined, language), $n0.readOnly = true, $n0.document = source.original, $n0);
            let $n1: CodeEditorController; 
            this._modified = this.drawn(($n1 = new CodeEditorController(undefined, language), $n1.readOnly = true, $n1.document = source.modified, $n1));
            this._openedPatch = patch;
            this._source = source;
            this._comparedOriginal = null;
            this._comparedModified = null;
            this._expanded.clear();
            this.startAtTheFirstChange(source);
            return;
        }
        let opened = false;
        if (this._original == null || !(this._openedPatch == null) || this.original !== this._openedOriginal) {
            let $n2: CodeEditorController; 
            this._original = ($n2 = new CodeEditorController(this.original, language), $n2.readOnly = true, $n2);
            this._openedOriginal = this.original;
            this._expanded.clear();
            opened = true;
        }
        if (this._modified == null || !(this._openedPatch == null) || !this.editable && this.modified !== this._openedModified) {
            this._modified = this.drawn(new CodeEditorController(this.modified, language));
            this._openedModified = this.modified;
            this._toldDocument = this._modified.document;
            opened = true;
        }
        this._openedPatch = null;
        this._modified.readOnly = !this.editable;
        if (opened) this.startAtTheFirstChange(this.sourceOf());
    }

    drawn(editor: CodeEditorController) {
        editor.goTo.changed = $eq.delegates.combine(editor.goTo.changed, () => this.setState(() => {}));
        return editor;
    }

    sourceOf() {
        if (!(this._openedPatch == null) && !(this._source == null)) return this._source;
        let original = (this._original!).document;
        let modified = (this._modified!).document;
        if (this._source == null || original !== this._comparedOriginal || modified !== this._comparedModified) {
            this._source = CodeDiffSource.fromDocuments(original, modified);
            this._comparedOriginal = original;
            this._comparedModified = modified;
        }
        return this._source;
    }

    startAtTheFirstChange(source: CodeDiffSource) {
        if ($eq.collections.count(source.changes) === 0) return;
        let change = $eq.collections.item(source.changes, 0);
        (this._modified!).selection = new CodeRange(new CodePosition(Math.min(change.modifiedStart, this._modified.document.lineCount - 1 | 0), 0));
        (this._original!).selection = new CodeRange(new CodePosition(Math.min(change.originalStart, this._original.document.lineCount - 1 | 0), 0));
    }

    layoutOf(source: CodeDiffSource, inline: boolean) {
        return inline ? CodeDiffLayout.inline(source.changes, source.originalLineCount, source.modifiedLineCount, this.context, this._expanded, source.gaps, (count: number) => SdkStrings.unchangedLines(count)) : CodeDiffLayout.sideBySide(source.changes, source.originalLineCount, source.modifiedLineCount, this.context, this._expanded, source.gaps, (count: number) => SdkStrings.unchangedLines(count));
    }

    notify() {
        let document = (this._modified!).document;
        if (document === this._toldDocument) return;
        this._toldDocument = document;
        this.onChanged?.(document.text);
    }

    toolbar(theme: any, source: CodeDiffSource, inline: boolean) {
        let addedLines = 0;
        let removedLines = 0;
        for (const change of $eq.collections.sequenceWalk(source.changes)) {
            addedLines = addedLines + change.modifiedCount | 0;
            removedLines = removedLines + change.originalCount | 0;
        }
        let bar = new Row(8, 'start', 'center', false, null, null, { width: SizeValue.fill, cross: 'center' });
        let title = this.modifiedCaption ?? this.originalCaption;
        bar.add(new Flexible(new Text(title ?? '', 'label', theme.textSecondary, 1, null, false, false, null, 0, false, false, null, null, null, { mono: true })));
        bar.add(new Text(`+${$eq.text.format(addedLines, null, undefined, undefined, 'int32')}`, 'labelSmall', theme.colors('success').base, 1, null, false, false, null, 0, false, false, null, null, null, { tabular: true }));
        bar.add(new Text(`−${$eq.text.format(removedLines, null, undefined, undefined, 'int32')}`, 'labelSmall', theme.colors('destructive').base, 1, null, false, false, null, 0, false, false, null, null, null, { tabular: true }));
        let none = $eq.collections.count(source.changes) === 0;
        bar.add(new IconButton(new Icon(IconGlyph.fromIcons('chevronUp')), SdkStrings.previousChange, 'standard', 'medium', null, null, null, none, false, { size: 'small', onPressed: () => this.stepTo(false) }));
        bar.add(new IconButton(new Icon(IconGlyph.fromIcons('chevronDown')), SdkStrings.nextChange, 'standard', 'medium', null, null, null, none, false, { size: 'small', onPressed: () => this.stepTo(true) }));
        bar.add(new Button(VisualNode.fromString(inline ? SdkStrings.showSideBySide : SdkStrings.showInline), 'ghost', 'small', null, null, null, false, false, false, { onPressed: () => this.setState(() => {
            this._inlineChosen = true;
            this._inlineChoice = !inline;
        }) }));
        return bar;
    }

    stepTo(forward: boolean) {
        const lineOf = (change: CodeLineChange) => {
            return Math.min(change.modifiedStart, modified.document.lineCount - 1 | 0);
        };
        let source: any; let modified: any; let original: any; 
        if ((($0) => !((($0 != null && $0.changes != null && $eq.collections.count($0.changes) > 0) && (source = $0, true))))(this._source) || !((modified = this._modified) != null) || !((original = this._original) != null)) return;
        let caret = modified.caret.line;
        let target = forward ? $eq.collections.item(source.changes, 0) : $eq.collections.item(source.changes, $eq.collections.count(source.changes) - 1 | 0);
        if (forward) {
            for (const change of $eq.collections.sequenceWalk(source.changes)) {
                if (lineOf(change) <= caret) continue;
                target = change;
                break;
            }
        } else {
            for (let i = $eq.collections.count(source.changes) - 1 | 0; i >= 0; i = i - 1 | 0) {
                if (lineOf($eq.collections.item(source.changes, i)) >= caret) continue;
                target = $eq.collections.item(source.changes, i);
                break;
            }
        }
        this.setState(() => {
            modified.selection = new CodeRange(new CodePosition(lineOf(target), 0));
            original.selection = new CodeRange(new CodePosition(Math.min(target.originalStart, original.document.lineCount - 1 | 0), 0));
        });
    }

    openFoldOf(line: number, modifiedSide: boolean) {
        let layout: any; 
        if (!((layout = this._layout) != null)) return;
        let fold = modifiedSide ? layout.foldOfModified(line) : layout.foldOfOriginal(line);
        let found: any; 
        if ((found = fold) != null) $eq.collections.setAdd(this._expanded, found.originalLine);
        (modifiedSide ? this._modified : this._original)?.focusNode.requestFocus();
    }

    static marksOf(source: CodeDiffSource, modifiedSide: boolean, first: number, last: number, line: ColorToken, word: ColorToken, wordInk: ColorToken, composition: any) {
        let marks: CodeDecoration[] = [];
        let document = modifiedSide ? source.modified : source.original;
        for (const change of $eq.collections.sequenceWalk(source.changes)) {
            let start = modifiedSide ? change.modifiedStart : change.originalStart;
            let count = modifiedSide ? change.modifiedCount : change.originalCount;
            if (count === 0 || ((start + count | 0) - 1 | 0) < first || start > last) continue;
            let end = Math.min((start + count | 0) - 1 | 0, document.lineCount - 1 | 0);
            let $n5: CodeDecoration; 
            $eq.collections.listAdd(marks, ($n5 = new CodeDecoration(new CodeRange(new CodePosition(start, 0), new CodePosition(end, document.line(end).length)), 'line'), $n5.color = line, $n5));
            for (const inner of $eq.collections.sequenceWalk(change.inner)) {
                let $n6: CodeDecoration; 
                $eq.collections.listAdd(marks, ($n6 = new CodeDecoration(modifiedSide ? inner.modified : inner.original), $n6.color = word, $n6.ink = wordInk, $n6));
            }
        }
        let composing: any; 
        if ((composing = composition) != null) $eq.collections.listAdd(marks, new CodeDecoration(composing, 'underline'));
        return marks;
    }

    static originalNumberOf(source: CodeDiffSource, row: CodeRow) {
        if (row.kind === 'filler' && row.sourceLine >= 0) return $eq.text.format(source.originalNumber(row.sourceLine), null, undefined, undefined, 'int32');
        if (row.kind !== 'line') return null;
        let line = source.originalLineOf(row.line);
        return line < 0 ? null : $eq.text.format(source.originalNumber(line), null, undefined, undefined, 'int32');
    }
}

