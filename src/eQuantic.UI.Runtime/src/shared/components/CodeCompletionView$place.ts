import { Rect, SurfaceRoom } from "../runtime-exports";
import { CodeBlock$CodeMetrics } from "./CodeBlock$CodeMetrics";
import { CodeCompletionView$documentationChrome } from "./CodeCompletionView$documentationChrome";
import { CodeCompletionView$documentationHeightOf } from "./CodeCompletionView$documentationHeightOf";
import { CodeCompletionView$heightOf } from "./CodeCompletionView$heightOf";
import { CodeCompletionView$labelInset } from "./CodeCompletionView$labelInset";
import { CodeNoteBuilder } from "./CodeNoteBuilder";
import { saturate as $eq$num$saturate } from "../../utils/overflow";

export function CodeCompletionView$place(metrics: CodeBlock$CodeMetrics, word: Rect, room: SurfaceRoom, wanted: number, width: number, documentation: number, documentationLine: number): [number, number, number, boolean, number] {
    let below = Math.fround(room.window.bottom - Math.fround(word.y + word.height));
    let above = Math.fround(word.y - room.window.top);
    let rows = wanted;
    let up = false;
    if (CodeCompletionView$heightOf(metrics, wanted) > below) {
        if (CodeCompletionView$heightOf(metrics, wanted) <= above) up = true; else {
            up = above > below;
            let tall = Math.fround((up ? above : below) - CodeCompletionView$heightOf(metrics, 0));
            rows = Math.max(1, Math.min(wanted, $eq$num$saturate(Math.floor(Math.fround(tall / metrics.lineHeight)))));
        }
    }
    let spare = Math.fround(Math.fround((up ? above : below) - CodeCompletionView$heightOf(metrics, rows)) - CodeCompletionView$documentationChrome);
    let lines = Math.max(0, Math.min(documentation, $eq$num$saturate(Math.floor(Math.fround(spare / documentationLine)))));
    let x = CodeNoteBuilder.acrossFrom(Math.fround(word.x - CodeCompletionView$labelInset(metrics)), width, room);
    let y = up ? Math.fround(Math.fround(word.y - CodeCompletionView$heightOf(metrics, rows)) - CodeCompletionView$documentationHeightOf(documentationLine, lines)) : Math.fround(word.y + word.height);
    return [x, y, rows, up, lines];
}

