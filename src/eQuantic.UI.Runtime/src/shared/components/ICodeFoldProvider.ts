import { CancellationToken } from "../runtime-exports";
import { CodeDocument } from "./CodeDocument";
import { CodeFold } from "./CodeFold";

export interface ICodeFoldProvider {
    foldsAsync(document: CodeDocument, cancellation: CancellationToken): Promise<CodeFold[]>;
}

export const ICodeFoldProvider = undefined;
