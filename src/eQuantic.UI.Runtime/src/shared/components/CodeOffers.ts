import { $eq$collections$count, $eq$collections$item, $eq$collections$listAdd } from "../../semantics/core";
import { BuildContext, Point, Positioned, Rect, VisualNode } from "../runtime-exports";
import { CodeActionView } from "./CodeActionView";
import { CodeBlock$CodeMetrics } from "./CodeBlock$CodeMetrics";
import { CodeCompletionMatch } from "./CodeCompletionMatch";
import { CodeCompletionView$build } from "./CodeCompletionView$build";
import { CodeCompletionView$columnsOf } from "./CodeCompletionView$columnsOf";
import { CodeCompletionView$documentationHeightOf } from "./CodeCompletionView$documentationHeightOf";
import { CodeCompletionView$documentationLineOf } from "./CodeCompletionView$documentationLineOf";
import { CodeCompletionView$documentationLinesOf } from "./CodeCompletionView$documentationLinesOf";
import { CodeCompletionView$entryColumns } from "./CodeCompletionView$entryColumns";
import { CodeCompletionView$heightOf } from "./CodeCompletionView$heightOf";
import { CodeCompletionView$place } from "./CodeCompletionView$place";
import { CodeCompletionView$widthOf } from "./CodeCompletionView$widthOf";
import { CodeEditorController } from "./CodeEditorController";
import { CodeGoToView$notFoundText } from "./CodeGoToView$notFoundText";
import { CodeHoverCard$build } from "./CodeHoverCard$build";
import { CodeHoverCard$message } from "./CodeHoverCard$message";
import { CodeNoteBuilder } from "./CodeNoteBuilder";
import { CodePosition } from "./CodePosition";
import { CodeSignatureCard$build } from "./CodeSignatureCard$build";
import { SdkStrings } from "./SdkStrings";

export class CodeOffers {
    constructor() {
        this._listTop = 0;
        this._listColumns = 0;
        this._measured = null;
    }

    _listTop!: number;
    _listColumns!: number;
    _measured!: CodeCompletionMatch[] | null;

    build(context: BuildContext, editor: CodeEditorController, metrics: CodeBlock$CodeMetrics, viewTop: number, viewBottom: number, viewLeft: number, viewWidth: number, notesAbove: boolean, notesUnderList: boolean, around: ((value: Rect) => Rect) | null, explained: CodePosition | null, pick: (int: number) => void, bulb: Rect | null = null): [VisualNode | null, Point, number, Positioned[]] {
        const beside = (line: Rect): Rect => {
            return around == null ? line : around(line);
        };
        let completion = editor.completion;
        let offered: VisualNode | null = null;
        let offeredAt = Point.zero;
        let highlighted = -1;
        let listAbove: boolean | null = null;
        let listHeight = 0;
        if (completion.isOpen && completion.selected >= 0) {
            let items = completion.items;
            if (!(items === this._measured)) {
                this._measured = items;
                this._listColumns = Math.max(this._listColumns, CodeCompletionView$columnsOf(items));
            }
            this._listColumns = Math.max(this._listColumns, CodeCompletionView$entryColumns($eq$collections$item(items, completion.selected).item));
            let width = CodeCompletionView$widthOf(metrics, this._listColumns);
            if (viewWidth > 0) width = Math.min(width, viewWidth);
            let documentation = $eq$collections$item(items, completion.selected).item.documentation;
            let documentationLines = (documentation != null && documentation.length > 0) ? CodeCompletionView$documentationLinesOf(context, metrics, documentation, width) : 0;
            let [x, y, rows, above, documentationShown] = CodeCompletionView$place(metrics, beside(editor.caretRect(completion.start)), viewTop, viewBottom, viewLeft, viewWidth, Math.min(12, $eq$collections$count(items)), width, documentationLines, CodeCompletionView$documentationLineOf(context, metrics));
            let selected = completion.selected;
            this.follow(selected, rows, $eq$collections$count(items));
            completion.pageSize = rows;
            listHeight = Math.fround(CodeCompletionView$heightOf(metrics, rows) + CodeCompletionView$documentationHeightOf(CodeCompletionView$documentationLineOf(context, metrics), documentationShown));
            offered = CodeCompletionView$build(context, completion, metrics, this._listTop, rows, width, above, documentation, documentationShown, pick);
            offeredAt = new Point(x, y);
            highlighted = selected - this._listTop | 0;
            listAbove = above;
        } else if (editor.actions.isOpen) {
            let actions = editor.actions;
            let count = $eq$collections$count(actions.items);
            let width = CodeCompletionView$widthOf(metrics, CodeActionView.columnsOf(actions.items));
            if (viewWidth > 0) width = Math.min(width, viewWidth);
            let [x, y, rows, above, ] = CodeCompletionView$place(metrics, bulb ?? beside(editor.caretRect(editor.caret)), viewTop, viewBottom, viewLeft, viewWidth, Math.min(12, count), width, 0, metrics.lineHeight);
            this.follow(actions.selected, rows, count);
            listHeight = CodeCompletionView$heightOf(metrics, rows);
            offered = CodeActionView.list(context.theme, actions, metrics, this._listTop, rows, width, above, pick);
            offeredAt = new Point(x, y);
            highlighted = actions.selected < 0 ? -1 : actions.selected - this._listTop | 0;
            listAbove = above;
        } else this.forget();
        let notes: Positioned[] = [];
        let hover = editor.hover;
        if (hover.isOpen && offered == null) {
            let [card, cardWidth, cardHeight] = CodeHoverCard$build(context, hover, metrics, viewWidth);
            let at: any; 
            if ((at = CodeNoteBuilder.place(beside(editor.caretRect(hover.range.start)), viewTop, viewBottom, viewLeft, viewWidth, cardWidth, cardHeight, null, notesAbove)) != null) $eq$collections$listAdd(notes, new Positioned(card, at.y, null, null, at.x));
        }
        let nothing = editor.goTo.notFound;
        let refused = editor.rename.refusal;
        let askedAt: any; 
        if ((askedAt = (nothing?.at ?? (refused?.at ?? editor.actions.nothingAt))) != null && !hover.isOpen && offered == null) {
            let reason: any; 
            let why = !(nothing == null) ? CodeGoToView$notFoundText(nothing) : refused == null ? SdkStrings.noCodeActions : (($0) => (($0 != null && $0.length > 0) && (reason = $0, true)))(refused.reason) ? reason : SdkStrings.cannotRename;
            let [said, saidWidth, saidHeight] = CodeHoverCard$message(context, metrics, why, viewWidth);
            let at: any; 
            if ((at = CodeNoteBuilder.place(beside(editor.caretRect(askedAt)), viewTop, viewBottom, viewLeft, viewWidth, saidWidth, saidHeight, null, notesAbove)) != null) $eq$collections$listAdd(notes, new Positioned(said, at.y, null, null, at.x));
        }
        let signatures = editor.signatureHelp;
        if (signatures.isOpen && !(signatures.signature == null) && !hover.isOpen) {
            let [panel, panelWidth, panelHeight] = CodeSignatureCard$build(context, signatures, metrics, viewWidth);
            let underList = notesUnderList && listAbove === false;
            let at: any; 
            if ((at = CodeNoteBuilder.place(beside(editor.caretRect(explained ?? editor.caret)), viewTop, viewBottom, viewLeft, viewWidth, panelWidth, panelHeight, underList ? null : listAbove, underList ? false : notesAbove)) != null) $eq$collections$listAdd(notes, new Positioned(panel, underList ? Math.max(at.y, Math.fround(offeredAt.y + listHeight)) : at.y, null, null, at.x));
        }
        return [offered, offeredAt, highlighted, notes];
    }

    follow(selected: number, rows: number, count: number) {
        if (selected >= 0 && selected < this._listTop) this._listTop = selected;
        if (selected >= (this._listTop + rows | 0)) this._listTop = (selected - rows | 0) + 1 | 0;
        this._listTop = Math.max(0, Math.min(this._listTop, count - rows | 0));
    }

    forget() {
        this._listTop = 0;
        this._listColumns = 0;
        this._measured = null;
    }

    toString(): string {
        return 'eQuantic.UI.Components.CodeOffers';
    }
}

