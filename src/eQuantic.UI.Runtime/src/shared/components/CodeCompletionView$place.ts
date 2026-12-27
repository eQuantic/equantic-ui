import { Rect } from "../runtime-exports";
import { saturate as $eq$num$saturate } from "../../utils/overflow";
import { CodeBlock$CodeMetrics } from "./CodeBlock$CodeMetrics";
import { CodeCompletionView$documentationChrome } from "./CodeCompletionView$documentationChrome";
import { CodeCompletionView$documentationHeightOf } from "./CodeCompletionView$documentationHeightOf";
import { CodeCompletionView$heightOf } from "./CodeCompletionView$heightOf";
import { CodeCompletionView$labelInset } from "./CodeCompletionView$labelInset";

export function CodeCompletionView$place(metrics: CodeBlock$CodeMetrics, word: Rect, viewTop: number, viewBottom: number, viewLeft: number, viewWidth: number, wanted: number, width: number, documentation: number, documentationLine: number): [number, number, number, boolean, number] {
    let below = Math.fround(viewBottom - Math.fround(word.y + word.height));
    let above = Math.fround(word.y - viewTop);
    let shown = Math.fround(word.y + word.height) > viewTop && word.y < viewBottom;
    let rows = wanted;
    let up = false;
    if (shown && CodeCompletionView$heightOf(metrics, wanted) > below) {
        if (CodeCompletionView$heightOf(metrics, wanted) <= above) up = true; else {
            up = above > below;
            let room = Math.fround((up ? above : below) - CodeCompletionView$heightOf(metrics, 0));
            rows = Math.max(1, Math.min(wanted, $eq$num$saturate(Math.floor(Math.fround(room / metrics.lineHeight)))));
        }
    }
    let lines = documentation;
    if (shown) {
        let spare = Math.fround(Math.fround((up ? above : below) - CodeCompletionView$heightOf(metrics, rows)) - CodeCompletionView$documentationChrome);
        lines = Math.max(0, Math.min(lines, $eq$num$saturate(Math.floor(Math.fround(spare / documentationLine)))));
    }
    let x = Math.fround(word.x - CodeCompletionView$labelInset(metrics));
    if (viewWidth > 0) x = Math.min(x, Math.fround(Math.fround(viewLeft + viewWidth) - width));
    x = Math.max(x, viewLeft);
    let y = up ? Math.fround(Math.fround(word.y - CodeCompletionView$heightOf(metrics, rows)) - CodeCompletionView$documentationHeightOf(documentationLine, lines)) : Math.fround(word.y + word.height);
    return [x, y, rows, up, lines];
}

