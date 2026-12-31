import { CodeQuestion } from "./CodeQuestion";
import { CodeReply } from "./CodeReply";
import { CancellationToken } from "../../utils/cancellation";

export interface ICodeServerLine {
    askAsync(question: CodeQuestion, cancellation: CancellationToken): Promise<CodeReply>;
}

export const ICodeServerLine = undefined;
