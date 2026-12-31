import { $eq } from "../runtime-exports";
import { CodeLanguageRules } from "./CodeLanguageRules";
import { CodeState } from "./CodeState";
import { CodeToken } from "./CodeToken";

export class JsonLanguage {
    static $interfaces = ['eQuantic.UI.Code.ICodeLanguage'];

    constructor() {
        this.rules = (() => { let $n0: CodeLanguageRules; return ($n0 = new CodeLanguageRules(), $n0.indentWidth = 2, $n0.quotes = $eq.held(['"'], '<>z__ReadOnlySingleElementList`1[System.Char]'), $n0); })();
        this.keywords = ['true', 'false', 'null'];
    }

    rules!: CodeLanguageRules;
    keywords!: string[];

    get name(): string {
        return 'JSON';
    }

    tokenize(line: string, _state: CodeState, into: CodeToken[]) {
        let i = 0;
        while (i < line.length) {
            let c = line[i];
            if (JsonLanguage.isJsonWhiteSpace(c)) {
                i = i + 1 | 0;
                continue;
            }
            if (c === '"') {
                let end = i + 1 | 0;
                while (end < line.length) {
                    if (line[end] === '\\') {
                        end = end + 2 | 0;
                        continue;
                    }
                    if (line[end] === '"') {
                        end = end + 1 | 0;
                        break;
                    }
                    end = end + 1 | 0;
                }
                let isKey = JsonLanguage.nextNonSpace(line, end) === ':';
                $eq.collections.listAdd(into, new CodeToken(i, Math.min(end, line.length) - i | 0, isKey ? 'property' : 'string'));
                i = Math.min(end, line.length);
                continue;
            }
            if ((/^\p{Nd}$/u.test(c)) || c === '-' && (i + 1 | 0) < line.length && (/^\p{Nd}$/u.test(line[i + 1 | 0]))) {
                let end = i + 1 | 0;
                while (end < line.length && ((/^\p{Nd}$/u.test(line[end])) || line[end] === '.' || line[end] === 'e' || line[end] === 'E' || line[end] === '+' || line[end] === '-')) end = end + 1 | 0;
                $eq.collections.listAdd(into, new CodeToken(i, end - i | 0, 'number'));
                i = end;
                continue;
            }
            if ((/^\p{L}$/u.test(c))) {
                let end = i;
                while (end < line.length && (/^\p{L}$/u.test(line[end]))) end = end + 1 | 0;
                $eq.collections.listAdd(into, new CodeToken(i, end - i | 0, 'constant'));
                i = end;
                continue;
            }
            $eq.collections.listAdd(into, new CodeToken(i, 1, 'punctuation'));
            i = i + 1 | 0;
        }
        return CodeState.fromInt(0);
    }

    static isJsonWhiteSpace(c: string) {
        return (((c === ' ' || c === '\t') || c === '\n') || c === '\r');
    }

    static nextNonSpace(line: string, from: number) {
        for (let i = from; i < line.length; i = i + 1 | 0) if (!JsonLanguage.isJsonWhiteSpace(line[i])) return line[i];
        return '\u0000';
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
        return 'eQuantic.UI.Code.JsonLanguage';
    }
}

