import { CodeLanguageRules } from "./CodeLanguageRules";
import { CodeToken } from "./CodeToken";
import { typeInitialization as $eq$exceptions$typeInitialization } from "../../utils/exceptions";
import { listAdd as $eq$collections$listAdd } from "../../utils/list-version";
import { held as $eq$held } from "../../utils/marks";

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
                $slots.nothingPaired = (() => { let $n0: CodeLanguageRules; return ($n0 = new CodeLanguageRules(), $n0.brackets = $eq$held([], 'System.ValueTuple`2[System.Char,System.Char][]'), $n0.quotes = $eq$held([], 'System.Char[]'), $n0.indentAfter = $eq$held([], 'System.Char[]'), $n0.outdentOn = $eq$held([], 'System.Char[]'), $n0.insertSpaces = false, $n0); })();
            } catch ($error) {
                SheetEntryLanguage.$slots = null;
                throw SheetEntryLanguage.$failure = $eq$exceptions$typeInitialization('eQuantic.UI.Sheet.SheetEntryLanguage', $error);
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

    tokenize(line: string, _state: number, into: CodeToken[]) {
        if (line.length > 0) $eq$collections$listAdd(into, new CodeToken(0, line.length, 'plain'));
        return 0;
    }

    get keywords(): string[] {
        return [];
    }

    toString(): string {
        return 'eQuantic.UI.Sheet.SheetEntryLanguage';
    }
}

