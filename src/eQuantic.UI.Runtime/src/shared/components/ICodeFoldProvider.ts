import { CodeDocument } from "./CodeDocument";
import { CodeFold } from "./CodeFold";
import { CancellationToken } from "../../utils/cancellation";

export interface ICodeFoldProvider {
    foldsAsync(document: CodeDocument, cancellation: CancellationToken): Promise<CodeFold[]>;
}

export const ICodeFoldProvider = undefined;
