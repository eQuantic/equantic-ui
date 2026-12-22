import { Link, VisualNode } from "../runtime-exports";

export function UI$link(destination: string, child: VisualNode, label: string | null = null, current: boolean = false, opensBeside: boolean = false, key: string | null = null) {
    return new Link(destination, child, { label: label, current: current, opensBeside: opensBeside, key: key });
}

