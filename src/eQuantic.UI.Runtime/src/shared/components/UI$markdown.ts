import { Markdown } from "./Markdown";

export function UI$markdown(source: string) {
    return new Markdown(source);
}

