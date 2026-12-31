import { BuildContext, Flexible, Row, SizeValue, Text, VisualNode } from "../runtime-exports";
import { CodeBlock$CodeMetrics } from "./CodeBlock$CodeMetrics";
import { CodeNoteBuilder } from "./CodeNoteBuilder";
import { CodeSignatureCard$described } from "./CodeSignatureCard$described";
import { CodeSignatureCard$marked } from "./CodeSignatureCard$marked";
import { CodeSignatureCard$said } from "./CodeSignatureCard$said";
import { CodeSignatureHelpSession } from "./CodeSignatureHelpSession";
import { count as $eq$collections$count, item as $eq$collections$item } from "../../utils/collections";
import { plain as $eq$text$plain } from "../../utils/plain-text";

export function CodeSignatureCard$build(context: BuildContext, session: CodeSignatureHelpSession, metrics: CodeBlock$CodeMetrics, windowWidth: number): [VisualNode, number, number] {
    let theme = context.theme;
    let signature = session.signature!;
    let note = new CodeNoteBuilder(context, metrics, windowWidth);
    let count = $eq$collections$count((session.help!).signatures);
    let counter = count > 1 ? `${$eq$text$plain(session.activeSignature + 1 | 0, 'int32')}/${$eq$text$plain(count, 'int32')}` : null;
    let counterWidth = counter == null ? 0 : Math.fround(context.measureText(counter, note.prose) + 8);
    let active = session.activeParameter;
    let parameter = active >= 0 && active < $eq$collections$count(signature.parameters) ? $eq$collections$item(signature.parameters, active) : null;
    let about = parameter == null ? null : CodeSignatureCard$said(parameter);
    note.want(Math.fround(note.widest(signature.label, note.code) + counterWidth));
    if (!(about == null)) note.want(note.widest(about, note.prose));
    let documentation: any; 
    if ((($0) => (($0 != null && $0.length > 0) && (documentation = $0, true)))(signature.documentation)) note.want(note.widest(documentation, note.prose));
    let room = note.fit();
    let labelLines = note.linesOf(signature.label, note.code, Math.fround(room - counterWidth));
    let first = new Row(8, 'start', 'start', false, null, null, { width: SizeValue.fill });
    first.add(new Flexible(new Text(signature.label, 'labelSmall', theme.textPrimary, labelLines, null, false, false, null, 0, false, false, CodeSignatureCard$marked(theme, signature, active), null, null, { mono: true, styleOverride: note.code })));
    if (!(counter == null)) first.add(new Text(counter, 'labelSmall', theme.textMuted, 1, null, false, false, null, 0, false, false, null, null, null, { styleOverride: note.prose }));
    note.add(first, Math.max(Math.fround(Math.fround(labelLines) * note.codeLine), counter == null ? 0 : note.proseLine));
    if (!(about == null)) {
        let lines = note.linesOf(about, note.prose, room);
        note.add(new Text(about, 'labelSmall', theme.textSecondary, lines, null, false, false, null, 0, false, false, CodeSignatureCard$described(theme, parameter!), null, null, { styleOverride: note.prose }), Math.fround(Math.fround(lines) * note.proseLine));
    }
    let documented: any; 
    if ((($0) => (($0 != null && $0.length > 0) && (documented = $0, true)))(signature.documentation)) {
        let lines = note.linesOf(documented, note.prose, room);
        note.add(new Text(documented, 'labelSmall', theme.textMuted, lines, null, false, false, null, 0, false, false, null, null, null, { styleOverride: note.prose }), Math.fround(Math.fround(lines) * note.proseLine));
    }
    return note.build(true);
}

