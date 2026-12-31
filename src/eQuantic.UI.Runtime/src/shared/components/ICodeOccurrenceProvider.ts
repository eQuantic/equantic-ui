import { CodeDocument } from "./CodeDocument";
import { CodeOccurrence } from "./CodeOccurrence";
import { CodePosition } from "./CodePosition";
import { CancellationToken } from "../../utils/cancellation";

export interface ICodeOccurrenceProvider {
    occurrencesAsync(document: CodeDocument, position: CodePosition, cancellation: CancellationToken): Promise<CodeOccurrence[] | null>;
}

export const ICodeOccurrenceProvider = undefined;
