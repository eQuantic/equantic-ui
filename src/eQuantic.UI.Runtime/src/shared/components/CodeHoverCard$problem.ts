import { Box, BoxStyle, CornerRadii, EdgeInsets, Flexible, Row, SizeValue, Text, TextRun, TypeStyle } from "../runtime-exports";
import { CodeDiagnostic } from "./CodeDiagnostic";
import { CodeHoverCard$mark } from "./CodeHoverCard$mark";
import { CodeHoverCard$origin } from "./CodeHoverCard$origin";
import { CodeHoverCard$said } from "./CodeHoverCard$said";
import { CodeHoverCard$severityColor } from "./CodeHoverCard$severityColor";
import { listAdd as $eq$collections$listAdd } from "../../utils/list-version";

export function CodeHoverCard$problem(theme: any, problem: CodeDiagnostic, prose: TypeStyle, proseLine: number, lines: number) {
    let runs = [new TextRun(problem.message, theme.textPrimary)];
    let origin: any; 
    if ((origin = CodeHoverCard$origin(problem)) != null) $eq$collections$listAdd(runs, new TextRun(`  ${origin}`, theme.textMuted));
    let row = new Row(4, 'start', 'start', false, null, null, { width: SizeValue.fill });
    row.add(new Box(new BoxStyle({ width: CodeHoverCard$mark, padding: new EdgeInsets(0, Math.max(0, Math.fround(Math.fround(proseLine - CodeHoverCard$mark) / 2)), 0, 0) }), new Box(new BoxStyle({ width: CodeHoverCard$mark, height: CodeHoverCard$mark, cornerRadius: new CornerRadii(Math.fround(CodeHoverCard$mark / 2)), background: CodeHoverCard$severityColor(theme, problem.severity) }))));
    row.add(new Flexible(new Text(CodeHoverCard$said(problem), 'labelSmall', theme.textPrimary, lines, null, false, false, null, 0, false, false, runs, null, null, { styleOverride: prose })));
    return row;
}

