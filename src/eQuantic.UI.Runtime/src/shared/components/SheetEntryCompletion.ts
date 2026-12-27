import { CodeCompletionContext } from "./CodeCompletionContext";
import { CodeCompletionItem } from "./CodeCompletionItem";
import { CodeCompletionList } from "./CodeCompletionList";
import { CodeDocument } from "./CodeDocument";
import { CodePosition } from "./CodePosition";
import { SheetDocument } from "./SheetDocument";
import { CancellationToken } from "../../utils/cancellation";

export class SheetEntryCompletion {
    static $interfaces = ['eQuantic.UI.Code.ICodeCompletionProvider'];

    constructor(document: SheetDocument) {
        this._document = null!;
        this._document = document;
    }

    _document!: SheetDocument;

    get triggerCharacters(): string[] {
        let assist: any; 
        return (assist = (this._document.calculator?.assist ?? null)) != null ? assist.completion.triggerCharacters : [];
    }

    async completeAsync(document: CodeDocument, position: CodePosition, context: CodeCompletionContext, cancellation: CancellationToken) {
        let assist: any; 
        return (assist = (this._document.calculator?.assist ?? null)) != null ? assist.completion.completeAsync(document, position, context, cancellation) : Promise.resolve(CodeCompletionList.empty);
    }

    async resolveAsync(item: CodeCompletionItem, cancellation: CancellationToken) {
        let assist: any; 
        return (assist = (this._document.calculator?.assist ?? null)) != null ? assist.completion.resolveAsync(item, cancellation) : Promise.resolve(item);
    }

    toString(): string {
        return 'eQuantic.UI.Sheet.SheetEntryCompletion';
    }
}

