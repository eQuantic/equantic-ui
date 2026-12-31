import { CodeDocument } from "./CodeDocument";
import { CodeSemanticToken } from "./CodeSemanticToken";
import { CancellationToken } from "../../utils/cancellation";

export interface ICodeSemanticTokenProvider {
    tokensAsync(document: CodeDocument, cancellation: CancellationToken): Promise<CodeSemanticToken[] | null>;
}

export const ICodeSemanticTokenProvider = undefined;
