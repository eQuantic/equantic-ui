import { CodeBlock$CodeMetrics } from "./CodeBlock$CodeMetrics";
import { CodeCompletionMatch } from "./CodeCompletionMatch";
import { CodeCompletionView$entry } from "./CodeCompletionView$entry";
import { CodeCompletionView$glyph } from "./CodeCompletionView$glyph";

export function CodeCompletionView$option(theme: any, metrics: CodeBlock$CodeMetrics, match: CodeCompletionMatch, selected: boolean, columns: number, pressed: () => void) {
    let item = match.item;
    return CodeCompletionView$entry(theme, metrics, CodeCompletionView$glyph(theme, metrics, item.kind), item.label, match.highlights, item.detail, selected, false, columns, pressed);
}

