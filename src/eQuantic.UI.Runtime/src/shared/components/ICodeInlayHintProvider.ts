import { CancellationToken } from "../runtime-exports";
import { CodeDocument } from "./CodeDocument";
import { CodeInlayHint } from "./CodeInlayHint";
import { CodeRange } from "./CodeRange";

export interface ICodeInlayHintProvider {
    hintsAsync(document: CodeDocument, range: CodeRange, cancellation: CancellationToken): Promise<CodeInlayHint[] | null>;
}

export const ICodeInlayHintProvider = undefined;
