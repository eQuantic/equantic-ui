import { CancellationToken } from "../runtime-exports";
import { CodeDocument } from "./CodeDocument";
import { CodeSymbol } from "./CodeSymbol";

export interface ICodeSymbolProvider {
    symbolsAsync(document: CodeDocument, cancellation: CancellationToken): Promise<CodeSymbol[]>;
}

export const ICodeSymbolProvider = undefined;
