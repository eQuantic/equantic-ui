import { $eq, TextRun } from "../runtime-exports";
import { CodeSignature } from "./CodeSignature";

export function CodeSignatureCard$marked(theme: any, signature: CodeSignature, active: number) {
    let start = signature.parameterStart(active);
    if (start < 0) return [new TextRun(signature.label, theme.textPrimary)];
    let end = start + $eq.collections.item(signature.parameters, active).label.length | 0;
    let runs: TextRun[] = [];
    if (start > 0) $eq.collections.listAdd(runs, new TextRun($eq.text.substring(signature.label, 0, start), theme.textPrimary));
    $eq.collections.listAdd(runs, new TextRun($eq.text.substring(signature.label, start, end - start | 0), theme.colors('primary').base));
    if (end < signature.label.length) $eq.collections.listAdd(runs, new TextRun($eq.text.substring(signature.label, end), theme.textPrimary));
    return runs;
}

