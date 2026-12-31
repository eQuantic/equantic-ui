import { $eq } from "../runtime-exports";
import { CodeLanguageRules } from "./CodeLanguageRules";
import { CodeState } from "./CodeState";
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

    tokenize(line: string, _state: CodeState, into: CodeToken[]) {
        if (line.length > 0) $eq.collections.listAdd(into, new CodeToken(0, line.length, 'plain'));
        return CodeState.fromInt(0);
    }

    get keywords(): string[] {
        return [];
    }

    get folds(): any {
        return null;
    }

    opensBlock(before: string, _state: CodeState) {
        let text = $eq.text.trimEnd(before);
        return text.length > 0 && this.rules.indentAfter.includes(text[text.length - 1]);
    }

    closesBlock(after: string) {
        return after.length > 0 && this.rules.outdentOn.includes(after[0]);
    }

    endsBlock(_before: string, _state: CodeState) {
        return false;
    }

    blocksOf(_line: string, _closing: string) {
        return 0;
    }

    continues(_before: string) {
        return '';
    }

    toString(): string {
        return 'eQuantic.UI.Code.PlainTextLanguage';
    }
}

