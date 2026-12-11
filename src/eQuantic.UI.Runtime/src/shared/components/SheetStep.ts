import { SheetDocument } from "../runtime-exports";

export class SheetStep {
    static $interfaces = ['System.IDisposable'];

    constructor(document: SheetDocument) {
        this._document = null!;
        this._ended = false;
        this._document = document;
    }

    _document!: SheetDocument;
    _ended!: boolean;

    dispose() {
        if (this._ended) return;
        this._ended = true;
        this._document.endStep();
    }

    toString(): string {
        return 'eQuantic.UI.Sheet.SheetStep';
    }
}

