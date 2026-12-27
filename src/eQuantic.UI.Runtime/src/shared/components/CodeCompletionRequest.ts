import { $eq, CancellationTokenSource } from "../runtime-exports";

export class CodeCompletionRequest {
    constructor(provider: any, word: string) {
        this.cancellation = $eq.cancellation.source();
        this.provider = provider;
        this.word = word;
    }

    provider: any = null;
    word: string = null!;
    cancellation!: CancellationTokenSource;
    answered: boolean = false;

    toString(): string {
        return 'eQuantic.UI.Code.CodeCompletionRequest';
    }
}

