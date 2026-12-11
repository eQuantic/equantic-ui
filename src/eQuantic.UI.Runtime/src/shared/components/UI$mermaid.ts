import { Mermaid } from "../runtime-exports";

export function UI$mermaid(source: string) {
    return new Mermaid(source);
}

