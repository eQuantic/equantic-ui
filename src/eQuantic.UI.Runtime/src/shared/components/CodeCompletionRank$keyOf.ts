import { $eq } from "../runtime-exports";
import { CodeCompletionItem } from "./CodeCompletionItem";

export function CodeCompletionRank$keyOf(item: CodeCompletionItem) {
    return $eq.text.toLower((item.sortText ?? item.label), true);
}

