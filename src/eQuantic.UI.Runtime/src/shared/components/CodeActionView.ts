import { $CodeActionKindValue, Box, BoxStyle, CornerRadii, IconGlyph, Pressable, Rect, Row, SizeValue, StyleDiff, Vector } from "../runtime-exports";
import { CodeAction } from "./CodeAction";
import { CodeActions } from "./CodeActions";
import { CodeBlock$CodeMetrics } from "./CodeBlock$CodeMetrics";
import { CodeCompletionItem } from "./CodeCompletionItem";
import { CodeCompletionView$columnsIn } from "./CodeCompletionView$columnsIn";
import { CodeCompletionView$entry } from "./CodeCompletionView$entry";
import { CodeCompletionView$entryColumns } from "./CodeCompletionView$entryColumns";
import { CodeCompletionView$page } from "./CodeCompletionView$page";
import { CodeEditorController } from "./CodeEditorController";
import { CodePosition } from "./CodePosition";
import { SdkStrings } from "./SdkStrings";
import { count as $eq$collections$count, item as $eq$collections$item } from "../../utils/collections";
import { sequenceWalk as $eq$collections$sequenceWalk } from "../../utils/list-version";
import { isWhiteSpace as $eq$text$isWhiteSpace } from "../../utils/white-space";

export class CodeActionView {
    static bulbShare: number = 0.75;

    static get bulb(): IconGlyph {
        return new IconGlyph('lightbulb', 'M12 2a7 7 0 0 0-4 12.74V17a1 1 0 0 0 1 1h6a1 1 0 0 0 1-1v-2.26A7 7 ' + '0 0 0 12 2zm2 11.58V16h-4v-2.42A5 5 0 1 1 14 13.58zM9 20h6v1a1 1 0 0 1-1 1h-4a1 1 0 0 1-1-1z');
    }

    static columnsOf(actions: CodeAction[]) {
        let widest = 24;
        for (const action of $eq$collections$sequenceWalk(actions)) {
            let $n0: CodeCompletionItem; 
            widest = Math.max(widest, CodeCompletionView$entryColumns(($n0 = new CodeCompletionItem(action.title), $n0.detail = action.disabledReason, $n0)));
        }
        return widest;
    }

    static list(theme: any, actions: CodeActions, metrics: CodeBlock$CodeMetrics, top: number, rows: number, width: number, above: boolean, pick: (int: number) => void) {
        let items = actions.items;
        let columns = CodeCompletionView$columnsIn(metrics, width);
        return CodeCompletionView$page(theme, metrics, top, rows, $eq$collections$count(items), width, above, null, (index: number) => {
            let action = $eq$collections$item(items, index);
            return CodeCompletionView$entry(theme, metrics, CodeActionView.mark(theme, metrics, action.kind), action.title, [], action.disabledReason, index === actions.selected, !(action.disabledReason == null), columns, () => pick(index));
        });
    }

    static mark(theme: any, metrics: CodeBlock$CodeMetrics, kind: $CodeActionKindValue) {
        let cell = CodeActionView.cell(metrics);
        if (kind === 'quickFix') cell.add(CodeActionView.drawn(theme, metrics));
        return cell;
    }

    static cell(metrics: CodeBlock$CodeMetrics) {
        return new Row(undefined, 'center', 'center', false, null, null, { width: SizeValue.fixed(metrics.lineHeight), height: SizeValue.fixed(metrics.lineHeight) });
    }

    static drawn(theme: any, metrics: CodeBlock$CodeMetrics) {
        return new Vector(CodeActionView.bulb, Math.fround(metrics.lineHeight * CodeActionView.bulbShare), theme.colors('warning').base);
    }

    static button(theme: any, metrics: CodeBlock$CodeMetrics, pressed: () => void) {
        let cell = CodeActionView.cell(metrics);
        cell.add(CodeActionView.drawn(theme, metrics));
        return new Pressable(new Box(new BoxStyle({ cornerRadius: new CornerRadii(theme.shape('extraSmall')), hover: new StyleDiff({ background: theme.surfaceSubtle }) }), cell), pressed, SdkStrings.showCodeActions, null, false, null, 'button', false);
    }

    static bulbAt(editor: CodeEditorController, metrics: CodeBlock$CodeMetrics, view: Rect) {
        let size = metrics.lineHeight;
        let line = editor.caret.line;
        let text = $eq$collections$item(editor.document.lines, line);
        let written = CodeActionView.written(text);
        let cells = editor.cellsOf(line);
        if (written < text.length) {
            let code = editor.caretRect(new CodePosition(line, written));
            let indent = Math.fround(metrics.contentLeft + Math.fround(Math.fround(cells.endOf(written)) * metrics.columnWidth));
            let indented: any; 
            if (Math.fround(indent - size) >= metrics.contentLeft && (indented = CodeActionView.inView(new Rect(Math.fround(indent - size), code.y, size, size), view)) != null) return indented;
            for (let near = line - 1 | 0; near <= (line + 1 | 0); near = near + 2 | 0) {
                if (near < 0 || near >= editor.document.lineCount) continue;
                if (CodeActionView.written($eq$collections$item(editor.document.lines, near)) < $eq$collections$item(editor.document.lines, near).length || $eq$collections$count(editor.cellsOf(near).hints) > 0) continue;
                let top = editor.caretRect(new CodePosition(near, 0)).y;
                if (Math.abs(Math.fround(Math.abs(Math.fround(top - code.y)) - size)) >= 1) continue;
                let free: any; 
                if ((free = CodeActionView.inView(new Rect(code.x, top, size, size), view)) != null) return free;
            }
        }
        if (editor.folding.isFolded(line)) return null;
        return CodeActionView.inView(new Rect(Math.fround(metrics.contentLeft + Math.fround(Math.fround(cells.width + 1 | 0) * metrics.columnWidth)), editor.caretRect(editor.caret).y, size, size), view);
    }

    static written(text: string) {
        let at = 0;
        while (at < text.length && $eq$text$isWhiteSpace(text[at])) at = at + 1 | 0;
        return at;
    }

    static inView(spot: Rect, view: Rect) {
        return spot.x >= view.x && spot.y >= view.y && Math.fround(spot.y + spot.height) <= Math.fround(view.y + view.height) && (view.width <= 0 || Math.fround(spot.x + spot.width) <= Math.fround(view.x + view.width)) ? spot : null;
    }
}

