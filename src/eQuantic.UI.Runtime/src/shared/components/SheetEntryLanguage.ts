import { $eq } from "../runtime-exports";
import { CodeLanguageRules } from "./CodeLanguageRules";
import { CodeState } from "./CodeState";
import { CodeToken } from "./CodeToken";

export class SheetEntryLanguage {
    static $interfaces = ['eQuantic.UI.Code.ICodeLanguage'];

    constructor() {}

    get name(): string {
        return 'Cell';
    }

    get rules(): CodeLanguageRules {
        return SheetEntryLanguage.nothingPaired;
    }

    static $slots: any = null;
    static $failure: any = null;

    static $init(): any {
        if (SheetEntryLanguage.$slots === null) {
            if (SheetEntryLanguage.$failure !== null) throw SheetEntryLanguage.$failure;
            let $slots: any = SheetEntryLanguage.$slots = {};
            try {
                $slots.nothingPaired = null;
                $slots.nothingPaired = (() => { let $n0: CodeLanguageRules; return ($n0 = new CodeLanguageRules(), $n0.brackets = $eq.held([], 'System.ValueTuple`2[System.Char,System.Char][]'), $n0.quotes = $eq.held([], 'System.Char[]'), $n0.indentAfter = $eq.held([], 'System.Char[]'), $n0.outdentOn = $eq.held([], 'System.Char[]'), $n0.insertSpaces = false, $n0); })();
            } catch ($error) {
                SheetEntryLanguage.$slots = null;
                throw SheetEntryLanguage.$failure = $eq.exceptions.typeInitialization('eQuantic.UI.Sheet.SheetEntryLanguage', $error);
            }
        }
        return SheetEntryLanguage.$slots;
    }

    static get nothingPaired(): CodeLanguageRules {
        return SheetEntryLanguage.$init().nothingPaired;
    }

    static set nothingPaired(value: CodeLanguageRules) {
        SheetEntryLanguage.$init().nothingPaired = value;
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
        return 'eQuantic.UI.Sheet.SheetEntryLanguage';
    }
}

