import { $eq, TimeSpan } from "../runtime-exports";
import { CodeChange } from "./CodeChange";
import { CodeEdit } from "./CodeEdit";
import { CodeEditorController } from "./CodeEditorController";
import { CodePinnedLine } from "./CodePinnedLine";
import { CodePosition } from "./CodePosition";
import { CodeRange } from "./CodeRange";
import { CodeShift } from "./CodeShift";
import { CodeSymbol } from "./CodeSymbol";
import { ProviderQuestion } from "./ProviderQuestion";

export class CodePinnedScopes {
    constructor(editor: CodeEditorController) {
        this._editor = null!;
        this._question = null!;
        this._scopes = [];
        this.most = 5;
        this.delay = $eq.time.timeSpan.fromMilliseconds(300n);
        this.changed = null;
        this._editor = editor;
        this._question = ProviderQuestion.aboutText(editor, $eq.delegates.bound(this, this.edited), $eq.delegates.bound(this, this.check), (($0) => $eq.delegates.bound($0, $0.fail))(editor.symbols));
    }

    _editor!: CodeEditorController;
    _question!: ProviderQuestion;
    _scopes!: CodeRange[];
    most!: number;
    delay!: TimeSpan;
    changed!: (() => void) | null;
    static share: number = 0.25;

    get enabled(): boolean {
        return this._question.enabled;
    }

    set enabled(value: boolean) {
        this._question.enabled = value;
    }

    get lines(): CodePinnedLine[] {
        let lines: CodePinnedLine[] = [];
        let most = this.room();
        if (most === 0 || this._scopes.length === 0) return lines;
        let grid = this._editor.grid;
        let height = grid.cell.height;
        let top = Math.fround(Math.fround(this._editor.view.y - grid.origin.y) / height);
        for (const [line, , last] of $eq.collections.listWalk(this.nested(grid.lineAt(Math.fround(this._editor.view.y + Math.fround(Math.fround(most) * height))), most, (first: number, last: number, depth: number) => Math.fround(first) < Math.fround(top + Math.fround(depth)) && Math.fround(last + 1 | 0) > Math.fround(top + Math.fround(depth))))) $eq.collections.listAdd(lines, new CodePinnedLine(line, Math.fround(Math.min(Math.fround(lines.length), Math.fround(Math.fround(last) - top)) * height)));
        return lines;
    }

    check() {
        this._question.drop();
        if (this.enabled && $eq.collections.count(this._editor.symbols.providers) > 0) this._question.start($eq.time.timeSpan.zero, $eq.delegates.bound(this, this.ask)); else this.show([]);
    }

    heightOver(line: number) {
        if (this._scopes.length === 0) return 0;
        let row = this._editor.grid.rowOf(line);
        return Math.fround(Math.fround(this.nested(line - 1 | 0, this.room(), (first: number, last: number, _: number) => first < row && last >= row).length) * this._editor.grid.cell.height);
    }

    goTo(line: number) {
        for (const scope of $eq.collections.listWalk(this._scopes)) {
            if (scope.start.line !== line) continue;
            this._editor.jumpList.jump(() => this._editor.selection = new CodeRange(scope.start));
            this._editor.revealUnder(scope.start, this.heightOver(line));
            this._editor.focusNode.requestFocus();
            return true;
        }
        return false;
    }

    forget() {
        return this._scopes = [];
    }

    carry(edit: CodeEdit) {
        if (this._scopes.length === 0) return;
        let shift = new CodeShift(edit);
        let moved: CodeRange[] = ($eq.collections.listCapacity(this._scopes.length), []);
        for (const scope of $eq.collections.listWalk(this._scopes)) if (CodePosition.opLessOrEqual(scope.start, edit.range.start) || CodePosition.opGreaterOrEqual(scope.start, edit.range.end)) $eq.collections.listAdd(moved, shift.carry(scope));
        this._scopes = moved;
    }

    room() {
        let rows = Math.fround(this._editor.view.height / this._editor.grid.cell.height);
        return $eq.num.clamp($eq.num.saturate(Math.fround(Math.fround(rows * CodePinnedScopes.share) + 0.5)), 0, Math.max(this.most, 0), 'int32');
    }

    nested(through: number, most: number, holds: (arg1: number, arg2: number, arg3: number) => boolean) {
        let nested: [number, number, number][] = [];
        let grid = this._editor.grid;
        let around = -1;
        let end = this._editor.document.lineCount - 1 | 0;
        for (const scope of $eq.collections.listWalk(this._scopes)) {
            let line = scope.start.line;
            if (nested.length === most || line > through) break;
            if (line <= around) continue;
            let last = Math.min(scope.end.column === 0 ? scope.end.line - 1 | 0 : scope.end.line, end);
            let first = grid.rowOf(line);
            let bottom = grid.rowOf(last);
            if ((grid.rows?.isVisible(line) ?? null) === false || bottom < (first + 2 | 0) || !holds(first, bottom, nested.length)) continue;
            $eq.collections.listAdd(nested, [line, first, bottom]);
            around = line;
            end = last;
        }
        return nested;
    }

    edited(change: CodeChange) {
        if (change.replaced) this.check(); else this._question.typed(this.enabled && $eq.collections.count(this._editor.symbols.providers) > 0, this.delay, $eq.delegates.bound(this, this.ask));
    }

    ask(number: number) {
        let document = this._editor.document;
        this._question.every(number, [...this._editor.symbols.providers], (provider, cancellation) => provider.symbolsAsync(document, cancellation)!, (answers) => this.answered(answers));
    }

    answered(answers: (CodeSymbol[] | null)[]) {
        this._question.over();
        if (this._question.threw && $eq.query.all(answers, (answer) => answer == null)) return;
        let scopes: CodeRange[] = [];
        for (const answer of $eq.collections.sequenceWalk(answers)) this.gather(answer ?? [], scopes);
        this.show([...$eq.query.defer(($src) => [...$src].sort(($a, $b) => { { const $k: ($element: typeof $a) => any = ((scope) => scope.start.line); const $x = $k($a), $y = $k($b); if ($x < $y) return -1; if ($x > $y) return 1; } { const $k: ($element: typeof $a) => any = ((scope) => scope.end.line); const $x = $k($a), $y = $k($b); if ($x < $y) return 1; if ($x > $y) return -1; } return 0; }), scopes)]);
    }

    gather(symbols: CodeSymbol[], into: CodeRange[]) {
        for (const symbol of $eq.collections.sequenceWalk(symbols)) {
            let name = this._editor.document.clamp(symbol.selectionRange.start);
            let end = this._editor.document.clamp(symbol.range.end);
            if (end.line > name.line) $eq.collections.listAdd(into, new CodeRange(name, end));
            this.gather(symbol.children, into);
        }
    }

    show(scopes: CodeRange[]) {
        if ($eq.linq.sequenceEqual(scopes, this._scopes, true)) return;
        this._scopes = scopes;
        this.changed?.();
    }

    toString(): string {
        return 'eQuantic.UI.Code.CodePinnedScopes';
    }
}

