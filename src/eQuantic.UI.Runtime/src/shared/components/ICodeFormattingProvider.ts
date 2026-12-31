import { CodeFormattingRequest } from "./CodeFormattingRequest";
import { CodeTextEdit } from "./CodeTextEdit";
import { CancellationToken } from "../../utils/cancellation";

export interface ICodeFormattingProvider {
    formatAsync(request: CodeFormattingRequest, cancellation: CancellationToken): Promise<CodeTextEdit[] | null>;
}

export const ICodeFormattingProvider = undefined;
