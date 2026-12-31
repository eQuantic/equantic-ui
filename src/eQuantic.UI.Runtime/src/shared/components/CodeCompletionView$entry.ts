import { Box, BoxStyle, Brush, EdgeInsets, Flexible, Pressable, Row, SizeValue, Space, Spacer, StyleDiff, Text, VisualNode } from "../runtime-exports";
import { CodeBlock$CodeMetrics } from "./CodeBlock$CodeMetrics";
import { CodeCompletionView$cellsOf } from "./CodeCompletionView$cellsOf";
import { CodeCompletionView$fit } from "./CodeCompletionView$fit";
import { CodeCompletionView$marked } from "./CodeCompletionView$marked";

export function CodeCompletionView$entry(theme: any, metrics: CodeBlock$CodeMetrics, glyph: VisualNode, named: string, marks: number[], about: string | null, selected: boolean, disabled: boolean, columns: number, pressed: () => void) {
    let ink = selected ? theme.colors('primary').onSubtle : theme.textPrimary;
    let label = CodeCompletionView$fit(named, columns);
    let row = new Row(4, 'start', 'center', false, null, null, { width: SizeValue.fill, height: SizeValue.fill });
    row.add(glyph);
    row.add(new Text(label, 'labelSmall', ink, 1, null, false, false, null, 0, false, false, CodeCompletionView$marked(label, marks, ink, theme.colors('primary').base), null, null, { mono: true, styleOverride: metrics.style }));
    let room = (columns - CodeCompletionView$cellsOf(label) | 0) - 2 | 0;
    let said: any; 
    let detail = ((about != null && about.length > 0) && (said = about, true)) && room >= 2 ? CodeCompletionView$fit(said, room) : null;
    if (!(detail == null)) {
        row.add(new Flexible(new Spacer()));
        row.add(new Text(detail, 'labelSmall', theme.textMuted, 1, null, false, false, null, 0, false, false, null, null, null, { mono: true, styleOverride: metrics.style }));
    }
    let $n0: any; let $n1: any; let $n2: any; let $n3: any; let $n4: any; 
    let whole: any; 
    return new Pressable(($n0 = new Box(new BoxStyle({ width: SizeValue.fill, height: metrics.lineHeight, padding: EdgeInsets.symmetric(Space.fromFloat(8), Space.fromFloat(0)), background: selected ? Brush.fromColorToken(theme.colors('primary').subtle) : null, hover: selected || disabled ? null : new StyleDiff({ background: theme.surfaceSubtle }), opacity: disabled ? theme.disabledOpacity : null }), row), $n1 = disabled ? null : pressed, $n2 = selected, $n3 = disabled, $n4 = ((about != null && about.length > 0) && (whole = about, true)) ? (named ?? '') + ', ' + whole : named, $n0), $n1, $n4, $n2, $n3, null, 'option', false);
}

