import { CodeDiagnostic, CodeHoverCard$origin } from "../runtime-exports";

export function CodeHoverCard$said(problem: CodeDiagnostic) {
    let origin: any; 
    return (origin = CodeHoverCard$origin(problem)) != null ? `${problem.message}  ${origin}` : problem.message;
}

