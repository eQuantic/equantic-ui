import { MarkupLanguage } from "./MarkupLanguage";

export class XmlLanguage extends MarkupLanguage {
    static $interfaces = ['eQuantic.UI.Code.ICodeLanguage'];

    constructor() {
        super();
    }

    get name(): string {
        return 'XML';
    }

    toString(): string {
        return 'eQuantic.UI.Code.XmlLanguage';
    }
}

