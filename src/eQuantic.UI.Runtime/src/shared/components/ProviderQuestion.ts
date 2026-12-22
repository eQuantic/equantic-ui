import { $eq, CancellationToken, CancellationTokenSource, TimeSpan } from "../runtime-exports";
import { CodeChange } from "./CodeChange";
import { CodeEditorController } from "./CodeEditorController";
import { ProviderRequest$answer } from "./ProviderRequest$answer";
import { ProviderRequest$cancel } from "./ProviderRequest$cancel";
import { UiThread$run } from "./UiThread$run";

export class ProviderQuestion {
    constructor(failed: (exception: Error) => void, check: (() => void) | null = null) {
        this._failed = null!;
        this._check = null;
        this._enabled = false;
        this._number = 0;
        this._request = null;
        this.threw = false;
        this._failed = failed;
        this._check = check;
    }

    _failed!: (exception: Error) => void;
    _check!: (() => void) | null;
    _enabled!: boolean;
    _number!: number;
    _request!: CancellationTokenSource | null;
    threw!: boolean;

    get enabled(): boolean {
        return this._enabled;
    }

    set enabled(value: boolean) {
        if (value === this._enabled) return;
        this._enabled = value;
        this._check?.();
    }

    get isOut(): boolean {
        return !(this._request == null);
    }

    static aboutText(editor: CodeEditorController, edited: (codeChange: CodeChange) => void, check: () => void, failed: (exception: Error) => void) {
        editor.changed = $eq.delegates.combine(editor.changed, edited);
        editor.highlighter.languageChanged = $eq.delegates.combine(editor.highlighter.languageChanged, check);
        return new ProviderQuestion(failed, check);
    }

    drop() {
        this._number = this._number + 1 | 0;
        let request = this._request;
        this._request = null;
        ProviderRequest$cancel(request, this._failed);
    }

    over() {
        return this._request = null;
    }

    start(pause: TimeSpan, ask: (int: number) => void) {
        this.drop();
        let request = $eq.cancellation.source();
        this._request = request;
        this.threw = false;
        let number = this._number;
        if ((pause.compareTo($eq.time.timeSpan.zero) > 0)) this.rest(pause, ask, number, request.token); else ask(number);
    }

    typed(asks: boolean, pause: TimeSpan, ask: (int: number) => void) {
        if (asks) this.start(pause, ask); else this.drop();
        return asks;
    }

    async rest(pause: TimeSpan, ask: (int: number) => void, number: number, cancellation: CancellationToken) {
        try {
            await $eq.task.delay(pause, cancellation);
        } catch ($e: any) {
            if ($eq.exceptions.is($e, 'System.OperationCanceledException')) {
                return;
            } else {
                throw $e;
            }
        }
        UiThread$run(() => {
            if (number === this._number) ask(number);
        });
    }

    first<TProvider, T>(number: number, providers: TProvider[], ask: (arg1: TProvider, arg2: CancellationToken) => T | null, answered: (arg1: T | null, arg2: number) => void, takes: ((value: T) => boolean) | null = null, at: number = 0) {
        if (at >= $eq.collections.count(providers)) {
            answered(null, at);
            return;
        }
        this.one(number, (cancellation) => ask($eq.collections.item(providers, at), cancellation), (answer) => {
            if (!(answer == null) && (takes == null || takes(answer))) answered(answer, at); else this.first(number, providers, ask, answered, takes, at + 1 | 0);
        });
    }

    each<TProvider, T>(number: number, providers: TProvider[], ask: (arg1: TProvider, arg2: CancellationToken) => T | null, answered: (arg1: number, arg2: T | null) => void) {
        for (let i = 0; i < $eq.collections.count(providers); i = i + 1 | 0) {
            let at = i;
            this.one(number, (cancellation) => ask($eq.collections.item(providers, at), cancellation), (answer) => answered(at, answer));
        }
    }

    every<TProvider, T>(number: number, providers: TProvider[], ask: (arg1: TProvider, arg2: CancellationToken) => T | null, answered: (value: (T | null)[]) => void) {
        let answers: (T | null)[] = [];
        for (const _ of $eq.collections.sequenceWalk(providers)) $eq.collections.listAdd(answers, null);
        let owed = $eq.collections.count(providers);
        if (owed === 0) answered(answers);
        this.each(number, providers, ask, (at: number, answer) => {
            $eq.collections.listSet(answers, at, answer);
            owed = owed - 1 | 0;
            if (owed === 0) answered(answers);
        });
    }

    one<T>(number: number, ask: (value: CancellationToken) => T | null, answered: (t: T | null) => void) {
        let request: any; 
        if (number !== this._number || !((request = this._request) != null)) return;
        ProviderRequest$answer(ask, request.token, (error) => {
            if (number === this._number) this.threw = true;
            this._failed(error);
        }, (answer) => {
            if (number === this._number) answered(answer);
        });
    }

    toString(): string {
        return 'eQuantic.UI.Code.ProviderQuestion';
    }
}

