import { CodeCompletionView$documentationChrome } from "./CodeCompletionView$documentationChrome";

export function CodeCompletionView$documentationHeightOf(line: number, lines: number) {
    return lines === 0 ? 0 : Math.fround(CodeCompletionView$documentationChrome + Math.fround(Math.fround(lines) * line));
}

