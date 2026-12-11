import { Markdown } from "../runtime-exports";

export function UI$markdown(source: string) {
    return new Markdown(source);
}

