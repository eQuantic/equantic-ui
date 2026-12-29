import { CancellationToken } from "../runtime-exports";
import { CodeQuestion } from "./CodeQuestion";
import { CodeReply } from "./CodeReply";

export interface ICodeServerLine {
    askAsync(question: CodeQuestion, cancellation: CancellationToken): Promise<CodeReply>;
}

export const ICodeServerLine = undefined;
