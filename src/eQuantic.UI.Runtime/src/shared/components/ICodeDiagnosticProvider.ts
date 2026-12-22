import { CancellationToken } from "../runtime-exports";
import { CodeDiagnostic } from "./CodeDiagnostic";
import { CodeDocument } from "./CodeDocument";

export interface ICodeDiagnosticProvider {
    diagnoseAsync(document: CodeDocument, cancellation: CancellationToken): Promise<CodeDiagnostic[]>;
}

export const ICodeDiagnosticProvider = undefined;
