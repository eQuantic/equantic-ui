import { $eq, CancellationToken } from "../runtime-exports";
import { CodeDocument } from "./CodeDocument";
import { CodeFold } from "./CodeFold";
import { MarkdownLanguage } from "./MarkdownLanguage";

export class MarkdownFoldProvider {
    static $interfaces = ['eQuantic.UI.Code.ICodeFoldProvider'];

    constructor() {}

    async foldsAsync(document: CodeDocument, _cancellation: CancellationToken) {
        return Promise.resolve(MarkdownFoldProvider.foldsOf(document));
    }

    static foldsOf(document: CodeDocument) {
        const close = (level: number) => {
            while (headings.length > 0 && headings[headings.length - 1][1] >= level) {
                if (said > headings[headings.length - 1][0]) $eq.collections.listAdd(folds, new CodeFold(headings[headings.length - 1][0], said));
                $eq.collections.listRemoveAt(headings, headings.length - 1 | 0);
            }
        };
        let folds: CodeFold[] = [];
        let headings: [number, number][] = [];
        let state = 0;
        let fence = 0;
        let said = 0;
        for (let line = 0; line < document.lineCount; line = line + 1 | 0) {
            let text = document.line(line);
            let before = state;
            state = MarkdownLanguage.after(text, state);
            if (MarkdownLanguage.isFence(state) && !MarkdownLanguage.isFence(before)) fence = line;
            if (MarkdownLanguage.isFence(before) && !MarkdownLanguage.isFence(state)) $eq.collections.listAdd(folds, new CodeFold(fence, line));
            let level = before <= 1 && state === 1 ? MarkdownLanguage.headingOf(text) : 0;
            if (level > 0) close(level);
            if ($eq.text.trim(text).length > 0) said = line;
            if (level > 0) $eq.collections.listAdd(headings, [line, level]);
        }
        close(1);
        return folds;
    }

    toString(): string {
        return 'eQuantic.UI.Code.MarkdownFoldProvider';
    }
}

