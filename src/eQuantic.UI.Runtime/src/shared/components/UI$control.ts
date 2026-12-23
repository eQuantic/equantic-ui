import { Control, VisualNode } from "../runtime-exports";

export function UI$control(child: VisualNode, disabled: boolean = false, key: string | null = null) {
    return new Control(child, disabled, { key: key });
}

