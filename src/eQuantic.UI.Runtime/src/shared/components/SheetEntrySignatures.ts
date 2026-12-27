import { CodeDocument } from "./CodeDocument";
import { CodePosition } from "./CodePosition";
import { CodeSignatureContext } from "./CodeSignatureContext";
import { SheetDocument } from "./SheetDocument";
import { CancellationToken } from "../../utils/cancellation";

export class SheetEntrySignatures {
    static $interfaces = ['eQuantic.UI.Code.ICodeSignatureProvider'];

    constructor(document: SheetDocument) {
        this._document = null!;
        this._document = document;
    }

    _document!: SheetDocument;

    get signatureTriggerCharacters(): string[] {
        let assist: any; 
        return (assist = (this._document.calculator?.assist ?? null)) != null ? assist.signatures.signatureTriggerCharacters : [];
    }

    get signatureRetriggerCharacters(): string[] {
        let assist: any; 
        return (assist = (this._document.calculator?.assist ?? null)) != null ? assist.signatures.signatureRetriggerCharacters : [];
    }

    async signatureHelpAsync(document: CodeDocument, position: CodePosition, context: CodeSignatureContext, cancellation: CancellationToken) {
        let assist: any; 
        return (assist = (this._document.calculator?.assist ?? null)) != null ? assist.signatures.signatureHelpAsync(document, position, context, cancellation) : Promise.resolve(null);
    }

    toString(): string {
        return 'eQuantic.UI.Sheet.SheetEntrySignatures';
    }
}

