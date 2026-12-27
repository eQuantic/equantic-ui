import { Mermaid } from "./Mermaid";

export function UI$mermaid(source: string, key: string | null = null) {
    return new Mermaid(source, { key: key });
}

