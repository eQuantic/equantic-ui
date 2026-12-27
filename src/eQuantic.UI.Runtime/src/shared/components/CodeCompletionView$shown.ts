import { CodeCompletionView$documentationBudget } from "./CodeCompletionView$documentationBudget";
import { substring as $eq$text$substring } from "../../utils/overflow";

export function CodeCompletionView$shown(documentation: string) {
    return documentation.length > CodeCompletionView$documentationBudget ? $eq$text$substring(documentation, 0, CodeCompletionView$documentationBudget) : documentation;
}

