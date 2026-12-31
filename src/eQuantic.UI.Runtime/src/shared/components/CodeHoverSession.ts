import { CodeDiagnostic } from "./CodeDiagnostic";
import { CodeDiagnostics } from "./CodeDiagnostics";
import { CodeEditorController } from "./CodeEditorController";
import { CodeHover } from "./CodeHover";
import { CodePosition } from "./CodePosition";
import { CodeRange } from "./CodeRange";
import { ProviderQuestion } from "./ProviderQuestion";
import { count as $eq$collections$count } from "../../utils/collections";
import { timeSpan as $eq$time$timeSpan, TimeSpan } from "../../utils/datetime";
import { boundDelegate as $eq$delegates$bound, combineDelegate as $eq$delegates$combine } from "../../utils/delegates";
import { equals as $eq$equals } from "../../utils/equals";
import { listAdd as $eq$collections$listAdd, listSet as $eq$collections$listSet, listWalk as $eq$collections$listWalk, sequenceWalk as $eq$collections$sequenceWalk } from "../../utils/list-version";
import { isWhiteSpace as $eq$text$isWhiteSpace } from "../../utils/white-space";

export class CodeHoverSession {
    constructor(editor: CodeEditorController) {
        this._editor = null!;
        this._question = null!;
        this._pending = null;
        this._open = false;
        this._byKeyboard = false;
        this._requestByKeyboard = false;
        this._range = CodeRange.$zero();
        this._cardAt = null;
        this._problems = [];
        this._answers = [];
        this._shown = [];
        this.providers = [];
        this.delay = $eq$time$timeSpan.fromMilliseconds(300n);
        this.isDrawn = true;
        this.changed = null;
        this.failed = null;
        this._editor = editor;
        this._question = new ProviderQuestion((error) => this.failed?.(error));
        editor.selectionChanged = $eq$delegates$combine(editor.selectionChanged, (_) => this.dismiss());
        editor.changed = $eq$delegates$combine(editor.changed, (_) => this.dismiss());
        editor.completion.changed = $eq$delegates$combine(editor.completion.changed, $eq$delegates$bound(this, this.completionChanged));
        editor.diagnostics.changed = $eq$delegates$combine(editor.diagnostics.changed, $eq$delegates$bound(this, this.diagnosticsChanged));
    }

    _editor!: CodeEditorController;
    _question!: ProviderQuestion;
    _pending!: CodeRange | null;
    _open!: boolean;
    _byKeyboard!: boolean;
    _requestByKeyboard!: boolean;
    _range!: CodeRange;
    _cardAt!: CodePosition | null;
    _problems!: CodeDiagnostic[];
    _answers!: (CodeHover | null)[];
    _shown!: CodeHover[];
    providers!: any[];
    delay!: TimeSpan;
    isDrawn!: boolean;
    changed!: (() => void) | null;
    failed!: ((exception: Error) => void) | null;

    get isOpen(): boolean {
        return this._open;
    }

    get takesKeys(): boolean {
        return this.isOpen && this.isDrawn;
    }

    get byKeyboard(): boolean {
        return this._byKeyboard;
    }

    get range(): CodeRange {
        return this._range;
    }

    get problems(): CodeDiagnostic[] {
        return this._problems;
    }

    get answers(): CodeHover[] {
        return this._shown;
    }

    completionChanged() {
        if (this._editor.completion.isOpen) this.dismiss();
    }

    diagnosticsChanged() {
        let position: any; 
        if (!((position = this._cardAt) != null)) return;
        let problems = this._byKeyboard ? this._editor.diagnostics.at(position).slice() : this.problemsUnder(position);
        if (CodeDiagnostics.same(problems, this._problems)) return;
        if (problems.length === 0 && this._shown.length === 0) {
            this.dismiss();
            return;
        }
        this._problems = problems;
        let document = this._editor.document;
        let range = this.explained(position, !this._byKeyboard) ?? new CodeRange(position);
        for (const answer of $eq$collections$listWalk(this._shown)) range = CodeHoverSession.union(range, new CodeRange(document.clamp(answer.range.start), document.clamp(answer.range.end)));
        this._range = range;
        this._open = true;
        this.changed?.();
    }

    showAt(position: CodePosition) {
        if (!this.canShowAt(position)) return false;
        let at = this._editor.document.clamp(position);
        let explained = this.explained(at, false);
        this.rest(explained ?? new CodeRange(at), at, $eq$time$timeSpan.zero, true, true);
        return true;
    }

    canShowAt(position: CodePosition) {
        if (this._editor.completion.isOpen) return false;
        return $eq$collections$count(this.providers) > 0 || $eq$collections$count(this._editor.diagnostics.at(this._editor.document.clamp(position))) > 0;
    }

    dismiss() {
        this._question.drop();
        this._pending = null;
        this._requestByKeyboard = false;
        this._cardAt = null;
        if (!this._open) return false;
        this._open = false;
        this.isDrawn = true;
        this._byKeyboard = false;
        this._problems = [];
        this._answers = [];
        this._shown = [];
        this.changed?.();
        return true;
    }

    pointerAt(character: CodePosition | null) {
        let position: any; 
        if (!((position = character) != null)) {
            this.pointerLeft();
            return;
        }
        if (this._editor.completion.isOpen) return;
        if (this._open && !this._byKeyboard && CodeHoverSession.covers(this._range, position)) return;
        let pending: any; 
        if ((pending = this._pending) != null && CodeHoverSession.covers(pending, position)) return;
        let explained: any; 
        if (!((explained = this.explained(position, true)) != null)) {
            this.pointerLeft();
            return;
        }
        if (this._open && !this._byKeyboard) this.dismiss();
        this._pending = explained;
        this.rest(explained, position, this.delay, false, true);
    }

    pointerLeft() {
        if (this._requestByKeyboard) return;
        if (this._open && this._byKeyboard) {
            this._question.drop();
            this._pending = null;
            return;
        }
        this.dismiss();
    }

    showProblems(position: CodePosition) {
        let explained = this.explained(position, false) ?? new CodeRange(position);
        this.rest(explained, position, $eq$time$timeSpan.zero, true, false);
    }

    rest(explained: CodeRange, position: CodePosition, pause: TimeSpan, keyboard: boolean, ask: boolean) {
        if (this._editor.completion.isOpen) return;
        this._pending = explained;
        this._requestByKeyboard = keyboard;
        this._question.start(pause, (number: number) => this.show(number, explained, position, keyboard, ask));
    }

    show(number: number, explained: CodeRange, position: CodePosition, keyboard: boolean, ask: boolean) {
        let document = this._editor.document;
        let providers = ask ? this.providers.slice() : [];
        this._range = explained;
        this._cardAt = position;
        this._problems = keyboard ? this._editor.diagnostics.at(position).slice() : this.problemsUnder(position);
        this._answers = [];
        this._shown = [];
        for (const _ of $eq$collections$listWalk(providers)) $eq$collections$listAdd(this._answers, null);
        this._byKeyboard = keyboard;
        let showed = this._open;
        this._open = this._problems.length > 0;
        this.isDrawn = true;
        if (this._open || showed) this.changed?.();
        this._question.each(number, providers, (provider, cancellation) => provider.hoverAsync(document, position, cancellation), (slot: number, answer) => {
            if (answer == null) return;
            $eq$collections$listSet(this._answers, slot, answer);
            let shown: CodeHover[] = [];
            for (const held of $eq$collections$listWalk(this._answers)) if (!(held == null)) $eq$collections$listAdd(shown, held);
            this._shown = shown;
            let range = new CodeRange(document.clamp(answer.range.start), document.clamp(answer.range.end));
            this._range = CodeHoverSession.union(this._range, range);
            this._open = true;
            this.changed?.();
        });
    }

    explained(position: CodePosition, character: boolean) {
        let document = this._editor.document;
        let line = document.line(position.line);
        let explained = position.column < line.length && !$eq$text$isWhiteSpace(line[position.column]) ? document.wordAt(position) : null;
        for (const problem of $eq$collections$sequenceWalk(character ? this.problemsUnder(position) : this._editor.diagnostics.at(position))) {
            let before: any; 
            explained = (before = explained) != null ? CodeHoverSession.union(before, problem.range) : problem.range;
        }
        return explained;
    }

    problemsUnder(position: CodePosition) {
        let under: CodeDiagnostic[] = [];
        for (const problem of $eq$collections$sequenceWalk(this._editor.diagnostics.at(position))) if (CodeHoverSession.covers(problem.range, position)) $eq$collections$listAdd(under, problem);
        return under;
    }

    static covers(range: CodeRange, position: CodePosition) {
        return range.isEmpty ? $eq$equals(position, range.start) : CodePosition.opLessOrEqual(range.start, position) && CodePosition.opLessThan(position, range.end);
    }

    static union(a: CodeRange, b: CodeRange) {
        return new CodeRange(CodePosition.opLessOrEqual(a.start, b.start) ? a.start : b.start, CodePosition.opGreaterOrEqual(a.end, b.end) ? a.end : b.end);
    }

    toString(): string {
        return 'eQuantic.UI.Code.CodeHoverSession';
    }
}

