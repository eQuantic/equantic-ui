import { CodeDiagnostic } from "./CodeDiagnostic";
import { CodeDocument } from "./CodeDocument";
import { CancellationToken } from "../../utils/cancellation";

export interface ICodeDiagnosticProvider {
    diagnoseAsync(document: CodeDocument, cancellation: CancellationToken): Promise<CodeDiagnostic[]>;
}

export const ICodeDiagnosticProvider = undefined;
