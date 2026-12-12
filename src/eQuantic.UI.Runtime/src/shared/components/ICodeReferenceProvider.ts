import { CancellationToken } from "../runtime-exports";
import { CodeDocument } from "./CodeDocument";
import { CodeLocation } from "./CodeLocation";
import { CodePosition } from "./CodePosition";

export interface ICodeReferenceProvider {
    referencesAsync(document: CodeDocument, position: CodePosition, cancellation: CancellationToken): Promise<CodeLocation[]>;
}

export const ICodeReferenceProvider = undefined;
