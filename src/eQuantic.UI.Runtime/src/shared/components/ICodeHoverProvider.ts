import { CancellationToken } from "../runtime-exports";
import { CodeDocument } from "./CodeDocument";
import { CodeHover } from "./CodeHover";
import { CodePosition } from "./CodePosition";

export interface ICodeHoverProvider {
    hoverAsync(document: CodeDocument, position: CodePosition, cancellation: CancellationToken): Promise<CodeHover | null>;
}

export const ICodeHoverProvider = undefined;
