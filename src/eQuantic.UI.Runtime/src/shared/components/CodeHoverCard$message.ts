import { BuildContext, Text, VisualNode } from "../runtime-exports";
import { CodeBlock$CodeMetrics } from "./CodeBlock$CodeMetrics";
import { CodeNoteBuilder } from "./CodeNoteBuilder";

export function CodeHoverCard$message(context: BuildContext, metrics: CodeBlock$CodeMetrics, said: string, windowWidth: number, tallest: number): [VisualNode, number, number] {
    let note = new CodeNoteBuilder(context, metrics, windowWidth, tallest);
    note.want(note.widest(said, note.prose));
    let lines = note.linesOf(said, note.prose, note.fit());
    return note.frame(new Text(said, 'labelSmall', context.theme.textSecondary, lines, null, false, false, null, 0, false, false, null, null, null, { styleOverride: note.prose }), Math.fround(Math.fround(lines) * note.proseLine), true);
}

