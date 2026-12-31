import { CodeSignatureParameter } from "./CodeSignatureParameter";

export function CodeSignatureCard$said(parameter: CodeSignatureParameter) {
    let documentation: any; 
    return (($0) => (($0 != null && $0.length > 0) && (documentation = $0, true)))(parameter.documentation) ? `${parameter.label ?? ''}: ${documentation}` : parameter.label;
}

