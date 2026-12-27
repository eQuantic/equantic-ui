import { CancellationToken } from "../runtime-exports";
import { CodeDocument } from "./CodeDocument";
import { CodeSemanticToken } from "./CodeSemanticToken";

export interface ICodeSemanticTokenProvider {
    tokensAsync(document: CodeDocument, cancellation: CancellationToken): Promise<CodeSemanticToken[] | null>;
}

export const ICodeSemanticTokenProvider = undefined;
