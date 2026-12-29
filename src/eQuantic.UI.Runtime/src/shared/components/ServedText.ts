import { CodeDocument } from "./CodeDocument";

export class ServedText {
    constructor(revision: number = 0, document: CodeDocument = null!) {
        this.revision = revision;
        this.document = document;
    }

    revision!: number;
    document!: CodeDocument;

    toString(): string {
        return 'eQuantic.UI.Code.ServedText';
    }
}

