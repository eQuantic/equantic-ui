import { CodeDiagnostic } from "./CodeDiagnostic";
import { CodeHoverCard$origin } from "./CodeHoverCard$origin";

export function CodeHoverCard$said(problem: CodeDiagnostic) {
    let origin: any; 
    return (origin = CodeHoverCard$origin(problem)) != null ? `${problem.message ?? ''}  ${origin}` : problem.message;
}

