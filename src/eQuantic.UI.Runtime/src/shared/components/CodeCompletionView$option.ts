import { Box, BoxStyle, Brush, EdgeInsets, Flexible, Pressable, Row, SizeValue, Space, Spacer, StyleDiff, Text } from "../runtime-exports";
import { CodeBlock$CodeMetrics } from "./CodeBlock$CodeMetrics";
import { CodeCompletionMatch } from "./CodeCompletionMatch";
import { CodeCompletionView$cellsOf } from "./CodeCompletionView$cellsOf";
import { CodeCompletionView$fit } from "./CodeCompletionView$fit";
import { CodeCompletionView$glyph } from "./CodeCompletionView$glyph";
import { CodeCompletionView$marked } from "./CodeCompletionView$marked";

export function CodeCompletionView$option(theme: any, metrics: CodeBlock$CodeMetrics, match: CodeCompletionMatch, selected: boolean, columns: number, pressed: () => void) {
    let item = match.item;
    let ink = selected ? theme.colors('primary').onSubtle : theme.textPrimary;
    let label = CodeCompletionView$fit(item.label, columns);
    let row = new Row(4, 'start', 'center', false, null, null, { width: SizeValue.fill, height: SizeValue.fill });
    row.add(CodeCompletionView$glyph(theme, metrics, item.kind));
    row.add(new Text(label, 'labelSmall', ink, 1, null, false, false, null, 0, false, false, CodeCompletionView$marked(label, match.highlights, ink, theme.colors('primary').base), null, null, { mono: true, styleOverride: metrics.style }));
    let room = (columns - CodeCompletionView$cellsOf(label) | 0) - 2 | 0;
    let said: any; 
    let detail = (($0) => (($0 != null && $0.length > 0) && (said = $0, true)))(item.detail) && room >= 2 ? CodeCompletionView$fit(said, room) : null;
    if (!(detail == null)) {
        row.add(new Flexible(new Spacer()));
        row.add(new Text(detail, 'labelSmall', theme.textMuted, 1, null, false, false, null, 0, false, false, null, null, null, { mono: true, styleOverride: metrics.style }));
    }
    let $n0: any; let $n1: any; let $n2: any; let $n3: any; 
    let whole: any; 
    return new Pressable(($n0 = new Box(new BoxStyle({ width: SizeValue.fill, height: metrics.lineHeight, padding: EdgeInsets.symmetric(Space.fromFloat(8), Space.fromFloat(0)), background: selected ? Brush.fromColorToken(theme.colors('primary').subtle) : null, hover: selected ? null : new StyleDiff({ background: theme.surfaceSubtle }) }), row), $n1 = pressed, $n2 = selected, $n3 = (($0) => (($0 != null && $0.length > 0) && (whole = $0, true)))(item.detail) ? item.label + ', ' + whole : item.label, $n0), $n1, $n3, $n2, false, null, 'option', false);
}

