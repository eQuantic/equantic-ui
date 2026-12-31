import { CodeCompletionItem } from "./CodeCompletionItem";
import { toLower as $eq$text$toLower } from "../../utils/casing";

export function CodeCompletionRank$keyOf(item: CodeCompletionItem) {
    return $eq$text$toLower((item.sortText ?? item.label), true);
}

