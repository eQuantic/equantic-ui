import { Box, BoxStyle, Brush, EdgeInsets, Pressable, Row, SizeValue, Space, StyleDiff, Text } from "../runtime-exports";
import { CodeBlock$CodeMetrics } from "./CodeBlock$CodeMetrics";
import { CodeCompletionView$fit } from "./CodeCompletionView$fit";
import { CodeCompletionView$glyph } from "./CodeCompletionView$glyph";
import { CodeCompletionView$marked } from "./CodeCompletionView$marked";
import { CodeGoToEntry } from "./CodeGoToEntry";
import { CodeGoToView$kindOf } from "./CodeGoToView$kindOf";
import { CodeLineCells } from "./CodeLineCells";

export function CodeGoToView$entry(theme: any, metrics: CodeBlock$CodeMetrics, entry: CodeGoToEntry, selected: boolean, columns: number, pressed: () => void) {
    let ink = entry.deprecated ? theme.textMuted : selected ? theme.colors('primary').onSubtle : theme.textPrimary;
    let accent = theme.colors('primary').base;
    let name = CodeCompletionView$fit(entry.name, columns);
    let row = new Row(4, 'start', 'center', false, null, null, { width: SizeValue.fill, height: SizeValue.fill });
    let kind: any; 
    if ((kind = entry.kind) != null) row.add(CodeCompletionView$glyph(theme, metrics, CodeGoToView$kindOf(kind)));
    row.add(new Text(name, 'labelSmall', ink, 1, null, false, false, null, 0, false, false, CodeCompletionView$marked(name, entry.matches, ink, accent), null, null, { mono: true, styleOverride: metrics.style }));
    let room = (columns - CodeLineCells.widthOf(name, 4) | 0) - 2 | 0;
    let held: any; 
    if ((($0) => (($0 != null && $0.length > 0) && (held = $0, true)))(entry.container) && room >= 2) {
        let container = CodeCompletionView$fit(held, room);
        row.add(new Text(container, 'labelSmall', theme.textMuted, 1, null, true, false, metrics.style, 0, false, false, CodeCompletionView$marked(container, entry.containerMatches, theme.textMuted, accent)));
    }
    let $n0: any; let $n1: any; let $n2: any; let $n3: any; 
    let container2: any; 
    return new Pressable(($n0 = new Box(new BoxStyle({ width: SizeValue.fill, height: metrics.lineHeight, padding: EdgeInsets.symmetric(Space.fromFloat(8), Space.fromFloat(0)), background: selected ? Brush.fromColorToken(theme.colors('primary').subtle) : null, hover: selected ? null : new StyleDiff({ background: theme.surfaceSubtle }) }), row), $n1 = pressed, $n2 = selected, $n3 = (($0) => (($0 != null && $0.length > 0) && (container2 = $0, true)))(entry.container) ? (entry.name ?? '') + ', ' + container2 : entry.name, $n0), $n1, $n3, $n2, false, null, 'option', false);
}

