import { $eq } from "../runtime-exports";
import { CodeDocument } from "./CodeDocument";
import { CodeHighlighter } from "./CodeHighlighter";
import { CodeLanguages } from "./CodeLanguages";
import { CodeOpenBracket } from "./CodeOpenBracket";
import { CodeToken } from "./CodeToken";
import { CurlyBraceLanguage } from "./CurlyBraceLanguage";

export class CodeBracketLayer {
    constructor() {
        this._brackets = [];
        this._open = [];
    }

    _brackets!: CodeToken[][];
    _open!: (CodeOpenBracket | null)[];

    trimTo(line: number) {
        if (line >= this._brackets.length) return;
        $eq.collections.listRemoveRange(this._brackets, line, this._brackets.length - line | 0);
        $eq.collections.listRemoveRange(this._open, line, this._open.length - line | 0);
    }

    of(highlighter: CodeHighlighter, document: CodeDocument, line: number) {
        if (line < 0 || line >= document.lineCount) return [];
        let pairs = highlighter.language.rules.coloredBrackets ?? highlighter.language.rules.brackets;
        if ($eq.collections.count(pairs) === 0) return [];
        let literals = (($as: any) => $as instanceof CurlyBraceLanguage ? $as : null)(highlighter.language) ?? (CodeLanguages.cSharp as CurlyBraceLanguage);
        while (this._brackets.length <= line) {
            let index = this._brackets.length;
            let found: CodeToken[] = [];
            $eq.collections.listAdd(this._open, CodeBracketLayer.read(document.line(index), highlighter.grammarFor(document, index), literals, pairs, index === 0 ? null : this._open[index - 1 | 0], found));
            $eq.collections.listAdd(this._brackets, found);
        }
        return this._brackets[line];
    }

    static read(text: string, grammar: CodeToken[], literals: CurlyBraceLanguage, pairs: [string, string][], open: CodeOpenBracket | null, found: CodeToken[]) {
        let next = 0;
        for (let column = 0; column < text.length; column = column + 1 | 0) {
            while (next < $eq.collections.count(grammar) && $eq.collections.item(grammar, next).end <= column) next = next + 1 | 0;
            if (next < $eq.collections.count(grammar) && $eq.collections.item(grammar, next).start <= column) {
                if ((($0) => (($0 === 'string' || $0 === 'comment') || $0 === 'plain'))($eq.collections.item(grammar, next).kind) || text[$eq.collections.item(grammar, next).start] === '"') {
                    column = $eq.collections.item(grammar, next).end - 1 | 0;
                    continue;
                }
                if ($eq.collections.item(grammar, next).kind === 'attribute') {
                    let end = Math.min(literals.literalEnd(text, column), $eq.collections.item(grammar, next).end);
                    if (end > column) {
                        column = end - 1 | 0;
                        continue;
                    }
                }
            }
            for (const [opens, closes] of $eq.collections.sequenceWalk(pairs)) {
                if (text[column] === opens) {
                    open = new CodeOpenBracket(opens, open);
                    $eq.collections.listAdd(found, new CodeToken(column, 1, CodeBracketLayer.kindAt(open.depth)));
                    break;
                }
                if (text[column] !== closes) continue;
                let pair = (open?.last(opens) ?? null);
                $eq.collections.listAdd(found, new CodeToken(column, 1, pair == null ? 'bracketUnpaired' : CodeBracketLayer.kindAt(pair.depth)));
                if (!(pair == null)) open = pair.around;
                break;
            }
        }
        return open;
    }

    static kindAt(depth: number) {
        return (() => { const $s = (depth % 3); if ($s === 0) return 'bracketFirst'; if ($s === 1) return 'bracketSecond'; return 'bracketThird'; })();
    }

    toString(): string {
        return 'eQuantic.UI.Code.CodeBracketLayer';
    }
}

