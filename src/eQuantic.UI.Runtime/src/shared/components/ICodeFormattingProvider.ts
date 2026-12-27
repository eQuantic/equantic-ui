import { CancellationToken } from "../../semantics/async";
import { CodeFormattingRequest } from "./CodeFormattingRequest";
import { CodeTextEdit } from "./CodeTextEdit";

export interface ICodeFormattingProvider {
    formatAsync(request: CodeFormattingRequest, cancellation: CancellationToken): Promise<CodeTextEdit[] | null>;
}

export const ICodeFormattingProvider = undefined;
