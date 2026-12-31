import { CodeCompletionAnswer } from "./CodeCompletionAnswer";
import { CodeCompletionItem } from "./CodeCompletionItem";

export class CodeCompletionOffer {
    constructor(answer: CodeCompletionAnswer, item: CodeCompletionItem) {
        this.typed = '';
        this.sortKey = '';
        this.answer = answer;
        this.answered = item;
        this.item = item;
    }

    answer: CodeCompletionAnswer = null!;
    answered: CodeCompletionItem = null!;
    item: CodeCompletionItem = null!;
    typed!: string;
    resolving: boolean = false;
    resolved: boolean = false;
    group: number = 0;
    sortKey!: string;

    get filter(): string {
        return this.answered.filterText ?? this.answered.label;
    }

    toString(): string {
        return 'eQuantic.UI.Code.CodeCompletionOffer';
    }
}

