import { $eq } from "../runtime-exports";
import { CodeLanguageRules } from "./CodeLanguageRules";
import { CodeToken } from "./CodeToken";

export class PlainTextLanguage {
    static $interfaces = ['eQuantic.UI.Code.ICodeLanguage'];

    constructor() {}

    get name(): string {
        return 'Text';
    }

    get rules(): CodeLanguageRules {
        return PlainTextLanguage.prose;
    }

    static $slots: any = null;
    static $failure: any = null;

    static $init(): any {
        if (PlainTextLanguage.$slots === null) {
            if (PlainTextLanguage.$failure !== null) throw PlainTextLanguage.$failure;
            let $slots: any = PlainTextLanguage.$slots = {};
            try {
                $slots.prose = null;
                $slots.prose = (() => { let $n0: CodeLanguageRules; return ($n0 = new CodeLanguageRules(), $n0.coloredBrackets = $eq.held([], 'System.ValueTuple`2[System.Char,System.Char][]'), $n0); })();
            } catch ($error) {
                PlainTextLanguage.$slots = null;
                throw PlainTextLanguage.$failure = $eq.exceptions.typeInitialization('eQuantic.UI.Code.PlainTextLanguage', $error);
            }
        }
        return PlainTextLanguage.$slots;
    }

    static get prose(): CodeLanguageRules {
        return PlainTextLanguage.$init().prose;
    }

    static set prose(value: CodeLanguageRules) {
        PlainTextLanguage.$init().prose = value;
    }

    tokenize(line: string, _state: number, into: CodeToken[]) {
        if (line.length > 0) $eq.collections.listAdd(into, new CodeToken(0, line.length, 'plain'));
        return 0;
    }

    get keywords(): string[] {
        return [];
    }

    toString(): string {
        return 'eQuantic.UI.Code.PlainTextLanguage';
    }
}

