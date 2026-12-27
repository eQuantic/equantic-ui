import { CancellationToken } from "../../semantics/async";
import { CodeDocument } from "./CodeDocument";
import { CodePosition } from "./CodePosition";
import { CodeRenameEdits } from "./CodeRenameEdits";
import { CodeRenameTarget } from "./CodeRenameTarget";

export interface ICodeRenameProvider {
    prepareAsync(document: CodeDocument, position: CodePosition, cancellation: CancellationToken): Promise<CodeRenameTarget | null>;
    renameAsync(document: CodeDocument, position: CodePosition, newName: string, cancellation: CancellationToken): Promise<CodeRenameEdits | null>;
}

export const ICodeRenameProvider = undefined;
