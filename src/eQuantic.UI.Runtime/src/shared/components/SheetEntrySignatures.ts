import { CancellationToken } from "../runtime-exports";
import { CodeDocument } from "./CodeDocument";
import { CodePosition } from "./CodePosition";
import { CodeSignatureContext } from "./CodeSignatureContext";
import { SheetDocument } from "./SheetDocument";

export class SheetEntrySignatures {
    static $interfaces = ['eQuantic.UI.Code.ICodeSignatureProvider'];

    constructor(document: SheetDocument) {
        this._document = null!;
        this._document = document;
    }

    _document!: SheetDocument;

    get triggerCharacters(): string[] {
        let assist: any; 
        return (assist = (this._document.calculator?.assist ?? null)) != null ? assist.signatures.triggerCharacters : [];
    }

    get retriggerCharacters(): string[] {
        let assist: any; 
        return (assist = (this._document.calculator?.assist ?? null)) != null ? assist.signatures.retriggerCharacters : [];
    }

    async signatureHelpAsync(document: CodeDocument, position: CodePosition, context: CodeSignatureContext, cancellation: CancellationToken) {
        let assist: any; 
        return (assist = (this._document.calculator?.assist ?? null)) != null ? assist.signatures.signatureHelpAsync(document, position, context, cancellation) : Promise.resolve(null);
    }

    toString(): string {
        return 'eQuantic.UI.Sheet.SheetEntrySignatures';
    }
}

