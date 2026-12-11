import { $eq, CodeCompletionView$documentationBudget } from "../runtime-exports";

export function CodeCompletionView$shown(documentation: string) {
    return documentation.length > CodeCompletionView$documentationBudget ? $eq.text.substring(documentation, 0, CodeCompletionView$documentationBudget) : documentation;
}

