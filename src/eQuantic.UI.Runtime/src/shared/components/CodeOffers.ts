import { BuildContext, Point, Positioned, Rect, SurfaceRoom, VisualNode } from "../runtime-exports";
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
import { count as $eq$collections$count, item as $eq$collections$item } from "../../utils/collections";
import { equals as $eq$equals } from "../../utils/equals";
import { listAdd as $eq$collections$listAdd } from "../../utils/list-version";
import { held as $eq$held } from "../../utils/marks";

export class CodeOffers {
    constructor() {
        this._listTop = 0;
        this._listColumns = 0;
        this._measured = null;
        this.room = null;
    }

    _listTop!: number;
    _listColumns!: number;
    _measured!: CodeCompletionMatch[] | null;
    room!: SurfaceRoom | null;

    keep(room: SurfaceRoom, shows: boolean, build: (action: () => void) => void) {
        let known: any; 
        if ((known = this.room) != null && $eq$equals(known, room)) return;
        if (shows) build(() => this.room = room); else this.room = room;
    }

    build(context: BuildContext, editor: CodeEditorController, metrics: CodeBlock$CodeMetrics, room: SurfaceRoom, notesAbove: boolean, notesUnderList: boolean, around: ((value: Rect) => Rect) | null, explained: CodePosition | null, pick: (int: number) => void, bulb: Rect | null = null): [VisualNode | null, Point, number, Positioned[]] {
        const beside = (line: Rect): Rect => {
            return around == null ? line : around(line);
        };
        let widest = room.window.width;
        let completion = editor.completion;
        let offered: VisualNode | null = null;
        let offeredAt = Point.zero;
        let highlighted = -1;
        let listAbove: boolean | null = null;
        let listHeight = 0;
        if (completion.isOpen && completion.selected >= 0) {
            let word = beside(editor.caretRect(completion.start));
            completion.isDrawn = CodeOffers.inSight(word, room);
            let items = completion.items;
            if (!(items === this._measured)) {
                this._measured = items;
                this._listColumns = Math.max(this._listColumns, CodeCompletionView$columnsOf(items));
            }
            this._listColumns = Math.max(this._listColumns, CodeCompletionView$entryColumns($eq$collections$item(items, completion.selected).item));
            let width = CodeCompletionView$widthOf(metrics, this._listColumns);
            if (widest > 0) width = Math.min(width, widest);
            let documentation = $eq$collections$item(items, completion.selected).item.documentation;
            let documentationLines = (documentation != null && documentation.length > 0) ? CodeCompletionView$documentationLinesOf(context, metrics, documentation, width) : 0;
            let [x, y, rows, above, documentationShown] = CodeCompletionView$place(metrics, word, room, Math.min(12, $eq$collections$count(items)), width, documentationLines, CodeCompletionView$documentationLineOf(context, metrics));
            let selected = completion.selected;
            this.follow(selected, rows, $eq$collections$count(items));
            completion.pageSize = rows;
            if (completion.isDrawn) {
                listHeight = Math.fround(CodeCompletionView$heightOf(metrics, rows) + CodeCompletionView$documentationHeightOf(CodeCompletionView$documentationLineOf(context, metrics), documentationShown));
                offered = CodeCompletionView$build(context, completion, metrics, this._listTop, rows, width, above, documentation, documentationShown, pick);
                offeredAt = new Point(x, y);
                highlighted = selected - this._listTop | 0;
                listAbove = above;
            }
        } else if (editor.actions.isOpen) {
            let actions = editor.actions;
            let count = $eq$collections$count(actions.items);
            let width = CodeCompletionView$widthOf(metrics, CodeActionView.columnsOf(actions.items));
            if (widest > 0) width = Math.min(width, widest);
            let at = bulb ?? beside(editor.caretRect(editor.caret));
            actions.isDrawn = CodeOffers.inSight(at, room);
            let [x, y, rows, above, ] = CodeCompletionView$place(metrics, at, room, Math.min(12, count), width, 0, metrics.lineHeight);
            this.follow(actions.selected, rows, count);
            if (actions.isDrawn) {
                listHeight = CodeCompletionView$heightOf(metrics, rows);
                offered = CodeActionView.list(context.theme, actions, metrics, this._listTop, rows, width, above, pick);
                offeredAt = new Point(x, y);
                highlighted = actions.selected < 0 ? -1 : actions.selected - this._listTop | 0;
                listAbove = above;
            }
        } else this.forget();
        let notes: Positioned[] = [];
        let hover = editor.hover;
        if (hover.isOpen && offered == null) {
            let explains = beside(editor.caretRect(hover.range.start));
            let tallest = CodeNoteBuilder.tallest(explains, room);
            hover.isDrawn = false;
            if (CodeOffers.inSight(explains, room) && tallest > 0) {
                let [card, cardWidth, cardHeight] = CodeHoverCard$build(context, hover, metrics, widest, tallest);
                let at: any; 
                if ((at = CodeNoteBuilder.place(explains, room, cardWidth, cardHeight, null, notesAbove)) != null) {
                    hover.isDrawn = true;
                    $eq$collections$listAdd(notes, new Positioned(card, at.y, null, null, at.x));
                }
            }
        }
        let nothing = editor.goTo.notFound;
        let refused = editor.rename.refusal;
        let askedAt: any; 
        if ((askedAt = (nothing?.at ?? (refused?.at ?? editor.actions.nothingAt))) != null && !hover.isOpen && offered == null) {
            let reason: any; 
            let why = !(nothing == null) ? CodeGoToView$notFoundText(nothing) : refused == null ? SdkStrings.noCodeActions : (($0) => (($0 != null && $0.length > 0) && (reason = $0, true)))(refused.reason) ? reason : SdkStrings.cannotRename;
            let asked = beside(editor.caretRect(askedAt));
            let tallest = CodeNoteBuilder.tallest(asked, room);
            let [said, saidWidth, saidHeight] = CodeHoverCard$message(context, metrics, why, widest, tallest);
            let at: any; 
            if (CodeOffers.inSight(asked, room) && (at = CodeNoteBuilder.place(asked, room, saidWidth, saidHeight, null, notesAbove)) != null) $eq$collections$listAdd(notes, new Positioned(said, at.y, null, null, at.x));
        }
        let signatures = editor.signatureHelp;
        if (signatures.isOpen && !(signatures.signature == null) && !hover.isOpen) {
            let called = beside(editor.caretRect(explained ?? editor.caret));
            let [panel, panelWidth, panelHeight] = CodeSignatureCard$build(context, signatures, metrics, widest);
            let underList = notesUnderList && listAbove === false;
            signatures.isDrawn = false;
            let at: any; 
            if (CodeOffers.inSight(called, room) && (at = CodeNoteBuilder.place(called, room, panelWidth, panelHeight, underList ? null : listAbove, underList ? false : notesAbove)) != null) {
                signatures.isDrawn = true;
                $eq$collections$listAdd(notes, new Positioned(panel, underList ? Math.max(at.y, Math.fround(offeredAt.y + listHeight)) : at.y, null, null, at.x));
            }
        }
        return [offered, offeredAt, highlighted, $eq$held(notes, 'System.Collections.Generic.List`1[eQuantic.UI.Primitives.Positioned]')];
    }

    static inSight(line: Rect, room: SurfaceRoom) {
        return room.shown.height > 0 && line.bottom > room.shown.top && line.top < room.shown.bottom;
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

