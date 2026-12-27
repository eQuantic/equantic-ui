import { TextRun } from "../runtime-exports";
import { CodeSignatureParameter } from "./CodeSignatureParameter";
import { listAdd as $eq$collections$listAdd } from "../../utils/list-version";

export function CodeSignatureCard$described(theme: any, parameter: CodeSignatureParameter) {
    let runs = [new TextRun(parameter.label, theme.textPrimary)];
    let documentation: any; 
    if ((($0) => (($0 != null && $0.length > 0) && (documentation = $0, true)))(parameter.documentation)) $eq$collections$listAdd(runs, new TextRun(`: ${documentation}`, theme.textSecondary));
    return runs;
}

