import { $CodeDefinitionKindValue } from "../runtime-exports";
import { CodeDocument } from "./CodeDocument";
import { CodeLocation } from "./CodeLocation";
import { CodePosition } from "./CodePosition";
import { CancellationToken } from "../../utils/cancellation";

export interface ICodeDefinitionProvider {
    definitionsAsync(document: CodeDocument, position: CodePosition, kind: $CodeDefinitionKindValue, cancellation: CancellationToken): Promise<CodeLocation[]>;
}

export const ICodeDefinitionProvider = undefined;
