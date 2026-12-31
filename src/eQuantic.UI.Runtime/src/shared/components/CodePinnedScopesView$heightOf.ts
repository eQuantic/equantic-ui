import { $eq } from "../runtime-exports";
import { CodePinnedLine } from "./CodePinnedLine";

export function CodePinnedScopesView$heightOf(lines: CodePinnedLine[], lineHeight: number) {
    return $eq.collections.count(lines) === 0 ? 0 : Math.fround($eq.collections.item(lines, $eq.collections.count(lines) - 1 | 0).top + lineHeight);
}

