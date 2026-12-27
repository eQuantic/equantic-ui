import { MarkdownTheme } from "../runtime-exports";
import { Markdown } from "./Markdown";

export function UI$markdown(source: string, style: MarkdownTheme | null = null, key: string | null = null) {
    return new Markdown(source, style, { key: key });
}

