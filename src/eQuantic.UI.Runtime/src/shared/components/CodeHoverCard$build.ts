import { Box, BoxStyle, BuildContext, SizeValue, Text, VisualNode } from "../runtime-exports";
import { CodeBlock$CodeMetrics } from "./CodeBlock$CodeMetrics";
import { CodeHoverCard$mark } from "./CodeHoverCard$mark";
import { CodeHoverCard$problem } from "./CodeHoverCard$problem";
import { CodeHoverCard$said } from "./CodeHoverCard$said";
import { CodeHoverSession } from "./CodeHoverSession";
import { CodeNoteBuilder } from "./CodeNoteBuilder";
import { count as $eq$collections$count } from "../../utils/collections";
import { sequenceWalk as $eq$collections$sequenceWalk } from "../../utils/list-version";

export function CodeHoverCard$build(context: BuildContext, hover: CodeHoverSession, metrics: CodeBlock$CodeMetrics, windowWidth: number, tallest: number): [VisualNode, number, number] {
    let theme = context.theme;
    let note = new CodeNoteBuilder(context, metrics, windowWidth, tallest);
    let marked = Math.fround(CodeHoverCard$mark + 4);
    for (const problem of $eq$collections$sequenceWalk(hover.problems)) note.want(Math.fround(marked + note.widest(CodeHoverCard$said(problem), note.prose)));
    for (const answer of $eq$collections$sequenceWalk(hover.answers)) {
        let signature: any; 
        if ((($0) => (($0 != null && $0.length > 0) && (signature = $0, true)))(answer.signature)) note.want(note.widest(signature, note.code));
        note.want(note.widest(answer.text, note.prose));
    }
    let room = note.fit();
    for (const problem of $eq$collections$sequenceWalk(hover.problems)) {
        let lines = note.linesOf(CodeHoverCard$said(problem), note.prose, Math.fround(room - marked));
        note.add(CodeHoverCard$problem(theme, problem, note.prose, note.proseLine, lines), Math.fround(Math.fround(lines) * note.proseLine));
    }
    if ($eq$collections$count(hover.problems) > 0 && $eq$collections$count(hover.answers) > 0) note.add(new Box(new BoxStyle({ width: SizeValue.fill, height: 1, background: theme.border })), 1);
    for (const answer of $eq$collections$sequenceWalk(hover.answers)) {
        let signature: any; 
        if ((($0) => (($0 != null && $0.length > 0) && (signature = $0, true)))(answer.signature)) {
            let lines = note.linesOf(signature, note.code, room);
            note.add(new Text(signature, 'labelSmall', theme.textPrimary, lines, null, false, false, null, 0, false, false, null, null, null, { mono: true, styleOverride: note.code }), Math.fround(Math.fround(lines) * note.codeLine));
        }
        if (answer.text.length > 0) {
            let lines = note.linesOf(answer.text, note.prose, room);
            note.add(new Text(answer.text, 'labelSmall', theme.textSecondary, lines, null, false, false, null, 0, false, false, null, null, null, { styleOverride: note.prose }), Math.fround(Math.fround(lines) * note.proseLine));
        }
    }
    return note.build(hover.byKeyboard);
}

