import { Box, BoxStyle, BuildContext, Column, EdgeInsets, SizeValue, Space, Text } from "../runtime-exports";
import { CodeBlock$CodeMetrics } from "./CodeBlock$CodeMetrics";
import { CodeCompletionView$documentationHeightOf } from "./CodeCompletionView$documentationHeightOf";
import { CodeCompletionView$documentationLineOf } from "./CodeCompletionView$documentationLineOf";
import { CodeCompletionView$documentationStyle } from "./CodeCompletionView$documentationStyle";
import { CodeCompletionView$shown } from "./CodeCompletionView$shown";

export function CodeCompletionView$documentation(context: BuildContext, metrics: CodeBlock$CodeMetrics, documentation: string | null, lines: number, above: boolean) {
    let text: any; 
    if (lines === 0 || !(((documentation != null && documentation.length > 0) && (text = documentation, true)))) return null;
    let theme = context.theme;
    let rule = new Box(new BoxStyle({ width: SizeValue.fill, height: 1, background: theme.border }));
    let body = new Box(new BoxStyle({ width: SizeValue.fill, height: Math.fround(CodeCompletionView$documentationHeightOf(CodeCompletionView$documentationLineOf(context, metrics), lines) - 1), padding: EdgeInsets.symmetric(Space.fromFloat(8), Space.fromFloat(4)), clip: true }), new Text(CodeCompletionView$shown(text), 'labelSmall', theme.textSecondary, lines, null, false, false, null, 0, false, false, null, null, null, { styleOverride: CodeCompletionView$documentationStyle(metrics) }));
    let column = new Column(0, 'start', 'stretch', false, null, null, { width: SizeValue.fill });
    if (above) {
        column.add(body);
        column.add(rule);
    } else {
        column.add(rule);
        column.add(body);
    }
    return column;
}

