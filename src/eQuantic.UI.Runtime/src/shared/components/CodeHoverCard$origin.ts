import { CodeDiagnostic } from "../runtime-exports";

export function CodeHoverCard$origin(problem: CodeDiagnostic) {
    let rule: any; 
    let code = (($0) => (($0 != null && $0.length > 0) && (rule = $0, true)))(problem.code) ? rule : null;
    let by: any; 
    let source = (($0) => (($0 != null && $0.length > 0) && (by = $0, true)))(problem.source) ? by : null;
    if (!(code == null) && !(source == null)) return `${source} ${code}`;
    return code ?? source;
}

