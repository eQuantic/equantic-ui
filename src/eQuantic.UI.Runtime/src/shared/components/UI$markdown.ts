import { MarkdownTheme } from "../runtime-exports";
import { Markdown } from "./Markdown";

export function UI$markdown(source: string, style: MarkdownTheme | null = null) {
    return new Markdown(source, style);
}

