import { CodeLanguageRules } from "./CodeLanguageRules";
import { CodeToken } from "./CodeToken";
import { listAdd as $eq$collections$listAdd } from "../../utils/list-version";

export class PlainTextLanguage {
    static $interfaces = ['eQuantic.UI.Code.ICodeLanguage'];

    constructor() {}

    get name(): string {
        return 'Text';
    }

    tokenize(line: string, _state: number, into: CodeToken[]) {
        if (line.length > 0) $eq$collections$listAdd(into, new CodeToken(0, line.length, 'plain'));
        return 0;
    }

    get rules(): CodeLanguageRules {
        return CodeLanguageRules.default;
    }

    get keywords(): string[] {
        return [];
    }

    toString(): string {
        return 'eQuantic.UI.Code.PlainTextLanguage';
    }
}

