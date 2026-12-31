import { $CodeTokenKindValue } from "../runtime-exports";
import { CodeDocument } from "./CodeDocument";
import { CodeEdit } from "./CodeEdit";
import { CodePosition } from "./CodePosition";
import { CodeRange } from "./CodeRange";
import { CodeSemanticToken } from "./CodeSemanticToken";
import { CodeToken } from "./CodeToken";
import { clamp as $eq$num$clamp } from "../../utils/clamp";
import { count as $eq$collections$count, item as $eq$collections$item } from "../../utils/collections";
import { addRange as $eq$collections$addRange, insertRange as $eq$collections$insertRange, listCopy as $eq$collections$listCopy, getRange as $eq$collections$listGetRange, removeRange as $eq$collections$listRemoveRange, listSortBy as $eq$collections$listSortBy } from "../../utils/list";
import { listAdd as $eq$collections$listAdd, listSet as $eq$collections$listSet, listWalk as $eq$collections$listWalk, sequenceWalk as $eq$collections$sequenceWalk } from "../../utils/list-version";
import { withPatch as $eq$withPatch } from "../../utils/with-patch";

export class CodeSemanticLayer {
    constructor(answer: CodeSemanticToken[], document: CodeDocument) {
        this._lines = [];
        for (let line = 0; line < document.lineCount; line = line + 1 | 0) $eq$collections$listAdd(this._lines, null);
        for (const token of $eq$collections$sequenceWalk(CodeSemanticLayer.inOrder(answer))) {
            let [start, end] = [token.range.start, token.range.end];
            let last = Math.min(end.line, document.lineCount - 1 | 0);
            for (let line = Math.max(start.line, 0); line <= last; line = line + 1 | 0) {
                let length = document.line(line).length;
                let from = line === start.line ? $eq$num$clamp(start.column, 0, length, 'int32') : 0;
                let to = line === end.line ? $eq$num$clamp(end.column, 0, length, 'int32') : length;
                if (to <= from) continue;
                let tokens = this._lines[line];
                if (tokens == null) {
                    tokens = [];
                    $eq$collections$listSet(this._lines, line, tokens);
                }
                if (tokens.length === 0 || from >= tokens[tokens.length - 1 | 0].end) $eq$collections$listAdd(tokens, new CodeToken(from, to - from | 0, token.kind));
            }
        }
    }

    _lines!: (CodeToken[] | null)[];

    static inOrder(answer: CodeSemanticToken[]) {
        for (let i = 1; i < $eq$collections$count(answer); i = i + 1 | 0) {
            if (CodeSemanticLayer.byPlace($eq$collections$item(answer, i - 1 | 0), $eq$collections$item(answer, i)) <= 0) continue;
            let ordered: CodeSemanticToken[] = $eq$collections$listCopy(answer);
            $eq$collections$listSortBy(ordered, CodeSemanticLayer.byPlace, 'System.Comparison`1[eQuantic.UI.Code.CodeSemanticToken]');
            return ordered;
        }
        return answer;
    }

    static byPlace(a: CodeSemanticToken, b: CodeSemanticToken) {
        let place = CodeRange.byPlace(a.range, b.range);
        return place !== 0 ? place : Math.sign((($0) => (({ 'plain': 0, 'keyword': 1, 'type': 2, 'string': 3, 'number': 4, 'comment': 5, 'operator': 6, 'punctuation': 7, 'function': 8, 'attribute': 9, 'property': 10, 'constant': 11, 'parameter': 12 } as Record<string, number>)[$0] ?? $0))(a.kind) - (($0) => (({ 'plain': 0, 'keyword': 1, 'type': 2, 'string': 3, 'number': 4, 'comment': 5, 'operator': 6, 'punctuation': 7, 'function': 8, 'attribute': 9, 'property': 10, 'constant': 11, 'parameter': 12 } as Record<string, number>)[$0] ?? $0))(b.kind));
    }

    over(grammar: CodeToken[], line: number) {
        let said = line >= 0 && line < this._lines.length ? this._lines[line] : null;
        if (said == null || said.length === 0) return grammar;
        let colours: CodeToken[] = [];
        let at = 0;
        let next = 0;
        for (const token of $eq$collections$listWalk(said)) {
            next = CodeSemanticLayer.between(grammar, next, at, token.start, colours);
            if (token.kind !== 'plain') $eq$collections$listAdd(colours, token);
            at = token.end;
        }
        CodeSemanticLayer.between(grammar, next, at, 2147483647, colours);
        return colours;
    }

    static between(grammar: CodeToken[], next: number, from: number, to: number, colours: CodeToken[]) {
        while (next < $eq$collections$count(grammar) && $eq$collections$item(grammar, next).end <= from) next = next + 1 | 0;
        for (let i = next; i < $eq$collections$count(grammar) && $eq$collections$item(grammar, i).start < to; i = i + 1 | 0) {
            let start = Math.max($eq$collections$item(grammar, i).start, from);
            let end = Math.min($eq$collections$item(grammar, i).end, to);
            if (end > start) $eq$collections$listAdd(colours, new CodeToken(start, end - start | 0, $eq$collections$item(grammar, i).kind));
        }
        return next;
    }

    carry(edit: CodeEdit) {
        let [start, end] = [edit.range.start, edit.range.end];
        if (end.line >= this._lines.length) return;
        let inserted = edit.insertedRange.end;
        let name = CodeSemanticLayer.isName(edit.insertedText);
        if (start.line === end.line && name && this.grown(start, end, inserted.column, edit.insertedText.length > 0)) return;
        let head = CodeSemanticLayer.before(this._lines[start.line], start.column);
        let tail = CodeSemanticLayer.after(this._lines[end.line], end.column, inserted.column);
        if (name && edit.insertedText.length > 0) {
            if (head.length > 0 && head[head.length - 1 | 0].end === start.column && CodeSemanticLayer.holdsAName(head[head.length - 1 | 0].kind)) $eq$collections$listSet(head, head.length - 1 | 0, CodeSemanticLayer.spanning(head[head.length - 1 | 0], head[head.length - 1 | 0].start, inserted.column)); else if (tail.length > 0 && tail[0].start === inserted.column && CodeSemanticLayer.holdsAName(tail[0].kind)) $eq$collections$listSet(tail, 0, CodeSemanticLayer.spanning(tail[0], start.column, tail[0].end));
        }
        if (end.line > start.line) $eq$collections$listRemoveRange(this._lines, start.line + 1 | 0, end.line - start.line | 0);
        if (inserted.line === start.line) {
            $eq$collections$addRange(head, tail);
            $eq$collections$listSet(this._lines, start.line, head);
            return;
        }
        $eq$collections$listSet(this._lines, start.line, head);
        let added: CodeToken[][] = [];
        for (let i = start.line + 1 | 0; i < inserted.line; i = i + 1 | 0) $eq$collections$listAdd(added, null);
        $eq$collections$listAdd(added, tail);
        $eq$collections$insertRange(this._lines, start.line + 1 | 0, added);
    }

    grown(start: CodePosition, end: CodePosition, written: number, typed: boolean) {
        let tokens: any; 
        if (!((tokens = this._lines[start.line]) != null)) return true;
        for (let i = 0; i < tokens.length; i = i + 1 | 0) {
            let token = tokens[i];
            if (token.start > start.column) return false;
            if (token.end < end.column) continue;
            let inside = token.start < start.column && end.column < token.end && (($0) => ($0 === 'string' || $0 === 'comment'))(token.kind);
            if (typed && !inside && !CodeSemanticLayer.holdsAName(token.kind)) continue;
            let by = written - end.column | 0;
            let line = $eq$collections$listGetRange(tokens, 0, i);
            if ((token.length + by | 0) > 0) $eq$collections$listAdd(line, $eq$withPatch(token, { length: token.length + by | 0 }));
            for (let after = i + 1 | 0; after < tokens.length; after = after + 1 | 0) $eq$collections$listAdd(line, $eq$withPatch(tokens[after], { start: tokens[after].start + by | 0 }));
            $eq$collections$listSet(this._lines, start.line, line);
            return true;
        }
        return false;
    }

    static before(tokens: CodeToken[] | null, column: number) {
        let left: CodeToken[] = [];
        for (const token of $eq$collections$listWalk(tokens ?? [])) if (token.start < column) $eq$collections$listAdd(left, CodeSemanticLayer.spanning(token, token.start, Math.min(token.end, column)));
        return left;
    }

    static after(tokens: CodeToken[] | null, column: number, written: number) {
        let left: CodeToken[] = [];
        let by = written - column | 0;
        for (const token of $eq$collections$listWalk(tokens ?? [])) if (token.end > column) $eq$collections$listAdd(left, CodeSemanticLayer.spanning(token, Math.max(token.start, column) + by | 0, token.end + by | 0));
        return left;
    }

    static spanning(token: CodeToken, start: number, end: number) {
        return new CodeToken(start, end - start | 0, token.kind);
    }

    static holdsAName(kind: $CodeTokenKindValue) {
        return !((((kind === 'operator' || kind === 'punctuation') || kind === 'string') || kind === 'comment'));
    }

    static isName(text: string) {
        for (const c of text.split('')) if (!CodeDocument.isWordChar(c)) return false;
        return true;
    }

    toString(): string {
        return 'eQuantic.UI.Code.CodeSemanticLayer';
    }
}

