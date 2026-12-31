import { $eq } from "../runtime-exports";
import { CodeLanguages } from "./CodeLanguages";
import { MarkupLanguage } from "./MarkupLanguage";

export class HtmlLanguage extends MarkupLanguage {
    static $interfaces = ['eQuantic.UI.Code.ICodeLanguage'];

    constructor() {
        super();
    }

    static script: number = 1;
    static style: number = 2;
    static data: number = 3;
    static text: number = 4;

    get name(): string {
        return 'HTML';
    }

    get hasBareAttributes(): boolean {
        return true;
    }

    static $slots: any = null;
    static $failure: any = null;

    static $init(): any {
        if (HtmlLanguage.$slots === null) {
            if (HtmlLanguage.$failure !== null) throw HtmlLanguage.$failure;
            let $slots: any = HtmlLanguage.$slots = {};
            try {
                $slots.void = null;
                $slots.void = $eq.collections.hashSetOf<string>(['area', 'base', 'br', 'col', 'embed', 'hr', 'img', 'input', 'link', 'meta', 'source', 'track', 'wbr']);
            } catch ($error) {
                HtmlLanguage.$slots = null;
                throw HtmlLanguage.$failure = $eq.exceptions.typeInitialization('eQuantic.UI.Code.HtmlLanguage', $error);
            }
        }
        return HtmlLanguage.$slots;
    }

    static get void(): Set<string> {
        return HtmlLanguage.$init().void;
    }

    static set void(value: Set<string>) {
        HtmlLanguage.$init().void = value;
    }

    isVoid(name: string) {
        return HtmlLanguage.void.has($eq.text.toLower(name, true));
    }

    elementOf(name: string) {
        return (() => { const $s = $eq.text.toLower(name, true); if ($s === 'script') return HtmlLanguage.script; if ($s === 'style') return HtmlLanguage.style; return 0; })();
    }

    elementAfter(element: number, attribute: string, value: string) {
        if (!(((element === HtmlLanguage.script || element === HtmlLanguage.data) || element === HtmlLanguage.text)) || !$eq.text.instanceEquals(attribute, 'type', 'ordinalIgnoreCase')) return element;
        let type = $eq.text.toLower($eq.text.trim(value), true);
        if ((type === '' || type === 'module') || $eq.text.endsWith(type, 'javascript', 'ordinal')) return HtmlLanguage.script;
        return (type === 'importmap' || type === 'speculationrules') || $eq.text.endsWith(type, 'json', 'ordinal') ? HtmlLanguage.data : HtmlLanguage.text;
    }

    languageOf(element: number) {
        return (() => { const $s = element; if ($s === HtmlLanguage.script) return CodeLanguages.typeScript; if ($s === HtmlLanguage.style) return CodeLanguages.css; if ($s === HtmlLanguage.data) return CodeLanguages.json; if ($s === HtmlLanguage.text) return CodeLanguages.plainText; return null; })();
    }

    nameOf(element: number) {
        return element === HtmlLanguage.style ? 'style' : 'script';
    }

    toString(): string {
        return 'eQuantic.UI.Code.HtmlLanguage';
    }
}

