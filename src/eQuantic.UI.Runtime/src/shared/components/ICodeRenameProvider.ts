import { CodeDocument } from "./CodeDocument";
import { CodePosition } from "./CodePosition";
import { CodeRenameEdits } from "./CodeRenameEdits";
import { CodeRenameTarget } from "./CodeRenameTarget";
import { CancellationToken } from "../../utils/cancellation";

export interface ICodeRenameProvider {
    prepareAsync(document: CodeDocument, position: CodePosition, cancellation: CancellationToken): Promise<CodeRenameTarget | null>;
    renameAsync(document: CodeDocument, position: CodePosition, newName: string, cancellation: CancellationToken): Promise<CodeRenameEdits | null>;
}

export const ICodeRenameProvider = undefined;
