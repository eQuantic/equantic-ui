import { SheetDocument } from "./SheetDocument";

export class SheetStep {
    static $interfaces = ['System.IDisposable'];

    constructor(document: SheetDocument) {
        this._document = document;
    }

    _document: SheetDocument = null!;
    _ended: boolean = false;

    dispose() {
        if (this._ended) return;
        this._ended = true;
        this._document.endStep();
    }

    toString(): string {
        return 'eQuantic.UI.Sheet.SheetStep';
    }
}

