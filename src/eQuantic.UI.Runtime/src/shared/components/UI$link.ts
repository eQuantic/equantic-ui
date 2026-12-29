import { Link, VisualNode } from "../runtime-exports";

export function UI$link(destination: string, child: VisualNode, label: string | null = null, current: boolean = false, opensBeside: boolean = false, keepsPosition: boolean = false, key: string | null = null) {
    return new Link(destination, child, label, current, opensBeside, keepsPosition, { key: key });
}

