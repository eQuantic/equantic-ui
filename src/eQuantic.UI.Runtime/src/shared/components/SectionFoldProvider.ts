import { $eq, CancellationToken } from "../runtime-exports";
import { CodeDocument } from "./CodeDocument";
import { CodeFold } from "./CodeFold";
import { CodeState } from "./CodeState";
import { CodeToken } from "./CodeToken";
import { IndentationFoldProvider } from "./IndentationFoldProvider";

export class SectionFoldProvider {
    static $interfaces = ['eQuantic.UI.Code.ICodeFoldProvider'];

    constructor(language: any = null, indents: boolean = false) {
        this.language = language;
        this.indents = indents;
    }

    language!: any;
    indents!: boolean;

    async foldsAsync(document: CodeDocument, _cancellation: CancellationToken) {
        let folds: CodeFold[] = [];
        let sections: Set<number> = $eq.collections.hashSet<number>();
        let state = CodeState.start;
        let section = -1;
        let last = -1;
        for (let line = 0; line < document.lineCount; line = line + 1 | 0) {
            let tokens: CodeToken[] = [];
            state = this.language.tokenize(document.line(line), state, tokens);
            if (tokens.length === 0) continue;
            if (tokens[0].kind === 'heading') {
                if (section >= 0 && last > section) $eq.collections.listAdd(folds, new CodeFold(section, last));
                section = line;
                $eq.collections.setAdd(sections, line);
            }
            last = line;
        }
        if (section >= 0 && last > section) $eq.collections.listAdd(folds, new CodeFold(section, last));
        if (this.indents) $eq.collections.addRange(folds, $eq.query.where(IndentationFoldProvider.foldsOf(document, this.language.rules.indentWidth, false), (fold) => !sections.has(fold.startLine)));
        return Promise.resolve(folds);
    }

    toString(): string {
        return 'eQuantic.UI.Code.SectionFoldProvider';
    }
}

