import { CodeDocument } from "./CodeDocument";
import { CodeHover } from "./CodeHover";
import { CodePosition } from "./CodePosition";
import { CancellationToken } from "../../utils/cancellation";

export interface ICodeHoverProvider {
    hoverAsync(document: CodeDocument, position: CodePosition, cancellation: CancellationToken): Promise<CodeHover | null>;
}

export const ICodeHoverProvider = undefined;
