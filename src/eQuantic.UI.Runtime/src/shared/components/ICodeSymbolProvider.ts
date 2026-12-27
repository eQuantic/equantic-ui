import { CodeDocument } from "./CodeDocument";
import { CodeSymbol } from "./CodeSymbol";
import { CancellationToken } from "../../utils/cancellation";

export interface ICodeSymbolProvider {
    symbolsAsync(document: CodeDocument, cancellation: CancellationToken): Promise<CodeSymbol[]>;
}

export const ICodeSymbolProvider = undefined;
