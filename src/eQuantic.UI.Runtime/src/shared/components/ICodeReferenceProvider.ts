import { CodeDocument } from "./CodeDocument";
import { CodeLocation } from "./CodeLocation";
import { CodePosition } from "./CodePosition";
import { CancellationToken } from "../../utils/cancellation";

export interface ICodeReferenceProvider {
    referencesAsync(document: CodeDocument, position: CodePosition, cancellation: CancellationToken): Promise<CodeLocation[]>;
}

export const ICodeReferenceProvider = undefined;
